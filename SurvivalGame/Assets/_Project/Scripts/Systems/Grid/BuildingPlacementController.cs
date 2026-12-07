using UnityEngine;
using UnityEngine.InputSystem; // Dùng Unity Input System mới (Mouse.current / Keyboard.current)
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Systems.Factories;

namespace SurvivalGame.Systems.Grid
{
    /// <summary>
    /// Điều khiển việc đặt công trình bám lưới 1x1 bằng chuột, hiển thị bóng mờ xanh/đỏ.
    /// </summary>
    public class BuildingPlacementController : MonoBehaviour
    {
        [Header("Tham chiếu Hệ thống")]
        [SerializeField] private Camera _mainCamera;             // Camera chính để đổi tọa độ chuột -> tọa độ thế giới
        [SerializeField] private GridSystem _gridSystem;         // Dùng để chuyển tọa độ lưới & kiểm tra CanPlaceAt()
        [SerializeField] private BuildingFactory _buildingFactory; // Dùng để sinh công trình thật khi bấm chuột trái
        [SerializeField] private Transform _playerTransform;     // Vị trí Player để giới hạn tầm tay xây dựng

        [Header("Cấu hình Xây dựng")]
        [SerializeField] private float _maxBuildRange = 5f;      // Khoảng cách tối đa từ Player tới ô xây (5m = 5 ô)
        [SerializeField] private Color _validColor = new Color(0.2f, 1f, 0.2f, 0.5f);   // Xanh lá mờ: đặt được
        [SerializeField] private Color _invalidColor = new Color(1f, 0.2f, 0.2f, 0.5f); // Đỏ mờ: bị chặn

        [Header("Bóng mờ hiển thị (Ghost Preview)")]
        [SerializeField] private SpriteRenderer _ghostRenderer;  // Hình ảnh bóng mờ đi theo chuột

        [Header("Công trình đang chọn để xây (Test & Runtime)")]
        [SerializeField] private BaseBuilding _selectedPrefab;   // Prefab công trình sẽ đặt (VD: Wall_T1_Test)
        [SerializeField] private BuildingDataSO _selectedData;   // Dữ liệu SO của công trình (có thể để trống khi test)
        [SerializeField] private string _selectedBuildingId = "WALL_T1";
        [SerializeField] private float _selectedMaxHp = 200f;
        [SerializeField] private bool _countsForEnclosure = true; // Tường/Cửa/Bẫy = true; Đuốc/Lửa trại = false
        [SerializeField] private bool _blocksMovement = true;

        private bool _isBuildMode;             // Đang bật hay tắt chế độ xây dựng
        private Vector2Int _currentCell;       // Ô lưới hiện tại con trỏ chuột đang chỉ vào
        private bool _canPlaceCurrentCell;     // Ô hiện tại có hợp lệ để đặt không

        private void Awake()
        {
            // Tự động lấy Main Camera nếu quên kéo trong Inspector
            if (_mainCamera == null)
                _mainCamera = Camera.main;

            // Tắt bóng mờ khi mới vào game
            SetBuildMode(false);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null) return;

            // 1. Nhấn phím B để bật/tắt nhanh chế độ xây dựng (dùng để test trực tiếp)
            if (keyboard.bKey.wasPressedThisFrame)
            {
                SetBuildMode(!_isBuildMode);
            }

            if (!_isBuildMode) return;

            // 2. Nhấn ESC hoặc Chuột phải để thoát chế độ xây
            if (keyboard.escapeKey.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)
            {
                SetBuildMode(false);
                return;
            }

            // 3. Cập nhật vị trí bóng mờ bám khít ô lưới 1x1 theo chuột
            UpdateGhostPreview(mouse);

            // 4. Nhấn Chuột trái để đặt công trình nếu ô hợp lệ
            if (mouse.leftButton.wasPressedThisFrame && _canPlaceCurrentCell)
            {
                TryPlaceSelectedBuilding();
            }
        }

        /// <summary>
        /// Bật hoặc tắt chế độ xây dựng (hiện/ẩn bóng mờ).
        /// </summary>
        public void SetBuildMode(bool active)
        {
            _isBuildMode = active;

            if (_ghostRenderer != null)
            {
                _ghostRenderer.gameObject.SetActive(active);
            }

            Debug.Log($"[Placement] Chế độ xây dựng: {(active ? "BẬT (Bấm Chuột trái để đặt, Chuột phải/ESC để hủy)" : "TẮT")}");
        }

        /// <summary>
        /// Tính tọa độ ô lưới dưới con trỏ chuột, đặt bóng mờ vào tâm ô và đổi màu xanh/đỏ.
        /// </summary>
        private void UpdateGhostPreview(Mouse mouse)
        {
            if (_mainCamera == null || _gridSystem == null || _ghostRenderer == null) return;

            // Đổi tọa độ chuột trên màn hình sang tọa độ thế giới 2D
            Vector2 mouseScreenPos = mouse.position.ReadValue();
            Vector3 mouseWorldPos = _mainCamera.ScreenToWorldPoint(new Vector3(mouseScreenPos.x, mouseScreenPos.y, 0f));
            mouseWorldPos.z = 0f;

            // Khớp vào tâm ô lưới 1x1 (Grid Snapping)
            _currentCell = _gridSystem.WorldToCell(mouseWorldPos);
            Vector3 snappedCenter = _gridSystem.CellToWorldCenter(_currentCell);
            _ghostRenderer.transform.position = snappedCenter;

            // Kiểm tra điều kiện: (1) Trong tầm tay Player VÀ (2) Ô lưới hợp lệ (không đè nước/cây/tường)
            bool inRange = _playerTransform == null ||
                           Vector2.Distance(_playerTransform.position, snappedCenter) <= _maxBuildRange;

            _canPlaceCurrentCell = inRange && _gridSystem.CanPlaceAt(_currentCell, checkPhysicsObstacles: true);

            // Đổi màu bóng mờ: Xanh = đặt được, Đỏ = bị chặn
            _ghostRenderer.color = _canPlaceCurrentCell ? _validColor : _invalidColor;
        }

        /// <summary>
        /// Gọi BuildingFactory để sinh công trình thật tại ô đang chọn.
        /// </summary>
        private void TryPlaceSelectedBuilding()
        {
            if (_buildingFactory == null || _selectedPrefab == null) return;

            BaseBuilding placed = _buildingFactory.CreateBuilding(
                prefab: _selectedPrefab,
                data: _selectedData,
                cellPos: _currentCell,
                buildingId: _selectedBuildingId,
                maxHp: _selectedMaxHp,
                countsForEnclosure: _countsForEnclosure,
                blocksMovement: _blocksMovement,
                hpRatio: 1f
            );

            if (placed != null)
            {
                Debug.Log($"[Placement] Đã xây {_selectedBuildingId} tại ô {_currentCell}");
            }
        }
    }
}