using System.Collections.Generic;
using UnityEngine;

namespace SurvivalGame.Systems.Grid
{
    /// <summary>
    /// Thuật toán Flood-Fill (BFS) kiểm tra vùng lãnh địa bo kín bởi Tường/Cửa/Bẫy và địa hình tự nhiên.
    /// </summary>
    public class TerritoryFloodFill : MonoBehaviour
    {
        [Header("Tham chiếu")]
        [SerializeField] private GridSystem _gridSystem;
        [SerializeField] private Transform _playerTransform;

        [Header("Giới hạn tìm kiếm BFS")]
        [Tooltip("Số ô tối đa BFS được phép loang. Vượt quá mức này coi như vùng hở (không bo kín).")]
        [SerializeField] private int _maxSearchCells = 400;

        [Header("Debug Gizmos")]
        [SerializeField] private bool _drawEnclosedArea = true;

        private readonly HashSet<Vector2Int> _lastEnclosedCells = new();
        private bool _isLastCheckEnclosed;

        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

        public bool IsLastCheckEnclosed => _isLastCheckEnclosed;
        public IReadOnlyCollection<Vector2Int> LastEnclosedCells => _lastEnclosedCells;

        /// <summary>
        /// Chạy BFS từ ô startCell. Trả về true nếu vùng được bo kín hoàn toàn trong giới hạn _maxSearchCells.
        /// </summary>
        public bool CheckEnclosure(Vector2Int startCell, out HashSet<Vector2Int> enclosedCells)
        {
            enclosedCells = new HashSet<Vector2Int>();
            _lastEnclosedCells.Clear();
            _isLastCheckEnclosed = false;

            if (_gridSystem == null)
            {
                Debug.LogWarning("[TerritoryFloodFill] Chưa gắn tham chiếu GridSystem!");
                return false;
            }

            if (_gridSystem.IsEnclosureBoundary(startCell))
                return false;

            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            queue.Enqueue(startCell);
            enclosedCells.Add(startCell);

            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();

                if (enclosedCells.Count > _maxSearchCells)
                {
                    enclosedCells.Clear();
                    return false;
                }

                foreach (Vector2Int dir in Directions)
                {
                    Vector2Int next = current + dir;

                    if (enclosedCells.Contains(next))
                        continue;

                    if (_gridSystem.IsEnclosureBoundary(next))
                        continue;

                    enclosedCells.Add(next);
                    queue.Enqueue(next);
                }
            }

            _isLastCheckEnclosed = true;
            foreach (var cell in enclosedCells)
                _lastEnclosedCells.Add(cell);

            return true;
        }

        /// <summary>
        /// Thu thập TOÀN BỘ ô nằm trong mọi vùng lãnh địa bo kín của nhân vật
        /// (bảo vệ cả khi Player đang đứng trong nhà lẫn đang đi khai thác bên ngoài lúc tạnh mưa).
        /// </summary>
        public void CollectAllEnclosedCells(Vector2Int playerCell, HashSet<Vector2Int> result)
        {
            if (result == null) return;
            result.Clear();
            _lastEnclosedCells.Clear();
            _isLastCheckEnclosed = false;

            if (_gridSystem == null) return;

            HashSet<Vector2Int> knownOpenCells = new HashSet<Vector2Int>();
            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            List<Vector2Int> component = new List<Vector2Int>();

            // 1. Quét vùng nơi Player đang đứng
            ExploreComponent(playerCell, result, knownOpenCells, queue, component);

            // 2. Quét các ô liền kề của mọi công trình biên mà Player đã xây (phát hiện căn cứ kín ngay cả khi Player đứng ngoài)
            IReadOnlyDictionary<Vector2Int, GridCellData> occupied = _gridSystem.GetAllOccupiedCells();
            foreach (var kvp in occupied)
            {
                if (!kvp.Value.CountsForEnclosure) continue;

                Vector2Int wallCell = kvp.Key;
                for (int i = 0; i < Directions.Length; i++)
                {
                    ExploreComponent(wallCell + Directions[i], result, knownOpenCells, queue, component);
                }
            }

            if (result.Count > 0)
            {
                _isLastCheckEnclosed = true;
                foreach (Vector2Int c in result)
                    _lastEnclosedCells.Add(c);
            }
        }

