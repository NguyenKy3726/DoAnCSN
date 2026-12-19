using UnityEngine;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Systems.Defense;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Systems.Factories
{
    /// <summary>
    /// Factory Pattern: Nhận duy nhất 1 BuildingDataSO + tọa độ ô lưới -> kiểm tra điều kiện -> sinh Prefab -> nạp SO -> đăng ký lưới.
    /// Tự động đẩy người chơi sang ô an toàn lân cận nếu công trình cứng được đặt trùng vị trí người chơi đứng.
    /// </summary>
    public class BuildingFactory : MonoBehaviour
    {
        [Header("Tham chiếu Hệ thống & Cấu hình")]
        [SerializeField] private GridSystem _gridSystem;
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private Transform _buildingsParent;

        [Header("Dữ liệu Test nhanh (Kéo BuildingDataSO vào đây)")]
        [SerializeField] private BuildingDataSO _testBuildingData;

        private PlayerController _cachedPlayer;

        /// <summary>
        /// Khởi tạo công trình từ BuildingDataSO tại ô lưới chỉ định.
        /// </summary>
        public BaseBuilding CreateBuilding(
            BuildingDataSO data,
            Vector2Int cellPos,
            float hpRatio = 1f,
            bool pushOverlappingPlayer = true,
            bool checkPhysicsObstacles = true)
        {
            // 1. Kiểm tra an toàn tham chiếu
            if (_gridSystem == null || data == null || data.prefab == null)
            {
                Debug.LogWarning("[BuildingFactory] Thiếu GridSystem, BuildingDataSO hoặc prefab bên trong SO!");
                return null;
            }

            // 2. Kiểm tra ô lưới trống (cho phép đặt trùng vị trí Player vì ignorePlayer = true)
            if (!_gridSystem.CanPlaceAt(cellPos, checkPhysicsObstacles: checkPhysicsObstacles, ignorePlayer: true))
            {
                Debug.LogWarning($"[BuildingFactory] Không thể đặt {data.buildingId} tại ô {cellPos} (ô bị chiếm hoặc vướng vật cản).");
                return null;
            }

            // 3. Kiểm tra điểm trần phòng thủ
            if (data.defenseCapCost > 0 && DefenseCapManager.Instance != null)
            {
                if (!DefenseCapManager.Instance.Model.CanAffordNew(data.defenseCapCost))
                {
                    Debug.LogWarning($"[BuildingFactory] KHÔNG ĐỦ ĐIỂM TRẦN để đặt {data.displayName} (tốn {data.defenseCapCost} đ)!");
                    return null;
                }
            }

            // 4. Kiểm tra trường hợp đặt công trình CỨNG (không thể đi xuyên) lên đúng chỗ Player đang đứng
            bool needsPushPlayer = false;
            Vector2 pushTargetPos = Vector2.zero;
            bool playerCanPassThrough = data.zombiePassThrough || data.autoOpenForPlayer;

            if (pushOverlappingPlayer && !playerCanPassThrough)
            {
                PlayerController player = ResolvePlayer();
                float clearance = _worldConfig != null ? _worldConfig.playerPushClearanceRadius : 0.35f;

                if (player != null && _gridSystem.IsPlayerOverlappingCell(cellPos, player.transform, clearance))
                {
                    if (!_gridSystem.TryFindSafePushPosition(cellPos, player.transform, _worldConfig, out pushTargetPos))
                    {
                        Debug.LogWarning($"[BuildingFactory] Không còn ô trống an toàn xung quanh để đẩy Player khi đặt {data.displayName}!");
                        return null;
                    }
                    needsPushPlayer = true;
                }
            }

            // 5. Tính tâm ô lưới 1x1 và sinh Prefab từ data.prefab
            Vector3 worldPos = _gridSystem.CellToWorldCenter(cellPos);
            GameObject instanceObj = Instantiate(data.prefab, worldPos, Quaternion.identity, _buildingsParent);
            instanceObj.name = $"{data.buildingId}_{cellPos.x}_{cellPos.y}";

            // 6. Nạp dữ liệu SO và WorldConfig vào BaseBuilding
            BaseBuilding building = instanceObj.GetComponent<BaseBuilding>();
            if (building == null)
            {
                Debug.LogError($"[BuildingFactory] Prefab của {data.buildingId} chưa gắn script BaseBuilding!");
                Destroy(instanceObj);
                return null;
            }

            building.Initialize(data, cellPos, _gridSystem, _worldConfig, hpRatio);

            // 7. Đăng ký ô lưới vào GridSystem theo đúng thuộc tính trong SO
            _gridSystem.RegisterCell(new GridCellData
            {
                CellPosition = cellPos,
                BuildingObject = instanceObj,
                BuildingId = data.buildingId,
                CountsForEnclosure = data.countsAsBoundary,
                BlocksMovement = !data.zombiePassThrough
            });

            // 8. Đẩy Player mượt sang vị trí an toàn ngay sau khi đặt xong công trình cứng
            if (needsPushPlayer)
            {
                RelocatePlayerSafely(ResolvePlayer(), pushTargetPos);
            }

            return building;
        }

        private PlayerController ResolvePlayer()
        {
            if (_cachedPlayer == null)
                _cachedPlayer = FindFirstObjectByType<PlayerController>();
            return _cachedPlayer;
        }

        private static void RelocatePlayerSafely(PlayerController player, Vector2 destination)
        {
            if (player == null) return;

            player.transform.position = new Vector3(destination.x, destination.y, 0f);

            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.position = destination;
                rb.linearVelocity = Vector2.zero;
            }

            Physics2D.SyncTransforms();
            Debug.Log($"[BuildingFactory] Đã đẩy Player ra vị trí an toàn ({destination.x:F2}, {destination.y:F2}) sau khi đặt công trình cứng.");
        }

        // ===== CÁC NÚT TEST NHANH TRONG INSPECTOR =====

        private BaseBuilding _lastSpawnedTest;

        [ContextMenu("Test 1: Sinh công trình mẫu tại ô (1, 0)")]
        private void DebugSpawnTestWall()
        {
            _lastSpawnedTest = CreateBuilding(_testBuildingData, new Vector2Int(1, 0), hpRatio: 1f);
        }

        [ContextMenu("Test 2: Đánh công trình mẫu mất 80 HP (IDamageable)")]
        private void DebugDamageTestWall()
        {
            if (_lastSpawnedTest == null) return;
            _lastSpawnedTest.TakeDamage(new Core.DamageInfo { Amount = 80f, IsPlayerAttack = false });
        }

        [ContextMenu("Test 3: Sửa công trình bằng Cờ lê theo WorldConfig (IRepairable)")]
        private void DebugRepairTestWall()
        {
            if (_lastSpawnedTest == null) return;
            float percent = _worldConfig != null ? _worldConfig.wrenchRepairPercent : 0.15f;
            _lastSpawnedTest.RepairByPercent(percent);
        }

        [ContextMenu("Test 4: Đập 1 nhát Búa thu hồi (IDismantlable)")]
        private void DebugDismantleHammerTestWall()
        {
            if (_lastSpawnedTest == null) return;
            _lastSpawnedTest.ApplyDismantleHit(1f, isHammer: true);
        }
    }
}
