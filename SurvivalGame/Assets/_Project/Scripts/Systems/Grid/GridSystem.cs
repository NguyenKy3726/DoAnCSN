using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Player;

namespace SurvivalGame.Systems.Grid
{
    /// <summary>
    /// Dữ liệu lưu trữ trên mỗi ô lưới 1x1 khi có công trình được đặt.
    /// </summary>
    [Serializable]
    public struct GridCellData
    {
        public Vector2Int CellPosition;
        public GameObject BuildingObject;
        public string BuildingId;
        public bool CountsForEnclosure; // Tường, Cửa, Bẫy = true; Lửa trại, Đuốc, Mầm cây = false
        public bool BlocksMovement;
    }

    /// <summary>
    /// Hệ thống lưới logic 1x1 (1 Unity Unit = 1m) quản lý đặt công trình,
    /// 3 lớp địa hình chặn tự nhiên (Hồ nước ngọt, Đồi/Vách đá, Biển bao đảo),
    /// biên bo kín BFS và đẩy người chơi ra ô an toàn (Safe Push).
    /// </summary>
    public class GridSystem : MonoBehaviour
    {
        [Header("Cấu hình Lưới & Địa hình tự nhiên")]
        [SerializeField] private float _cellSize = 1f;
        [SerializeField] private Tilemap _waterTilemap; // Hồ nước ngọt nội địa (chặn đi, cấm xây, CHO múc nước bẩn, tựa bo kín)
        [SerializeField] private Tilemap _hillTilemap;  // Đồi / Vách đá (chặn đi, cấm xây, KHÔNG múc nước, tựa bo kín)
        [SerializeField] private Tilemap _oceanTilemap; // Biển bao quanh đảo (chặn đi, cấm xây, KHÔNG múc nước, tựa bo kín, sẵn sàng câu cá)
        [SerializeField] private bool _allowNaturalTerrainEnclosure = true; // Cho phép tựa lưng vào Nước/Đồi/Biển để bo kín BFS
        [SerializeField] private LayerMask _obstacleLayerMask; // Layer của ResourceNode, Player, Enemy...

        [Header("Debug Gizmos")]
        [SerializeField] private bool _drawDebugGizmos = true;

        private readonly Dictionary<Vector2Int, GridCellData> _occupiedCells = new();

        public float CellSize => _cellSize;
        public bool HasWaterTilemap => _waterTilemap != null;
        public bool HasHillTilemap => _hillTilemap != null;
        public bool HasOceanTilemap => _oceanTilemap != null;
        public event Action<Vector2Int> OnGridChanged;

        public Vector2Int WorldToCell(Vector3 worldPosition)
        {
            int x = Mathf.FloorToInt(worldPosition.x / _cellSize);
            int y = Mathf.FloorToInt(worldPosition.y / _cellSize);
            return new Vector2Int(x, y);
        }

        public Vector3 CellToWorldCenter(Vector2Int cellPosition)
        {
            float x = (cellPosition.x + 0.5f) * _cellSize;
            float y = (cellPosition.y + 0.5f) * _cellSize;
            return new Vector3(x, y, 0f);
        }

        // ==================== KIỂM TRA 3 LỚP ĐỊA HÌNH TỰ NHIÊN ====================

        /// <summary>
        /// Kiểm tra ô có phải Hồ nước ngọt hay không (CHỈ hồ ngọt mới múc được nước bẩn).
        /// </summary>
        public bool IsWaterAtWorldPos(Vector3 worldPosition) => HasTileAtWorld(_waterTilemap, worldPosition);
        public bool IsWaterAtCell(Vector2Int cellPos) => HasTileAtWorld(_waterTilemap, CellToWorldCenter(cellPos));

        /// <summary>
        /// Kiểm tra ô có phải Đồi / Vách đá chặn đường hay không.
        /// </summary>
        public bool IsHillAtWorldPos(Vector3 worldPosition) => HasTileAtWorld(_hillTilemap, worldPosition);
        public bool IsHillAtCell(Vector2Int cellPos) => HasTileAtWorld(_hillTilemap, CellToWorldCenter(cellPos));

        /// <summary>
        /// Kiểm tra ô có phải Biển bao quanh đảo hay không (không cho múc nước, mở sẵn cho tính năng Câu cá sau này).
        /// </summary>
        public bool IsOceanAtWorldPos(Vector3 worldPosition) => HasTileAtWorld(_oceanTilemap, worldPosition);
        public bool IsOceanAtCell(Vector2Int cellPos) => HasTileAtWorld(_oceanTilemap, CellToWorldCenter(cellPos));

