using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Systems.Defense;
using SurvivalGame.Systems.Factories;

namespace SurvivalGame.Systems.Grid
{
    /// <summary>
    /// Điều khiển đặt công trình bám lưới 1x1 với bóng mờ xanh/đỏ.
    /// Tự động kích hoạt khi chọn ô Hotbar chứa BuildingKit và tiêu hao 1 kit sau khi đặt.
    /// Đọc 100% thông số từ WorldConfigSO & BuildingDataSO (Zero-Hardcode).
    /// </summary>
    public class BuildingPlacementController : MonoBehaviour
    {
        [Header("Tham chiếu Hệ thống & Cấu hình")]
        [SerializeField] private Camera _mainCamera;
        [SerializeField] private GridSystem _gridSystem;
        [SerializeField] private BuildingFactory _buildingFactory;
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private Transform _playerTransform;
        [SerializeField] private PlayerInventoryController _playerInventory;
        [SerializeField] private PlayerTargetSelector _targetSelector;

        [Header("Bóng mờ hiển thị (Ghost Preview)")]
        [SerializeField] private SpriteRenderer _ghostRenderer;
        [SerializeField] private Color _validColor = new Color(0.2f, 1f, 0.2f, 0.5f);   // Xanh: đặt được
        [SerializeField] private Color _invalidColor = new Color(1f, 0.2f, 0.2f, 0.5f); // Đỏ: bị chặn

        [Header("Công trình đang chọn để xây (Tự đồng bộ từ Hotbar hoặc kéo test tay)")]
        [SerializeField] private BuildingDataSO _selectedData;

        private bool _isBuildMode;
        private bool _usingInventoryKit;
        private int _activeKitSlotIndex = -1;
        private ItemDataSO _activeKitItem;
        private Vector2Int _currentCell;
        private bool _canPlaceCurrentCell;

        public bool IsBuildModeActive => _isBuildMode;
        public int LastBuildModeChangedFrame { get; private set; } = -1;

        private void Awake()
        {
            if (_mainCamera == null)
                _mainCamera = Camera.main;

            if (_playerInventory == null)
                _playerInventory = FindFirstObjectByType<PlayerInventoryController>();

            if (_playerTransform == null && _playerInventory != null)
                _playerTransform = _playerInventory.transform;

            if (_targetSelector == null && _playerTransform != null)
                _targetSelector = _playerTransform.GetComponent<PlayerTargetSelector>();

            SetBuildMode(false);
        }

        private void OnEnable()
        {
            GameEvents.OnHotbarSelectionChanged += HandleHotbarSelectionChanged;
            GameEvents.OnInventoryChanged += HandleInventoryChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnHotbarSelectionChanged -= HandleHotbarSelectionChanged;
            GameEvents.OnInventoryChanged -= HandleInventoryChanged;
        }

        private void Start()
        {
            SyncFromSelectedHotbarSlot();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null) return;

            // Phím B: bật/tắt nhanh chế độ xây dựng cho BuildingKit đang cầm (hoặc SO test)
            if (keyboard.bKey.wasPressedThisFrame)
            {
                if (_isBuildMode)
                {
                    SetBuildMode(false);
                }
                else
                {
                    SyncFromSelectedHotbarSlot();
                    if (!_isBuildMode && _selectedData != null)
                        SetBuildMode(true);
                }
                return;
            }

            if (!_isBuildMode) return;

            // Nhấn ESC hoặc Chuột phải để thoát chế độ xây
            if (keyboard.escapeKey.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)
            {
                SetBuildMode(false);
                return;
            }

            UpdateGhostPreview(mouse);

            // Chặn đặt nhầm khi chuột đang bấm trên nút UI
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            if (mouse.leftButton.wasPressedThisFrame && _canPlaceCurrentCell)
            {
                TryPlaceSelectedBuilding();
            }
        }

        /// <summary>
        /// Cho phép chọn công trình cần xây trực tiếp bằng BuildingDataSO (giữ tương thích cũ).
        /// </summary>
        public void SelectBuildingToPlace(BuildingDataSO data)
        {
            _usingInventoryKit = false;
            _activeKitSlotIndex = -1;
            _activeKitItem = null;
            _selectedData = data;
            SetBuildMode(data != null);
        }

        public void SetBuildMode(bool active)
        {
            bool nextState = active && _selectedData != null;
            if (nextState != _isBuildMode)
            {
                LastBuildModeChangedFrame = UnityEngine.Time.frameCount;
            }

            _isBuildMode = nextState;

            if (_ghostRenderer != null)
            {
                if (_isBuildMode && _selectedData != null && _selectedData.icon != null)
                    _ghostRenderer.sprite = _selectedData.icon;

                _ghostRenderer.gameObject.SetActive(_isBuildMode);
            }

            if (_targetSelector != null)
            {
                _targetSelector.SetSelectionEnabled(!_isBuildMode);
            }
        }