        private void ExploreComponent(
            Vector2Int startCell,
            HashSet<Vector2Int> enclosedResult,
            HashSet<Vector2Int> knownOpenCells,
            Queue<Vector2Int> queue,
            List<Vector2Int> component)
        {
            if (_gridSystem.IsEnclosureBoundary(startCell) ||
                enclosedResult.Contains(startCell) ||
                knownOpenCells.Contains(startCell))
                return;

            queue.Clear();
            component.Clear();

            HashSet<Vector2Int> localVisited = new HashSet<Vector2Int> { startCell };
            queue.Enqueue(startCell);
            component.Add(startCell);

            bool isOpenToWorld = false;

            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();

                if (component.Count > _maxSearchCells)
                {
                    isOpenToWorld = true;
                    break;
                }

                for (int i = 0; i < Directions.Length; i++)
                {
                    Vector2Int next = current + Directions[i];

                    if (localVisited.Contains(next) || _gridSystem.IsEnclosureBoundary(next))
                        continue;

                    // Chạm vào thành phần đã biết là hở -> cả vùng này chắc chắn hở
                    if (knownOpenCells.Contains(next))
                    {
                        isOpenToWorld = true;
                        break;
                    }

                    localVisited.Add(next);
                    component.Add(next);
                    queue.Enqueue(next);
                }

                if (isOpenToWorld) break;
            }

            if (isOpenToWorld)
            {
                for (int i = 0; i < component.Count; i++)
                    knownOpenCells.Add(component[i]);
            }
            else
            {
                for (int i = 0; i < component.Count; i++)
                    enclosedResult.Add(component[i]);
            }
        }

        // ===== HÀM TEST NHANH TRONG INSPECTOR =====
        [ContextMenu("Test BFS: Tạo khung tường 5x5 kín tại (0,0)")]
        private void DebugTestEnclosedBox()
        {
            if (_gridSystem == null) return;

            for (int x = -2; x <= 2; x++)
            {
                for (int y = -2; y <= 2; y++)
                {
                    if (Mathf.Abs(x) == 2 || Mathf.Abs(y) == 2)
                    {
                        _gridSystem.RegisterCell(new GridCellData
                        {
                            CellPosition = new Vector2Int(x, y),
                            BuildingId = "TEST_WALL",
                            CountsForEnclosure = true,
                            BlocksMovement = true
                        });
                    }
                }
            }

            bool isClosed = CheckEnclosure(Vector2Int.zero, out var cells);
            Debug.Log($"[Test BFS Kín] Kết quả: {(isClosed ? "BO KÍN" : "BỊ HỞ")} | Số ô bên trong: {cells.Count} (Kỳ vọng: 9)");
        }

        [ContextMenu("Test BFS: Đục 1 lỗ tường tại (2,0) và kiểm tra lại")]
        private void DebugTestOpenBox()
        {
            if (_gridSystem == null) return;

            _gridSystem.UnregisterCell(new Vector2Int(2, 0));
            bool isClosed = CheckEnclosure(Vector2Int.zero, out var cells);
            Debug.Log($"[Test BFS Hở] Kết quả: {(isClosed ? "BO KÍN" : "BỊ HỞ")} | Số ô bên trong: {cells.Count} (Kỳ vọng: BỊ HỞ, 0)");
        }

        [ContextMenu("Kiểm tra BFS tại vị trí Player hiện tại")]
        private void DebugCheckAroundPlayer()
        {
            if (_gridSystem == null || _playerTransform == null)
            {
                Debug.LogWarning("[TerritoryFloodFill] Hãy kéo cả GridSystem và Player vào Inspector trước!");
                return;
            }

            Vector2Int playerCell = _gridSystem.WorldToCell(_playerTransform.position);
            bool isClosed = CheckEnclosure(playerCell, out var cells);
            Debug.Log($"[BFS quanh Player tại {playerCell}] Kết quả: {(isClosed ? "BO KÍN" : "BỊ HỞ")} | Số ô bên trong: {cells.Count}");
        }

        private void OnDrawGizmos()
        {
            if (!_drawEnclosedArea || !_isLastCheckEnclosed || _gridSystem == null) return;

            Gizmos.color = new Color(0.2f, 1f, 0.2f, 0.25f);
            foreach (var cell in _lastEnclosedCells)
            {
                Vector3 center = _gridSystem.CellToWorldCenter(cell);
                Gizmos.DrawCube(center, new Vector3(_gridSystem.CellSize * 0.9f, _gridSystem.CellSize * 0.9f, 0.05f));
            }
        }
    }
}