        /// <summary>
        /// Gộp toàn bộ địa hình tự nhiên chặn di chuyển / cấm xây / cấm spawn (Hồ ngọt, Đồi, Biển).
        /// </summary>
        public bool IsBlockedTerrainAtWorldPos(Vector3 worldPosition)
        {
            return IsWaterAtWorldPos(worldPosition)
                || IsHillAtWorldPos(worldPosition)
                || IsOceanAtWorldPos(worldPosition);
        }

        public bool IsBlockedTerrainAtCell(Vector2Int cellPos)
        {
            Vector3 center = CellToWorldCenter(cellPos);
            return IsBlockedTerrainAtWorldPos(center);
        }

        private static bool HasTileAtWorld(Tilemap tilemap, Vector3 worldPosition)
        {
            if (tilemap == null) return false;
            Vector3Int tileCell = tilemap.WorldToCell(worldPosition);
            return tilemap.HasTile(tileCell);
        }

        // ==================== ĐẶT CÔNG TRÌNH & ĐẨY PLAYER AN TOÀN ====================

        /// <summary>
        /// Kiểm tra ô lưới có hợp lệ để đặt công trình mới hay không.
        /// Mặc định ignorePlayer = true để cho phép đặt ngay tại ô Player đang đứng.
        /// </summary>
        public bool CanPlaceAt(Vector2Int cellPos, bool checkPhysicsObstacles = true, bool ignorePlayer = true)
        {
            // 1. Đã có công trình khác chiếm ô này
            if (_occupiedCells.ContainsKey(cellPos))
                return false;

            // 2. Nằm trên Hồ nước ngọt, Đồi hoặc Biển
            if (IsBlockedTerrainAtCell(cellPos))
                return false;

            // 3. Vướng vật cản vật lý cứng khác (Mỏ tài nguyên, Zombie, Công trình khác...), bỏ qua Player & Trigger
            if (checkPhysicsObstacles && _obstacleLayerMask.value != 0)
            {
                Vector3 center = CellToWorldCenter(cellPos);
                Vector2 boxSize = new Vector2(_cellSize * 0.85f, _cellSize * 0.85f);
                Collider2D[] hits = Physics2D.OverlapBoxAll(center, boxSize, 0f, _obstacleLayerMask);

                for (int i = 0; i < hits.Length; i++)
                {
                    Collider2D hit = hits[i];
                    if (hit == null || hit.isTrigger) continue;
                    if (ignorePlayer && IsPlayerCollider(hit)) continue;

                    return false;
                }
            }

            return true;
        }

        public bool IsPlayerOverlappingCell(Vector2Int cellPos, Transform playerTransform, float clearanceRadius)
        {
            if (playerTransform == null) return false;

            Vector3 center = CellToWorldCenter(cellPos);
            float halfExtent = (_cellSize * 0.5f) + Mathf.Max(0.15f, clearanceRadius);

            return Mathf.Abs(playerTransform.position.x - center.x) < halfExtent
                && Mathf.Abs(playerTransform.position.y - center.y) < halfExtent;
        }

        public bool TryFindSafePushPosition(
            Vector2Int blockedCell,
            Transform playerTransform,
            WorldConfigSO worldConfig,
            out Vector2 safeWorldPos)
        {
            safeWorldPos = playerTransform != null ? (Vector2)playerTransform.position : Vector2.zero;
            if (playerTransform == null) return false;

            float clearance = worldConfig != null ? Mathf.Max(0.15f, worldConfig.playerPushClearanceRadius) : 0.35f;
            int maxRings = worldConfig != null ? Mathf.Clamp(worldConfig.playerPushSearchRings, 1, 4) : 2;

            Vector2 cellCenter = CellToWorldCenter(blockedCell);
            Vector2 playerPos = playerTransform.position;
            Vector2 preferredDir = ResolvePreferredPushDirection(playerTransform, playerPos, cellCenter);

            for (int ring = 1; ring <= maxRings; ring++)
            {
                bool foundInRing = false;
                float bestScore = float.MinValue;
                Vector2 bestPos = Vector2.zero;

                for (int dx = -ring; dx <= ring; dx++)
                {
                    for (int dy = -ring; dy <= ring; dy++)
                    {
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != ring) continue;

                        Vector2Int candidateCell = new Vector2Int(blockedCell.x + dx, blockedCell.y + dy);
                        Vector2 candidatePos = CellToWorldCenter(candidateCell);

                        if (!IsCellSafeForPlayer(candidateCell, candidatePos, blockedCell, clearance, playerTransform))
                            continue;

                        Vector2 dirFromCell = (candidatePos - cellCenter).normalized;
                        float alignScore = Vector2.Dot(dirFromCell, preferredDir) * 2.2f;
                        float distPenalty = Vector2.Distance(playerPos, candidatePos);
                        float cardinalBonus = (dx == 0 || dy == 0) ? 0.35f : 0f;
                        float score = alignScore + cardinalBonus - distPenalty;

                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestPos = candidatePos;
                            foundInRing = true;
                        }
                    }
                }