        private void HandleHotbarSelectionChanged(int _)
        {
            SyncFromSelectedHotbarSlot();
        }

        private void HandleInventoryChanged()
        {
            if (_usingInventoryKit || _isBuildMode)
            {
                SyncFromSelectedHotbarSlot();
            }
        }

        private void SyncFromSelectedHotbarSlot()
        {
            if (_playerInventory == null || _playerInventory.Model == null) return;

            InventoryModel inv = _playerInventory.Model;
            InventorySlot slot = inv.SelectedSlot;

            if (slot != null && !slot.IsEmpty &&
                slot.item.category == ItemCategory.BuildingKit &&
                slot.item.buildingToPlace != null)
            {
                _usingInventoryKit = true;
                _activeKitSlotIndex = inv.SelectedHotbarIndex;
                _activeKitItem = slot.item;
                _selectedData = slot.item.buildingToPlace;
                SetBuildMode(true);
            }
            else if (_usingInventoryKit)
            {
                _usingInventoryKit = false;
                _activeKitSlotIndex = -1;
                _activeKitItem = null;
                _selectedData = null;
                SetBuildMode(false);
            }
        }

        private void UpdateGhostPreview(Mouse mouse)
        {
            if (_mainCamera == null || _gridSystem == null || _ghostRenderer == null || _selectedData == null) return;

            Vector2 mouseScreenPos = mouse.position.ReadValue();
            Vector3 mouseWorldPos = _mainCamera.ScreenToWorldPoint(new Vector3(mouseScreenPos.x, mouseScreenPos.y, -_mainCamera.transform.position.z));
            mouseWorldPos.z = 0f;

            _currentCell = _gridSystem.WorldToCell(mouseWorldPos);
            Vector3 snappedCenter = _gridSystem.CellToWorldCenter(_currentCell);
            _ghostRenderer.transform.position = snappedCenter;

            // 1. Kiểm tra tầm tay xây dựng từ WorldConfigSO
            float maxRange = _worldConfig != null ? _worldConfig.maxBuildRange : 1f;
            bool inRange = _playerTransform == null ||
                           Vector2.Distance(_playerTransform.position, snappedCenter) <= maxRange + 0.55f;

            // 2. Kiểm tra đủ điểm trần phòng thủ
            bool hasCap = _selectedData.defenseCapCost <= 0 ||
                          DefenseCapManager.Instance == null ||
                          DefenseCapManager.Instance.Model.CanAffordNew(_selectedData.defenseCapCost);

            // 3. Kiểm tra ô trống (bỏ qua bản thân Player để cho phép đặt ngay chỗ đứng)
            bool cellAvailable = _gridSystem.CanPlaceAt(_currentCell, checkPhysicsObstacles: true, ignorePlayer: true);

            // 4. Nếu là công trình CỨNG và Player đang đứng trùng ô -> xác nhận có ô an toàn để đẩy Player ra
            bool pushSafe = true;
            bool playerCanPassThrough = _selectedData.zombiePassThrough || _selectedData.autoOpenForPlayer;
            if (cellAvailable && !playerCanPassThrough && _playerTransform != null)
            {
                float clearance = _worldConfig != null ? _worldConfig.playerPushClearanceRadius : 0.35f;
                if (_gridSystem.IsPlayerOverlappingCell(_currentCell, _playerTransform, clearance))
                {
                    pushSafe = _gridSystem.TryFindSafePushPosition(_currentCell, _playerTransform, _worldConfig, out _);
                }
            }

            _canPlaceCurrentCell = inRange && hasCap && cellAvailable && pushSafe;
            _ghostRenderer.color = _canPlaceCurrentCell ? _validColor : _invalidColor;
        }


        private void TryPlaceSelectedBuilding()
        {
            if (_buildingFactory == null || _selectedData == null) return;

            // Nếu đang xây bằng BuildingKit trong túi thì xác nhận còn hàng trước khi đặt
            if (_usingInventoryKit && _playerInventory != null && _playerInventory.Model != null)
            {
                InventorySlot slot = _playerInventory.Model.GetSlot(_activeKitSlotIndex);
                if (slot == null || slot.IsEmpty || slot.item != _activeKitItem)
                {
                    SyncFromSelectedHotbarSlot();
                    return;
                }
            }

            BaseBuilding placed = _buildingFactory.CreateBuilding(_selectedData, _currentCell, hpRatio: 1f);
            if (placed != null)
            {
                AudioEvents.RaiseSfx(SfxType.BuildPlace);

                if (_usingInventoryKit && _playerInventory != null && _playerInventory.Model != null)
                {
                    _playerInventory.Model.ConsumeFromSlot(_activeKitSlotIndex, 1);
                }

                Debug.Log($"[Placement] Đã xây {_selectedData.displayName} ({_selectedData.buildingId}) tại ô {_currentCell}");
            }
        }
    }
}