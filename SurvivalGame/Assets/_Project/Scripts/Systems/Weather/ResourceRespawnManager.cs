using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Animals;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Gameplay.Resources;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Systems.Weather
{
    /// <summary>
    /// Điều phối tái tạo tài nguyên ngẫu nhiên sau khi hết mưa (FS-36 / AC-094):
    /// - Mỗi mỏ tài nguyên đã bị khai thác sẽ mọc lại tại 1 ô lưới 1x1 (tâm x.5, y.5) ngẫu nhiên mới.
    /// - Tuyệt đối không mọc trong vùng bo kín lãnh địa của nhân vật (BFS), không đè Nước/Đồi/Biển,
    ///   không đè Công trình, Mầm cây, Mỏ khác hay ngay sát Player.
    /// </summary>
    public class ResourceRespawnManager : MonoBehaviour
    {
        public static ResourceRespawnManager Instance { get; private set; }

        [Header("Dữ liệu Flyweight (Zero-Hardcode)")]
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private IslandTerrainConfigSO _terrainConfig;
        [SerializeField] private WorldMapPopulationConfigSO _populationConfig;

        [Header("Tham chiếu Hệ thống (Tự tìm nếu để trống)")]
        [SerializeField] private GridSystem _gridSystem;
        [SerializeField] private TerritoryFloodFill _territoryFloodFill;
        [SerializeField] private Tilemap _groundTilemap;
        [SerializeField] private Transform _playerTransform;

        private readonly List<Vector2Int> _cachedLandCells = new List<Vector2Int>(24000);
        private readonly Dictionary<string, ResourceSpawnRule> _ruleByNodeId = new Dictionary<string, ResourceSpawnRule>();
        private readonly Dictionary<string, AnimalSpawnRule> _ruleByAnimalId = new Dictionary<string, AnimalSpawnRule>();
        private readonly HashSet<Vector2Int> _enclosedCellsBuffer = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> _occupiedResourceCells = new HashSet<Vector2Int>();
        private readonly List<Vector2> _activeAnimalPositionsBuffer = new List<Vector2>(96);

        private Vector2Int _islandOriginCell;
        private bool _isLandCacheReady;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ResolveReferences();
        }

        private void OnEnable()
        {
            GameEvents.OnRainEnded += HandleRainEnded;
        }

        private void OnDisable()
        {
            GameEvents.OnRainEnded -= HandleRainEnded;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            ResolveReferences();
            BuildRuleLookup();
            CacheWalkableLandCells();
        }

        private void HandleRainEnded()
        {
            RespawnDepletedResourcesRandomly();
            RespawnHuntedAnimalsRandomly();
        }

        /// <summary>
        /// Quét toàn bộ mỏ tài nguyên đã khai thác và mọc lại ở các ô đất ngẫu nhiên hợp lệ ngoài vùng bo kín.
        /// </summary>
        public void RespawnDepletedResourcesRandomly()
        {
            ResolveReferences();
            if (_gridSystem == null)
            {
                Debug.LogWarning("[ResourceRespawn] Thiếu GridSystem, không thể tái tạo tài nguyên!");
                return;
            }

            if (!_isLandCacheReady)
                CacheWalkableLandCells();

            if (_cachedLandCells.Count == 0)
            {
                Debug.LogWarning("[ResourceRespawn] Chưa có ô đất liền hợp lệ trên GroundTilemap!");
                return;
            }

            // 1. Thu thập TOÀN BỘ vùng lãnh địa bo kín của nhân vật (cả trong lẫn ngoài căn cứ)
            _enclosedCellsBuffer.Clear();
            Vector2 playerPos = _playerTransform != null ? (Vector2)_playerTransform.position : Vector2.zero;
            Vector2Int playerCell = _gridSystem.WorldToCell(playerPos);

            if (_territoryFloodFill != null)
            {
                _territoryFloodFill.CollectAllEnclosedCells(playerCell, _enclosedCellsBuffer);
            }

            // 2. Gom danh sách các mỏ đang đứng (để tránh đè) và các mỏ đã cạn cần mọc lại
            _occupiedResourceCells.Clear();
            List<ResourceNode> depletedNodes = new List<ResourceNode>();

            foreach (ResourceNode node in ResourceNode.AllNodes)
            {
                if (node == null || node.NodeData == null) continue;

                if (node.IsDepleted)
                {
                    if (node.NodeData.respawnAfterRain)
                        depletedNodes.Add(node);
                }
                else
                {
                    _occupiedResourceCells.Add(_gridSystem.WorldToCell(node.transform.position));
                    if (node.NodeData.respawnAfterRain)
                        node.RestoreFullHpInPlace();
                }
            }

            if (depletedNodes.Count == 0)
                return;

            // 3. Đọc thông số Zero-Hardcode từ ScriptableObject
            float minPlayerDist = _worldConfig != null ? _worldConfig.resourceRespawnMinPlayerDistance : 3.5f;
            int maxAttempts = _worldConfig != null ? Mathf.Max(5, _worldConfig.resourceRespawnMaxAttempts) : 50;
            bool respectBiomes = _worldConfig == null || _worldConfig.resourceRespawnRespectBiomeZones;

            float rX = _terrainConfig != null ? Mathf.Max(12f, _terrainConfig.islandRadiusX) : 97f;
            float rY = _terrainConfig != null ? Mathf.Max(12f, _terrainConfig.islandRadiusY) : 76f;
            TileBase sandTile = _terrainConfig != null ? _terrainConfig.sandBeachTile : null;
            TileBase darkRockTile = _terrainConfig != null ? _terrainConfig.darkRockTile : null;

            int respawnedCount = 0;

            for (int i = 0; i < depletedNodes.Count; i++)
            {
                ResourceNode node = depletedNodes[i];
                _ruleByNodeId.TryGetValue(node.NodeData.nodeId ?? string.Empty, out ResourceSpawnRule rule);

                bool found = false;
                Vector2Int chosenCell = default;

                // Vòng 1: ưu tiên đúng vòng sinh thái + đúng nền (cát/đá) của loại tài nguyên đó
                if (respectBiomes && rule != null)
                {
                    found = TryFindValidRandomCell(
                        rule, checkBiomeStrict: true, maxAttempts,
                        playerPos, minPlayerDist, rX, rY, sandTile, darkRockTile, out chosenCell);
                }

                // Vòng 2 (dự phòng): nới lỏng nền/vòng sinh thái nhưng VẪN khóa cứng tránh vùng bo kín & vật cản
                if (!found)
                {
                    found = TryFindValidRandomCell(
                        rule: null, checkBiomeStrict: false, maxAttempts,
                        playerPos, minPlayerDist, rX, rY, sandTile, darkRockTile, out chosenCell);
                }

                if (found)
                {
                    Vector3 worldCenter = _gridSystem.CellToWorldCenter(chosenCell);
                    node.RespawnAt(worldCenter);
                    _occupiedResourceCells.Add(chosenCell);
                    respawnedCount++;
                }
            }

            Physics2D.SyncTransforms();
            Debug.Log($"[ResourceRespawn] Hết mưa -> Đã mọc lại ngẫu nhiên {respawnedCount}/{depletedNodes.Count} mỏ tài nguyên (khít lưới 1x1, tránh {_enclosedCellsBuffer.Count} ô lãnh địa bo kín)!");
        }

        /// <summary>
        /// Tái sinh đồng loạt toàn bộ Động vật hoang dã đã bị săn sau khi hết cơn mưa:
        /// Tôn trọng 3 vòng sinh thái (Gần/Trung/Xa), khoảng cách tối thiểu tới Player (> detectRange của Sói/Gấu)
        /// và tuyệt đối không sinh bên trong vùng lãnh địa bo kín BFS của người chơi.
        /// </summary>
        public void RespawnHuntedAnimalsRandomly()
        {
            ResolveReferences();
            if (_gridSystem == null) return;

            if (!_isLandCacheReady)
                CacheWalkableLandCells();

            if (_cachedLandCells.Count == 0) return;

            _enclosedCellsBuffer.Clear();
            Vector2 playerPos = _playerTransform != null ? (Vector2)_playerTransform.position : Vector2.zero;
            Vector2Int playerCell = _gridSystem.WorldToCell(playerPos);

            if (_territoryFloodFill != null)
                _territoryFloodFill.CollectAllEnclosedCells(playerCell, _enclosedCellsBuffer);

            _occupiedResourceCells.Clear();
            foreach (ResourceNode node in ResourceNode.AllNodes)
            {
                if (node != null && !node.IsDepleted)
                    _occupiedResourceCells.Add(_gridSystem.WorldToCell(node.transform.position));
            }

            _activeAnimalPositionsBuffer.Clear();
            List<BaseAnimal> huntedAnimals = new List<BaseAnimal>();

            foreach (BaseAnimal animal in BaseAnimal.AllAnimals)
            {
                if (animal == null || animal.Data == null) continue;

                if (animal.IsDeadOrInactive)
                {
                    huntedAnimals.Add(animal);
                }
                else
                {
                    animal.RestoreFullHpInPlace();
                    _activeAnimalPositionsBuffer.Add(animal.transform.position);
                }
            }

            if (huntedAnimals.Count == 0) return;

            float minPlayerDist = _worldConfig != null ? _worldConfig.animalRespawnMinPlayerDistance : 7.5f;
            int maxAttempts = _worldConfig != null ? Mathf.Max(5, _worldConfig.animalRespawnMaxAttempts) : 50;
            bool respectRings = _worldConfig == null || _worldConfig.resourceRespawnRespectBiomeZones;
            float minSpacing = _populationConfig != null ? Mathf.Max(1.5f, _populationConfig.minAnimalSpacing * 0.7f) : 3.5f;

            float rX = _terrainConfig != null ? Mathf.Max(12f, _terrainConfig.islandRadiusX) : 97f;
            float rY = _terrainConfig != null ? Mathf.Max(12f, _terrainConfig.islandRadiusY) : 76f;

            int respawnedAnimals = 0;

            for (int i = 0; i < huntedAnimals.Count; i++)
            {
                BaseAnimal animal = huntedAnimals[i];
                _ruleByAnimalId.TryGetValue(animal.Data.animalId ?? string.Empty, out AnimalSpawnRule rule);

                bool found = false;
                Vector2Int chosenCell = default;

                // Vòng 1: Đúng vòng sinh thái (Gần/Trung/Xa) & giữ khoảng cách giữa các thú
                if (respectRings && rule != null)
                {
                    found = TryFindValidAnimalCell(
                        rule, strictRingAndSpacing: true, maxAttempts,
                        playerPos, minPlayerDist, minSpacing, rX, rY, out chosenCell);
                }

                // Vòng 2 (dự phòng): Nới lỏng vòng sinh thái nhưng VẪN khóa cứng ngoài vùng bo kín & cách xa Player
                if (!found)
                {
                    found = TryFindValidAnimalCell(
                        rule: null, strictRingAndSpacing: false, maxAttempts,
                        playerPos, minPlayerDist, 1.5f, rX, rY, out chosenCell);
                }

                if (found)
                {
                    Vector3 worldCenter = _gridSystem.CellToWorldCenter(chosenCell);
                    animal.RespawnAt(worldCenter, hpRatio: 1f);
                    _activeAnimalPositionsBuffer.Add(worldCenter);
                    respawnedAnimals++;
                }
            }

            Physics2D.SyncTransforms();
            Debug.Log($"[AnimalRespawn] Hết mưa -> Đã tái sinh đồng loạt {respawnedAnimals}/{huntedAnimals.Count} Động vật hoang dã ngoài vùng bo kín!");
        }

        private bool TryFindValidAnimalCell(
            AnimalSpawnRule rule,
            bool strictRingAndSpacing,
            int maxAttempts,
            Vector2 playerPos,
            float minPlayerDist,
            float minAnimalSpacing,
            float rX,
            float rY,
            out Vector2Int chosenCell)
        {
            int totalLand = _cachedLandCells.Count;
            float minSpacingSqr = minAnimalSpacing * minAnimalSpacing;

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                Vector2Int candidate = _cachedLandCells[Random.Range(0, totalLand)];

                if (_enclosedCellsBuffer.Contains(candidate))
                    continue;

                if (_occupiedResourceCells.Contains(candidate))
                    continue;

                if (strictRingAndSpacing && rule != null)
                {
                    float dx = (candidate.x - _islandOriginCell.x) / rX;
                    float dy = (candidate.y - _islandOriginCell.y) / rY;
                    float normDist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (normDist < rule.minNormalizedRadius || normDist > rule.maxNormalizedRadius)
                        continue;
                }

                Vector3 worldCenter = _gridSystem.CellToWorldCenter(candidate);
                if (Vector2.Distance(worldCenter, playerPos) < minPlayerDist)
                    continue;

                if (strictRingAndSpacing)
                {
                    bool tooClose = false;
                    for (int a = 0; a < _activeAnimalPositionsBuffer.Count; a++)
                    {
                        if (((Vector2)worldCenter - _activeAnimalPositionsBuffer[a]).sqrMagnitude < minSpacingSqr)
                        {
                            tooClose = true;
                            break;
                        }
                    }
                    if (tooClose) continue;
                }

                if (!_gridSystem.CanPlaceAt(candidate, checkPhysicsObstacles: true, ignorePlayer: false))
                    continue;

                chosenCell = candidate;
                return true;
            }

            chosenCell = default;
            return false;
        }

        private bool TryFindValidRandomCell(
            ResourceSpawnRule rule,
            bool checkBiomeStrict,
            int maxAttempts,
            Vector2 playerPos,
            float minPlayerDist,
            float rX,
            float rY,
            TileBase sandTile,
            TileBase darkRockTile,
            out Vector2Int chosenCell)
        {
            int totalLand = _cachedLandCells.Count;

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                Vector2Int candidate = _cachedLandCells[Random.Range(0, totalLand)];

                // 1. Tránh vùng bo kín lãnh địa của nhân vật
                if (_enclosedCellsBuffer.Contains(candidate))
                    continue;

                // 2. Tránh trùng ô mỏ tài nguyên đang đứng hoặc vừa chọn ở lượt này
                if (_occupiedResourceCells.Contains(candidate))
                    continue;

                // 3. Kiểm tra quy tắc vòng sinh thái & nền đất (nếu bật)
                if (checkBiomeStrict && rule != null)
                {
                    float dx = (candidate.x - _islandOriginCell.x) / rX;
                    float dy = (candidate.y - _islandOriginCell.y) / rY;
                    float normDist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (normDist < rule.minNormalizedRadius || normDist > rule.maxNormalizedRadius)
                        continue;

                    if (rule.biomePreference != BiomePreference.Any && _groundTilemap != null)
                    {
                        TileBase tile = _groundTilemap.GetTile(new Vector3Int(candidate.x, candidate.y, 0));
                        bool match = (rule.biomePreference == BiomePreference.PreferSand && sandTile != null && tile == sandTile)
                                  || (rule.biomePreference == BiomePreference.PreferDarkRock && darkRockTile != null && tile == darkRockTile);
                        if (!match) continue;
                    }
                }

                // 4. Tránh mọc ngay sát người chơi
                Vector3 worldCenter = _gridSystem.CellToWorldCenter(candidate);
                if (Vector2.Distance(worldCenter, playerPos) < minPlayerDist)
                    continue;

                // 5. Kiểm tra GridSystem: không đè công trình (kể cả Campfire/Torch/Sapling), không đè Nước/Đồi/Biển, không đè Collider động vật/Zombie/Player
                if (!_gridSystem.CanPlaceAt(candidate, checkPhysicsObstacles: true, ignorePlayer: false))
                    continue;

                chosenCell = candidate;
                return true;
            }

            chosenCell = default;
            return false;
        }

        private void CacheWalkableLandCells()
        {
            _cachedLandCells.Clear();
            _isLandCacheReady = false;

            if (_groundTilemap == null || _gridSystem == null) return;

            BoundsInt bounds = _groundTilemap.cellBounds;
            // Tâm hình học cố định của hòn đảo (không bị lệch khi Load game lúc Player đang đứng ở bờ biển)
            _islandOriginCell = new Vector2Int(
                Mathf.RoundToInt(bounds.center.x),
                Mathf.RoundToInt(bounds.center.y));

            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                {
                    Vector3Int c3 = new Vector3Int(x, y, 0);
                    if (!_groundTilemap.HasTile(c3)) continue;

                    Vector2Int c2 = new Vector2Int(x, y);
                    if (_gridSystem.IsBlockedTerrainAtCell(c2)) continue;

                    _cachedLandCells.Add(c2);
                }
            }

            _isLandCacheReady = _cachedLandCells.Count > 0;
        }

        private void BuildRuleLookup()
        {
            _ruleByNodeId.Clear();
            _ruleByAnimalId.Clear();
            if (_populationConfig == null) return;

            if (_populationConfig.resourceRules != null)
            {
                for (int i = 0; i < _populationConfig.resourceRules.Count; i++)
                {
                    ResourceSpawnRule rule = _populationConfig.resourceRules[i];
                    if (rule == null || rule.prefab == null) continue;

                    if (rule.prefab.TryGetComponent(out ResourceNode prefabNode) &&
                        prefabNode.NodeData != null &&
                        !string.IsNullOrEmpty(prefabNode.NodeData.nodeId))
                    {
                        _ruleByNodeId[prefabNode.NodeData.nodeId] = rule;
                    }
                }
            }

            if (_populationConfig.animalRules != null)
            {
                for (int i = 0; i < _populationConfig.animalRules.Count; i++)
                {
                    AnimalSpawnRule rule = _populationConfig.animalRules[i];
                    if (rule == null || rule.prefab == null) continue;

                    if (rule.prefab.TryGetComponent(out BaseAnimal prefabAnimal) &&
                        prefabAnimal.Data != null &&
                        !string.IsNullOrEmpty(prefabAnimal.Data.animalId))
                    {
                        _ruleByAnimalId[prefabAnimal.Data.animalId] = rule;
                    }
                }
            }
        }

        private void ResolveReferences()
        {
            if (_gridSystem == null) _gridSystem = FindFirstObjectByType<GridSystem>();
            if (_territoryFloodFill == null) _territoryFloodFill = FindFirstObjectByType<TerritoryFloodFill>();

            if (_playerTransform == null)
            {
                PlayerController p = FindFirstObjectByType<PlayerController>();
                if (p != null) _playerTransform = p.transform;
            }

            if (_groundTilemap == null)
            {
                GameObject groundObj = GameObject.Find("GroundTilemap");
                if (groundObj != null) _groundTilemap = groundObj.GetComponent<Tilemap>();
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Test: Mọc lại ngẫu nhiên toàn bộ Tài nguyên đã khai thác ngay")]
        private void DebugRespawnNow() => RespawnDepletedResourcesRandomly();

        [ContextMenu("Test 12.5c: Tái sinh toàn bộ Thú hoang đã bị săn ngay")]
        private void DebugRespawnAnimalsNow() => RespawnHuntedAnimalsRandomly();
#endif
    }
}