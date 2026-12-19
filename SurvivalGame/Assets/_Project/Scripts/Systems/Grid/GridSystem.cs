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
        public bool CountsForEnclosure; // Tường, Cửa, Bẫy = true; Lửa trại, Đuốc = false
        public bool BlocksMovement;
    }

    /// <summary>
    /// Hệ thống lưới logic 1x1 (1 Unity Unit = 1m) cho việc đặt công trình, kiểm tra mặt nước
    /// và tìm vị trí dịch chuyển an toàn khi đặt công trình cứng ngay chỗ Player đang đứng.
    /// </summary>
    public class GridSystem : MonoBehaviour
    {
        [Header("Cấu hình Lưới")]
        [SerializeField] private float _cellSize = 1f;
        [SerializeField] private Tilemap _waterTilemap;
        [SerializeField] private LayerMask _obstacleLayerMask; // Layer của ResourceNode, Player, Enemy...

        [Header("Debug Gizmos")]
        [SerializeField] private bool _drawDebugGizmos = true;

        private readonly Dictionary<Vector2Int, GridCellData> _occupiedCells = new();

        public float CellSize => _cellSize;
        public bool HasWaterTilemap => _waterTilemap != null;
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

        /// <summary>
        /// Kiểm tra tọa độ thế giới có nằm trên ô nước của WaterTilemap hay không.
        /// </summary>
        public bool IsWaterAtWorldPos(Vector3 worldPosition)
        {
            if (_waterTilemap == null) return false;
            Vector3Int tileCell = _waterTilemap.WorldToCell(worldPosition);
            return _waterTilemap.HasTile(tileCell);
        }

        /// <summary>
        /// Kiểm tra ô lưới có hợp lệ để đặt công trình mới hay không.
        /// Mặc định ignorePlayer = true để cho phép đặt ngay tại ô Player đang đứng.
        /// </summary>
        public bool CanPlaceAt(Vector2Int cellPos, bool checkPhysicsObstacles = true, bool ignorePlayer = true)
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

        /// <summary>
        /// Kiểm tra Player có đang đứng trùng hoặc chạm vùng thân vào ô công trình sắp đặt hay không.
        /// </summary>
        public bool IsPlayerOverlappingCell(Vector2Int cellPos, Transform playerTransform, float clearanceRadius)
        {
            if (playerTransform == null) return false;

            Vector3 center = CellToWorldCenter(cellPos);
            float halfExtent = (_cellSize * 0.5f) + Mathf.Max(0.15f, clearanceRadius);

            return Mathf.Abs(playerTransform.position.x - center.x) < halfExtent
                && Mathf.Abs(playerTransform.position.y - center.y) < halfExtent;
        }

        /// <summary>
        /// Tìm ô lân cận phù hợp & an toàn nhất (không nước, không công trình cứng, không cây/đá)
        /// để đẩy Player ra khỏi ô công trình cứng vừa đặt.
        /// </summary>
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

            // Quét từng vòng từ gần tới xa (ưu tiên vòng 1 sát cạnh trước)
            for (int ring = 1; ring <= maxRings; ring++)
            {
                bool foundInRing = false;
                float bestScore = float.MinValue;
                Vector2 bestPos = Vector2.zero;

                for (int dx = -ring; dx <= ring; dx++)
                {
                    for (int dy = -ring; dy <= ring; dy++)
                    {
                        // Chỉ xét đúng vành đai của vòng hiện tại
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != ring) continue;

                        Vector2Int candidateCell = new Vector2Int(blockedCell.x + dx, blockedCell.y + dy);
                        Vector2 candidatePos = CellToWorldCenter(candidateCell);

                        if (!IsCellSafeForPlayer(candidateCell, candidatePos, blockedCell, clearance, playerTransform))
                            continue;

                        // Ưu tiên hướng Player đang nghiêng về + gần vị trí đứng cũ + ưu tiên 4 hướng chính hơn góc chéo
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

            // 1. Không đẩy xuống mặt nước
            if (IsWaterAtWorldPos(candidatePos))
                return false;

            // 2. Kiểm tra công trình đã đăng ký trên ô (chỉ cho đứng lên ô trống, Campfire/Torch hoặc Cửa tự mở)
            if (_occupiedCells.TryGetValue(candidateCell, out GridCellData cellData) && cellData.BlocksMovement)
            {
                BaseBuilding b = cellData.BuildingObject != null ? cellData.BuildingObject.GetComponent<BaseBuilding>() : null;
                bool playerCanPass = b != null && b.Data != null && (b.Data.zombiePassThrough || b.Data.autoOpenForPlayer);
                if (!playerCanPass) return false;
            }

            // 3. Kiểm tra vật cản vật lý cứng (cây, đá, tường đặt sẵn trong Scene, Zombie...)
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

            // Nếu đứng đúng tâm ô -> đẩy lùi ngược hướng nhân vật đang nhìn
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