                if (foundInRing)
                {
                    safeWorldPos = bestPos;
                    return true;
                }
            }

            return false;
        }

        private bool IsCellSafeForPlayer(
            Vector2Int candidateCell,
            Vector2 candidatePos,
            Vector2Int newlyPlacedCell,
            float clearanceRadius,
            Transform playerTransform)
        {
            if (candidateCell == newlyPlacedCell) return false;

            // 1. Không đẩy Player xuống Hồ nước, lên Đồi hoặc ra Biển
            if (IsBlockedTerrainAtWorldPos(candidatePos))
                return false;

            // 2. Kiểm tra công trình đã đăng ký trên ô
            if (_occupiedCells.TryGetValue(candidateCell, out GridCellData cellData) && cellData.BlocksMovement)
            {
                BaseBuilding b = cellData.BuildingObject != null ? cellData.BuildingObject.GetComponent<BaseBuilding>() : null;
                bool playerCanPass = b != null && b.Data != null && (b.Data.zombiePassThrough || b.Data.autoOpenForPlayer);
                if (!playerCanPass) return false;
            }

            // 3. Kiểm tra vật cản vật lý cứng (cây, đá, công trình, Zombie...)
            if (_obstacleLayerMask.value != 0)
            {
                Collider2D[] hits = Physics2D.OverlapCircleAll(candidatePos, clearanceRadius, _obstacleLayerMask);
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider2D hit = hits[i];
                    if (hit == null || hit.isTrigger) continue;
                    if (playerTransform != null && hit.transform.IsChildOf(playerTransform)) continue;

                    BaseBuilding b = hit.GetComponent<BaseBuilding>() ?? hit.GetComponentInParent<BaseBuilding>();
                    if (b != null && b.Data != null && (b.Data.zombiePassThrough || b.Data.autoOpenForPlayer))
                        continue;

                    return false;
                }
            }

            return true;
        }

        private static Vector2 ResolvePreferredPushDirection(Transform playerTransform, Vector2 playerPos, Vector2 cellCenter)
        {
            Vector2 offset = playerPos - cellCenter;
            if (offset.sqrMagnitude > 0.0025f)
                return offset.normalized;

            PlayerController controller = playerTransform.GetComponent<PlayerController>();
            if (controller != null && controller.FacingDirection.sqrMagnitude > 0.01f)
                return -controller.FacingDirection.normalized;

            return Vector2.down;
        }

        private static bool IsPlayerCollider(Collider2D col)
        {
            return col.GetComponent<PlayerController>() != null
                || col.GetComponentInParent<PlayerController>() != null;
        }

        public bool RegisterCell(GridCellData cellData)
        {
            if (_occupiedCells.ContainsKey(cellData.CellPosition))
                return false;

            _occupiedCells.Add(cellData.CellPosition, cellData);
            OnGridChanged?.Invoke(cellData.CellPosition);
            return true;
        }

        public bool UnregisterCell(Vector2Int cellPos)
        {
            if (!_occupiedCells.Remove(cellPos))
                return false;

            OnGridChanged?.Invoke(cellPos);
            return true;
        }

        public bool TryGetCellData(Vector2Int cellPos, out GridCellData data)
        {
            return _occupiedCells.TryGetValue(cellPos, out data);
        }

        /// <summary>
        /// Kiểm tra ô lưới có phải biên bo kín lãnh địa (BFS) hay không:
        /// Bao gồm Tường/Cửa/Bẫy/Công trình cứng VÀ địa hình tự nhiên (Hồ nước, Đồi, Biển).
        /// </summary>
        public bool IsEnclosureBoundary(Vector2Int cellPos)
        {
            if (_occupiedCells.TryGetValue(cellPos, out GridCellData data) && data.CountsForEnclosure)
                return true;

            if (_allowNaturalTerrainEnclosure && IsBlockedTerrainAtCell(cellPos))
                return true;

            return false;
        }

        public IReadOnlyDictionary<Vector2Int, GridCellData> GetAllOccupiedCells() => _occupiedCells;

        private void OnDrawGizmos()
        {
            if (!_drawDebugGizmos || _occupiedCells == null) return;

            foreach (var kvp in _occupiedCells)
            {
                Vector3 center = CellToWorldCenter(kvp.Key);
                Gizmos.color = kvp.Value.CountsForEnclosure
                    ? new Color(0f, 0.8f, 1f, 0.35f)
                    : new Color(1f, 0.8f, 0f, 0.35f);

                Gizmos.DrawCube(center, new Vector3(_cellSize * 0.95f, _cellSize * 0.95f, 0.1f));
            }
        }

        public void ClearAllOccupiedCells()
        {
            _occupiedCells.Clear();
        }
    }
}