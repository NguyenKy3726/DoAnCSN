using UnityEngine;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Systems.Defense;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Systems.Factories
{
    /// <summary>
    /// Factory Pattern: Nhận duy nhất 1 BuildingDataSO + tọa độ ô lưới -> kiểm tra điều kiện -> sinh Prefab -> nạp SO -> đăng ký lưới.
    /// </summary>
    public class BuildingFactory : MonoBehaviour
    {
        [Header("Tham chiếu Hệ thống & Cấu hình")]
        [SerializeField] private GridSystem _gridSystem;         // Kiểm tra ô trống & đăng ký ô lưới
        [SerializeField] private WorldConfigSO _worldConfig;     // Truyền luật chung xuống mọi công trình mới sinh
        [SerializeField] private Transform _buildingsParent;     // Thư mục BuildingsContainer gom gọn công trình trên Hierarchy

        [Header("Dữ liệu Test nhanh (Kéo BuildingDataSO vào đây)")]
        [SerializeField] private BuildingDataSO _testBuildingData; // VD: Wall_T1_Data

        /// <summary>
        /// Khởi tạo công trình từ BuildingDataSO tại ô lưới chỉ định.
        /// </summary>
        public BaseBuilding CreateBuilding(BuildingDataSO data, Vector2Int cellPos, float hpRatio = 1f)
        {
            // 1. Kiểm tra an toàn tham chiếu
            if (_gridSystem == null || data == null || data.prefab == null)
            {
                Debug.LogWarning("[BuildingFactory] Thiếu GridSystem, BuildingDataSO hoặc prefab bên trong SO!");
                return null;
            }

            // 2. Kiểm tra ô lưới có trống và hợp lệ không
            if (!_gridSystem.CanPlaceAt(cellPos))
            {
                Debug.LogWarning($"[BuildingFactory] Không thể đặt {data.buildingId} tại ô {cellPos} (ô bị chiếm hoặc vướng vật cản).");
                return null;
            }

            // 3. Kiểm tra điểm trần phòng thủ (nếu công trình tốn điểm trần như Tháp Điện / Pháo)
            if (data.defenseCapCost > 0 && DefenseCapManager.Instance != null)
            {
                if (!DefenseCapManager.Instance.Model.CanAffordNew(data.defenseCapCost))
                {
                    Debug.LogWarning($"[BuildingFactory] KHÔNG ĐỦ ĐIỂM TRẦN để đặt {data.displayName} (tốn {data.defenseCapCost} đ)!");
                    return null;
                }
            }

            // 4. Tính tâm ô lưới 1x1 và sinh Prefab từ data.prefab
            Vector3 worldPos = _gridSystem.CellToWorldCenter(cellPos);
            GameObject instanceObj = Instantiate(data.prefab, worldPos, Quaternion.identity, _buildingsParent);
            instanceObj.name = $"{data.buildingId}_{cellPos.x}_{cellPos.y}";

            // 5. Nạp dữ liệu SO và WorldConfig vào BaseBuilding
            BaseBuilding building = instanceObj.GetComponent<BaseBuilding>();
            if (building == null)
            {
                Debug.LogError($"[BuildingFactory] Prefab của {data.buildingId} chưa gắn script BaseBuilding!");
                Destroy(instanceObj);
                return null;
            }

            building.Initialize(data, cellPos, _gridSystem, _worldConfig, hpRatio);

            // 6. Đăng ký ô lưới vào GridSystem theo đúng thuộc tính trong SO
            _gridSystem.RegisterCell(new GridCellData
            {
                CellPosition = cellPos,
                BuildingObject = instanceObj,
                BuildingId = data.buildingId,
                CountsForEnclosure = data.countsAsBoundary,
                BlocksMovement = !data.zombiePassThrough
            });

            return building;
        }

        // ===== CÁC NÚT TEST NHANH TRONG INSPECTOR (ĐỌC HOÀN TOÀN TỪ SO) =====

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