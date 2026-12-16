using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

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
        public bool CountsForEnclosure; // Tường, Cửa, Bẫy = true; Lửa trại, Đuốc = false
        public bool BlocksMovement;
    }

    /// <summary>
    /// Hệ thống lưới logic 1x1 (1 Unity Unit = 1m) cho việc đặt công trình và kiểm tra lãnh địa.
    /// </summary>
    public class GridSystem : MonoBehaviour
    {
        [Header("Cấu hình Lưới")]
        [SerializeField] private float _cellSize = 1f;
        [SerializeField] private Tilemap _waterTilemap;
        [SerializeField] private LayerMask _obstacleLayerMask; // Layer của ResourceNode, Player, Enemy...

        [Header("Debug Gizmos")]
        [SerializeField] private bool _drawDebugGizmos = true;

        // Lưu các ô đang có công trình
        private readonly Dictionary<Vector2Int, GridCellData> _occupiedCells = new();

        public float CellSize => _cellSize;
        public event Action<Vector2Int> OnGridChanged;

        /// <summary>
        /// Chuyển tọa độ thế giới (World) sang tọa độ ô lưới (Grid).
        /// </summary>
        public Vector2Int WorldToCell(Vector3 worldPosition)
        {
            int x = Mathf.FloorToInt(worldPosition.x / _cellSize);
            int y = Mathf.FloorToInt(worldPosition.y / _cellSize);
            return new Vector2Int(x, y);
        }

        /// <summary>
        /// Chuyển tọa độ ô lưới (Grid) sang tâm của ô đó trong thế giới (World).
        /// </summary>
        public Vector3 CellToWorldCenter(Vector2Int cellPosition)
        {
            float x = (cellPosition.x + 0.5f) * _cellSize;
            float y = (cellPosition.y + 0.5f) * _cellSize;
            return new Vector3(x, y, 0f);
        }

        public bool HasWaterTilemap => _waterTilemap != null;

        /// <summary>
        /// Kiểm tra tọa độ thế giới có nằm trên ô nước của WaterTilemap hay không (dùng để múc nước bẩn).
        /// </summary>
        public bool IsWaterAtWorldPos(Vector3 worldPosition)
        {
            if (_waterTilemap == null) return false;
            Vector3Int tileCell = _waterTilemap.WorldToCell(worldPosition);
            return _waterTilemap.HasTile(tileCell);
        }

        /// <summary>
        /// Kiểm tra ô lưới có hợp lệ để đặt công trình mới hay không.
        /// </summary>
        public bool CanPlaceAt(Vector2Int cellPos, bool checkPhysicsObstacles = true)
        {
            // 1. Đã có công trình khác chiếm ô này
            if (_occupiedCells.ContainsKey(cellPos))
                return false;

            // 2. Nằm trên mặt nước (WaterTilemap)
            if (_waterTilemap != null)
            {
                Vector3Int tilePos = new Vector3Int(cellPos.x, cellPos.y, 0);
                if (_waterTilemap.HasTile(tilePos))
                    return false;
            }

            // 3. Vướng vật cản vật lý (Mỏ tài nguyên, Player, Động vật...)
            if (checkPhysicsObstacles && _obstacleLayerMask.value != 0)
            {
                Vector3 center = CellToWorldCenter(cellPos);
                Vector2 boxSize = new Vector2(_cellSize * 0.85f, _cellSize * 0.85f);
                Collider2D hit = Physics2D.OverlapBox(center, boxSize, 0f, _obstacleLayerMask);
                if (hit != null)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Đăng ký một công trình vào ô lưới.
        /// </summary>
        public bool RegisterCell(GridCellData cellData)
        {
            if (_occupiedCells.ContainsKey(cellData.CellPosition))
                return false;

            _occupiedCells.Add(cellData.CellPosition, cellData);
            OnGridChanged?.Invoke(cellData.CellPosition);
            return true;
        }

        /// <summary>
        /// Gỡ bỏ công trình khỏi ô lưới (khi bị phá hủy hoặc tháo dỡ).
        /// </summary>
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
        /// Kiểm tra ô lưới có phải là biên bo kín lãnh địa hay không (Tường/Cửa/Bẫy).
        /// </summary>
        public bool IsEnclosureBoundary(Vector2Int cellPos)
        {
            return _occupiedCells.TryGetValue(cellPos, out GridCellData data) && data.CountsForEnclosure;
        }

        public IReadOnlyDictionary<Vector2Int, GridCellData> GetAllOccupiedCells() => _occupiedCells;

        private void OnDrawGizmos()
        {
            if (!_drawDebugGizmos || _occupiedCells == null) return;

            foreach (var kvp in _occupiedCells)
            {
                Vector3 center = CellToWorldCenter(kvp.Key);
                Gizmos.color = kvp.Value.CountsForEnclosure
                    ? new Color(0f, 0.8f, 1f, 0.35f)   // Xanh dương: biên bo kín
                    : new Color(1f, 0.8f, 0f, 0.35f);  // Vàng: công trình không bo kín

                Gizmos.DrawCube(center, new Vector3(_cellSize * 0.95f, _cellSize * 0.95f, 0.1f));
            }
        }
    }
}