using System.Collections.Generic;
using UnityEngine;

namespace SurvivalGame.Systems.Grid
{
	/// <summary>
	/// Thuật toán Flood-Fill (BFS) kiểm tra vùng lãnh địa bo kín bởi Tường/Cửa/Bẫy.
	/// </summary>
	public class TerritoryFloodFill : MonoBehaviour
	{
		[Header("Tham chiếu")]
		[SerializeField] private GridSystem _gridSystem;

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

			// Nếu điểm bắt đầu nằm ngay trên biên tường thì không thể loang từ trong lòng
			if (_gridSystem.IsEnclosureBoundary(startCell))
				return false;

			Queue<Vector2Int> queue = new Queue<Vector2Int>();
			queue.Enqueue(startCell);
			enclosedCells.Add(startCell);

			while (queue.Count > 0)
			{
				Vector2Int current = queue.Dequeue();

				// Vượt quá số ô tối đa -> vùng bị hở ra ngoài bản đồ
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

					// Gặp Tường / Cửa / Bẫy -> chặn hướng loang
					if (_gridSystem.IsEnclosureBoundary(next))
						continue;

					enclosedCells.Add(next);
					queue.Enqueue(next);
				}
			}

			// Queue rỗng trước khi chạm giới hạn -> Vùng được bo kín hoàn toàn!
			_isLastCheckEnclosed = true;
			foreach (var cell in enclosedCells)
				_lastEnclosedCells.Add(cell);

			return true;
		}

		// ===== HÀM TEST NHANH TRONG INSPECTOR (CHUỘT PHẢI -> CONTEXT MENU) =====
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

		private void OnDrawGizmos()
		{
			if (!_drawEnclosedArea || !_isLastCheckEnclosed || _gridSystem == null) return;

			Gizmos.color = new Color(0.2f, 1f, 0.2f, 0.25f); // Xanh lá: vùng lãnh địa đã bo kín
			foreach (var cell in _lastEnclosedCells)
			{
				Vector3 center = _gridSystem.CellToWorldCenter(cell);
				Gizmos.DrawCube(center, new Vector3(_gridSystem.CellSize * 0.9f, _gridSystem.CellSize * 0.9f, 0.05f));
			}
		}
	}
}