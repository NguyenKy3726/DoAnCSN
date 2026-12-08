using UnityEngine;
using UnityEngine.InputSystem;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Systems.Defense;
using SurvivalGame.Systems.Factories;

namespace SurvivalGame.Systems.Grid
{
    /// <summary>
    /// Điều khiển đặt công trình bám lưới 1x1 với bóng mờ xanh/đỏ.
    /// Đọc tầm xây từ WorldConfigSO và đọc thông tin công trình từ BuildingDataSO.
    /// </summary>
    public class BuildingPlacementController : MonoBehaviour
    {
        [Header("Tham chiếu Hệ thống & Cấu hình")]
        [SerializeField] private Camera _mainCamera;
        [SerializeField] private GridSystem _gridSystem;
        [SerializeField] private BuildingFactory _buildingFactory;
        [SerializeField] private WorldConfigSO _worldConfig;     // Đọc tầm tay xây dựng (maxBuildRange)
        [SerializeField] private Transform _playerTransform;

        [Header("Bóng mờ hiển thị (Ghost Preview)")]
        [SerializeField] private SpriteRenderer _ghostRenderer;
        [SerializeField] private Color _validColor = new Color(0.2f, 1f, 0.2f, 0.5f);   // Xanh: đặt được
        [SerializeField] private Color _invalidColor = new Color(1f, 0.2f, 0.2f, 0.5f); // Đỏ: bị chặn

        [Header("Công trình đang chọn để xây (Chỉ cần kéo 1 file BuildingDataSO)")]
        [SerializeField] private BuildingDataSO _selectedData;

        private bool _isBuildMode;
        private Vector2Int _currentCell;
        private bool _canPlaceCurrentCell;

        private void Awake()
        {
            if (_mainCamera == null)
                _mainCamera = Camera.main;

            SetBuildMode(false);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null) return;

            // Nhấn phím B để bật/tắt nhanh chế độ xây dựng
            if (keyboard.bKey.wasPressedThisFrame)
            {
                SetBuildMode(!_isBuildMode);
            }

            if (!_isBuildMode) return;

            // Nhấn ESC hoặc Chuột phải để thoát chế độ xây
            if (keyboard.escapeKey.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)
            {
                SetBuildMode(false);
                return;
            }

            UpdateGhostPreview(mouse);

            if (mouse.leftButton.wasPressedThisFrame && _canPlaceCurrentCell)
            {
                TryPlaceSelectedBuilding();
            }
        }

        /// <summary>
        /// Cho phép Hotbar/UI ở Bước 10 chọn công trình cần xây bằng cách truyền BuildingDataSO vào.
        /// </summary>
        public void SelectBuildingToPlace(BuildingDataSO data)
        {
            _selectedData = data;
            SetBuildMode(data != null);
        }

        public void SetBuildMode(bool active)
        {
            _isBuildMode = active && _selectedData != null;

            if (_ghostRenderer != null)
            {
                _ghostRenderer.gameObject.SetActive(_isBuildMode);
            }

            Debug.Log($"[Placement] Chế độ xây dựng: {(_isBuildMode ? $"BẬT ({_selectedData.displayName})" : "TẮT")}");
        }

        private void UpdateGhostPreview(Mouse mouse)
        {
            if (_mainCamera == null || _gridSystem == null || _ghostRenderer == null || _selectedData == null) return;

            Vector2 mouseScreenPos = mouse.position.ReadValue();
            Vector3 mouseWorldPos = _mainCamera.ScreenToWorldPoint(new Vector3(mouseScreenPos.x, mouseScreenPos.y, 0f));
            mouseWorldPos.z = 0f;

            _currentCell = _gridSystem.WorldToCell(mouseWorldPos);
            Vector3 snappedCenter = _gridSystem.CellToWorldCenter(_currentCell);
            _ghostRenderer.transform.position = snappedCenter;

            // 1. Kiểm tra tầm tay xây dựng từ WorldConfigSO
            float maxRange = _worldConfig != null ? _worldConfig.maxBuildRange : 5f;
            bool inRange = _playerTransform == null ||
                           Vector2.Distance(_playerTransform.position, snappedCenter) <= maxRange;

            // 2. Kiểm tra đủ điểm trần phòng thủ (nếu công trình tốn điểm trần)
            bool hasCap = _selectedData.defenseCapCost <= 0 ||
                          DefenseCapManager.Instance == null ||
                          DefenseCapManager.Instance.Model.CanAffordNew(_selectedData.defenseCapCost);

            // 3. Kiểm tra ô đất trống & không đè vật cản
            _canPlaceCurrentCell = inRange && hasCap && _gridSystem.CanPlaceAt(_currentCell, checkPhysicsObstacles: true);

            _ghostRenderer.color = _canPlaceCurrentCell ? _validColor : _invalidColor;
        }

        private void TryPlaceSelectedBuilding()
        {
            if (_buildingFactory == null || _selectedData == null) return;

            BaseBuilding placed = _buildingFactory.CreateBuilding(_selectedData, _currentCell, hpRatio: 1f);
            if (placed != null)
            {
                Debug.Log($"[Placement] Đã xây {_selectedData.displayName} ({_selectedData.buildingId}) tại ô {_currentCell}");
            }
        }
    }
}