using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using SurvivalGame.Core;
using SurvivalGame.Data;

namespace SurvivalGame.Systems.Grid
{
    /// <summary>
    /// Quản lý các hồ nước ngọt trên WaterTilemap theo cơ chế cạn đồng loạt từng lớp viền ngoài:
    /// - Mỗi ô nước = WorldConfigSO.waterUnitsPerTile (mặc định 2 đv = 1 Xô = 2 Chai).
    /// - Chỉ khi múc đủ dung lượng cả lớp viền ngoài hiện tại thì toàn bộ các ô viền đó mới đổi sang DryWaterTile cùng lúc.
    /// - Hết mưa (GameEvents.OnRainEnded) tự hồi đầy 100% mọi hồ về WaterTile.
    /// </summary>
    public class LakeWaterManager : MonoBehaviour
    {
        public static LakeWaterManager Instance { get; private set; }

        [Header("Cấu hình Flyweight (Zero-Hardcode)")]
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private IslandTerrainConfigSO _terrainConfig;

        [Header("Tham chiếu Lưới & WaterTilemap")]
        [SerializeField] private GridSystem _gridSystem;
        [SerializeField] private Tilemap _waterTilemap;

        [Header("Tile hiển thị (Tự lấy từ IslandTerrainConfigSO nếu để trống)")]
        [SerializeField] private TileBase _wetWaterTile;
        [SerializeField] private TileBase _dryWaterTile;

        [Header("Theo dõi Runtime (Chỉ đọc)")]
        [SerializeField] private int _debugTotalLakes;
        [SerializeField] private int _debugTotalWaterTiles;

        private readonly List<Vector2Int> _changedCellsBuffer = new List<Vector2Int>();

        public LakeWaterModel Model { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            ResolveReferences();
            ScanWaterTilemapAndBuildLakes();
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

        public void ScanWaterTilemapAndBuildLakes()
        {
            Model = new LakeWaterModel();
            if (_waterTilemap == null) return;

            int unitsPerTile = _worldConfig != null ? Mathf.Max(1, _worldConfig.waterUnitsPerTile) : 2;
            List<Vector2Int> waterCells = new List<Vector2Int>();

            BoundsInt bounds = _waterTilemap.cellBounds;
            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                {
                    Vector3Int pos = new Vector3Int(x, y, 0);
                    TileBase tile = _waterTilemap.GetTile(pos);
                    if (tile == null) continue;

                    if (_wetWaterTile == null && tile != _dryWaterTile)
                        _wetWaterTile = tile;

                    waterCells.Add(new Vector2Int(x, y));
                }
            }

            Model.BuildFromWaterCells(waterCells, unitsPerTile);
            _debugTotalLakes = Model.AllLakes.Count;
            _debugTotalWaterTiles = waterCells.Count;

            Debug.Log($"[LakeWater] Đã quét {_debugTotalLakes} hồ nước ({_debugTotalWaterTiles} ô | {unitsPerTile} đv/ô — cạn đồng loạt theo từng viền).");
        }

        public bool HasWaterAvailableAtWorldPos(Vector3 worldPos)
        {
            if (Model == null || _waterTilemap == null) return true;

            Vector3Int tileCell = _waterTilemap.WorldToCell(worldPos);
            Vector2Int cell = new Vector2Int(tileCell.x, tileCell.y);
            return Model.TryGetLakeAtCell(cell, out LakeBody lake) && lake.CurrentUnits > 0;
        }

        /// <summary>
        /// Múc nước tại tọa độ thế giới: chỉ cập nhật Tilemap khi cả lớp viền ngoài vừa cạn đồng loạt.
        /// </summary>
        public bool TryScoopAtWorldPos(
            Vector3 worldPos,
            int requestedUnits,
            out int remainingUnits,
            out int maxUnits,
            out int newlyDriedTileCount,
            out int unitsLeftInOuterRing)
        {
            remainingUnits = 0;
            maxUnits = 0;
            newlyDriedTileCount = 0;
            unitsLeftInOuterRing = 0;

            if (Model == null || _waterTilemap == null)
                return false;

            Vector3Int tileCell = _waterTilemap.WorldToCell(worldPos);
            Vector2Int cell = new Vector2Int(tileCell.x, tileCell.y);

            if (!Model.TryScoopAtCell(cell, requestedUnits, _changedCellsBuffer, out LakeBody lake))
            {
                if (lake != null) maxUnits = lake.MaxUnits;
                return false;
            }

            remainingUnits = lake.CurrentUnits;
            maxUnits = lake.MaxUnits;
            newlyDriedTileCount = _changedCellsBuffer.Count;
            unitsLeftInOuterRing = lake.GetUnitsLeftInCurrentOuterRing();

            if (newlyDriedTileCount > 0)
                ApplyTileToCells(_changedCellsBuffer, _dryWaterTile);

            return true;
        }

        public void RestoreLakeUnits(string lakeId, int savedUnits)
        {
            if (Model == null || !Model.TryGetLakeById(lakeId, out LakeBody lake))
                return;

            lake.SetUnits(savedUnits, out _, out _);
            RedrawWholeLake(lake);
        }

        public void RefillAllLakes()
        {
            if (Model == null) return;

            Model.RefillAllLakes(_changedCellsBuffer);
            if (_changedCellsBuffer.Count > 0)
            {
                ApplyTileToCells(_changedCellsBuffer, _wetWaterTile);
                Debug.Log($"[LakeWater] Cơn mưa đã nạp đầy lại 100% hồ nước ({_changedCellsBuffer.Count} ô đáy khô đã có nước trở lại)!");
            }
        }

        private void HandleRainEnded()
        {
            RefillAllLakes();
        }

        private void RedrawWholeLake(LakeBody lake)
        {
            if (lake == null || _waterTilemap == null) return;

            int dryRingCount = lake.DryRingCount;
            for (int r = 0; r < lake.DryRings.Count; r++)
            {
                TileBase targetTile = r < dryRingCount ? _dryWaterTile : _wetWaterTile;
                if (targetTile == null) continue;

                List<Vector2Int> ring = lake.DryRings[r];
                for (int i = 0; i < ring.Count; i++)
                    _waterTilemap.SetTile(new Vector3Int(ring[i].x, ring[i].y, 0), targetTile);
            }
        }

        private void ApplyTileToCells(List<Vector2Int> cells, TileBase tile)
        {
            if (_waterTilemap == null || tile == null || cells == null) return;

            for (int i = 0; i < cells.Count; i++)
            {
                Vector2Int c = cells[i];
                _waterTilemap.SetTile(new Vector3Int(c.x, c.y, 0), tile);
            }
        }

        private void ResolveReferences()
        {
            if (_gridSystem == null) _gridSystem = FindFirstObjectByType<GridSystem>();

            if (_waterTilemap == null)
            {
                UnityEngine.Grid grid = FindFirstObjectByType<UnityEngine.Grid>();
                if (grid != null)
                {
                    Transform waterTr = grid.transform.Find("WaterTilemap");
                    if (waterTr != null) waterTr.TryGetComponent(out _waterTilemap);
                }
            }

            if (_terrainConfig != null)
            {
                if (_wetWaterTile == null) _wetWaterTile = _terrainConfig.waterTile;
                if (_dryWaterTile == null) _dryWaterTile = _terrainConfig.dryWaterTile;
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Test Hồ nước: Làm đầy lại 100% mọi hồ ngay")]
        private void DebugRefillAllLakes() => RefillAllLakes();
#endif
    }
}