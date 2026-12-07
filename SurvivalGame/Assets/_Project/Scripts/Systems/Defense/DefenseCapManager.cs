using UnityEngine;

namespace SurvivalGame.Systems.Defense
{
    /// <summary>
    /// Quản lý vòng đời của DefenseCapModel trong Scene 02_Gameplay.
    /// Cung cấp Instance dùng chung để PowerTower và BaseTower tự đăng ký khi sinh ra lúc runtime.
    /// </summary>
    public class DefenseCapManager : MonoBehaviour
    {
        // Singleton theo Scene: giúp các Prefab tháp vừa Instantiate tự tìm thấy Manager ngay mà không cần kéo tay
        public static DefenseCapManager Instance { get; private set; }

        [Header("Cấu hình Trần điểm gốc (Đồng bộ GameData D-18)")]
        [SerializeField] private int _baseDefenseCap = 120; // Trần gốc mặc định 120 điểm

        [Header("Theo dõi trực tiếp (Chỉ để đọc trong Inspector)")]
        [SerializeField] private int _debugUsedCap;  // Hiển thị điểm đang dùng để bạn soi nhanh khi Play
        [SerializeField] private int _debugMaxCap;   // Hiển thị trần điểm tối đa hiện tại
        [SerializeField] private bool _debugIsOverCap; // Hiện dấu tick nếu đang bị vượt trần (khóa xây mới)

        public DefenseCapModel Model { get; private set; }

        private void Awake()
        {
            // Đảm bảo chỉ có 1 DefenseCapManager hoạt động trong Scene
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Khởi tạo Model thuần C# và lắng nghe sự kiện để cập nhật số hiển thị debug
            Model = new DefenseCapModel(_baseDefenseCap);
            Model.OnDefenseCapChanged += HandleCapChanged;
            HandleCapChanged(Model.UsedCap, Model.MaxCap);
        }

        private void OnDestroy()
        {
            if (Model != null)
                Model.OnDefenseCapChanged -= HandleCapChanged;

            if (Instance == this)
                Instance = null;
        }

        private void HandleCapChanged(int used, int max)
        {
            _debugUsedCap = used;
            _debugMaxCap = max;
            _debugIsOverCap = Model.IsOverCap;

            string status = _debugIsOverCap ? " [VƯỢT TRẦN — KHÓA XÂY/NÂNG CẤP THÁP!]" : "";
            Debug.Log($"[DefenseCap] Điểm phòng thủ hiện tại: {used}/{max}{status}");
        }

        // ===== CÁC NÚT TEST NHANH TRONG INSPECTOR (CHUỘT PHẢI -> CONTEXT MENU) =====

        [ContextMenu("Test 1: Giả lập đặt 1 Pháo Gỗ T1 (+20 điểm dùng)")]
        private void DebugAddFakeCannon()
        {
            if (!Model.CanAffordNew(20))
            {
                Debug.LogWarning($"[Test] KHÔNG ĐỦ ĐIỂM TRẦN để đặt thêm Pháo 20 đ! (Hiện tại: {Model.UsedCap}/{Model.MaxCap})");
                return;
            }

            // Tạo ID giả ngẫu nhiên để mô phỏng 1 khẩu pháo mới
            int fakeId = Random.Range(10000, 99999);
            Model.RegisterUsedSource(fakeId, 20);
        }

        [ContextMenu("Test 2: Giả lập đặt 1 Power Tower Phase 1 (+120 điểm trần)")]
        private void DebugAddFakePowerTower()
        {
            Model.RegisterBonusSource(999, 120); // ID giả 999 đại diện cho 1 Power Tower P1
        }

        [ContextMenu("Test 3: Giả lập phá hủy Power Tower Phase 1 (-120 điểm trần)")]
        private void DebugRemoveFakePowerTower()
        {
            Model.UnregisterBonusSource(999);
        }
    }
}