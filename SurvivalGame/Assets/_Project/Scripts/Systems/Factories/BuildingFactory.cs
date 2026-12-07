using UnityEngine;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Systems.Factories
{
    /// <summary>
    /// Factory Pattern: Tập trung quy trình khởi tạo công trình, truyền dữ liệu SO và đăng ký vào GridSystem.
    /// </summary>
    public class BuildingFactory : MonoBehaviour
    {
        [Header("Tham chiếu Hệ thống")]
        [SerializeField] private GridSystem _gridSystem;       // Dùng để kiểm tra & đăng ký ô lưới
        [SerializeField] private Transform _buildingsParent;   // Thư mục cha trên Hierarchy để gom gọn các công trình sinh ra

        [Header("Dữ liệu Test nhanh (Bước 7.2)")]
        [SerializeField] private BaseBuilding _testWallPrefab; // Prefab tường mẫu để test nhanh Factory

        /// <summary>
        /// Khởi tạo một công trình tại ô lưới chỉ định. Trả về null nếu ô không hợp lệ.
        /// </summary>
        public BaseBuilding CreateBuilding(
            BaseBuilding prefab,
            BuildingDataSO data,
            Vector2Int cellPos,
            string buildingId,
            float maxHp,
            bool countsForEnclosure,
            bool blocksMovement,
            float hpRatio = 1f)
        {
            // 1. Kiểm tra an toàn tham chiếu & tính hợp lệ của ô lưới
            if (_gridSystem == null || prefab == null)
            {
                Debug.LogWarning("[BuildingFactory] Thiếu GridSystem hoặc Prefab!");
                return null;
            }

            if (!_gridSystem.CanPlaceAt(cellPos))
            {
                Debug.LogWarning($"[BuildingFactory] Không thể đặt công trình tại ô {cellPos} (đã bị chiếm hoặc vướng vật cản).");
                return null;
            }

            // 2. Tính tọa độ tâm ô lưới (1 Unit = 1m) và sinh Prefab
            Vector3 worldPos = _gridSystem.CellToWorldCenter(cellPos);
            BaseBuilding instance = Instantiate(prefab, worldPos, Quaternion.identity, _buildingsParent);
            instance.name = $"{buildingId}_{cellPos.x}_{cellPos.y}";

            // 3. Truyền dữ liệu khởi tạo vào công trình
            instance.Initialize(data, cellPos, _gridSystem, maxHp, hpRatio);

            // 4. Đăng ký ô lưới vào GridSystem (để thuật toán BFS và kiểm tra va chạm nhận biết)
            _gridSystem.RegisterCell(new GridCellData
            {
                CellPosition = cellPos,
                BuildingObject = instance.gameObject,
                BuildingId = buildingId,
                CountsForEnclosure = countsForEnclosure,
                BlocksMovement = blocksMovement
            });

            return instance;
        }

        // ===== HÀM TEST NHANH TRONG INSPECTOR (CHUỘT PHẢI -> CONTEXT MENU) =====

        private BaseBuilding _lastSpawnedTest; // Giữ tham chiếu công trình vừa sinh để bấm test đánh/sửa/tháo

        [ContextMenu("Test 1: Sinh 1 Tường mẫu tại ô (1, 0)")]
        private void DebugSpawnTestWall()
        {
            _lastSpawnedTest = CreateBuilding(
                prefab: _testWallPrefab,
                data: null,
                cellPos: new Vector2Int(1, 0),
                buildingId: "WALL_T1",
                maxHp: 200f,
                countsForEnclosure: true,
                blocksMovement: true,
                hpRatio: 1f
            );
        }

        [ContextMenu("Test 2: Đánh Tường mẫu mất 80 HP (IDamageable)")]
        private void DebugDamageTestWall()
        {
            if (_lastSpawnedTest == null) return;
            _lastSpawnedTest.TakeDamage(new Core.DamageInfo { Amount = 80f, IsPlayerAttack = false });
        }

        [ContextMenu("Test 3: Sửa Tường mẫu 15% bằng Cờ lê (IRepairable)")]
        private void DebugRepairTestWall()
        {
            if (_lastSpawnedTest == null) return;
            _lastSpawnedTest.RepairByPercent(0.15f);
        }

        [ContextMenu("Test 4: Đập 1 nhát Búa thu hồi (IDismantlable)")]
        private void DebugDismantleHammerTestWall()
        {
            if (_lastSpawnedTest == null) return;
            _lastSpawnedTest.ApplyDismantleHit(1f, isHammer: true);
        }
    }
}