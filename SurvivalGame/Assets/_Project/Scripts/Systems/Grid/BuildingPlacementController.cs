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
    /// Tự động bật ngay khi ô Hotbar đang chọn nhận được BuildingKit mới (kể cả vừa tháo dỡ hút vào ô trống).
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
        [SerializeField] private Color _validColor = new Color(0.2f, 1f, 0.2f, 0.5f);
        [SerializeField] private Color _invalidColor = new Color(1f, 0.2f, 0.2f, 0.5f);

        [Header("Công trình đang chọn để xây (Tự đồng bộ từ Hotbar hoặc kéo test tay)")]
        [SerializeField] private BuildingDataSO _selectedData;

        private bool _isBuildMode;
        private bool _usingInventoryKit;
        private int _activeKitSlotIndex = -1;
        private ItemDataSO _activeKitItem;
        private ItemDataSO _lastObservedSelectedItem;
        private bool _manuallyCancelledCurrentKit;
        private Vector2Int _currentCell;
        private bool _canPlaceCurrentCell;

        public bool IsBuildModeActive => _isBuildMode;
        public int LastBuildModeChangedFrame { get; private set; } = -1;
        public int LastBuildPlacedFrame { get; private set; } = -1;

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
            if (UnityEngine.Time.timeScale <= 0f) return;

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null) return;

            // Phím B: bật/tắt nhanh chế độ xây dựng cho BuildingKit đang cầm (hoặc SO test)
            if (keyboard.bKey.wasPressedThisFrame)
            {
                if (_isBuildMode)
                {
                    _manuallyCancelledCurrentKit = true;
                    SetBuildMode(false);
                }
                else
                {
                    _manuallyCancelledCurrentKit = false;
                    SyncFromSelectedHotbarSlot();
                    if (!_isBuildMode && _selectedData != null)
                        SetBuildMode(true);
                }
                return;
            }

            if (!_isBuildMode) return;

            // Nhấn ESC hoặc Chuột phải để tạm ẩn chế độ xây
            if (keyboard.escapeKey.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)
            {
                _manuallyCancelledCurrentKit = true;
                SetBuildMode(false);
                return;
            }

            UpdateGhostPreview(mouse);

            // Chặn đặt nhầm khi chuột đang thao tác trên UI (Hotbar, Ba lô...)
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            if (mouse.leftButton.wasPressedThisFrame && _canPlaceCurrentCell)
            {
                TryPlaceSelectedBuilding();
            }
        }

        public void SelectBuildingToPlace(BuildingDataSO data)
        {
            _usingInventoryKit = false;
            _activeKitSlotIndex = -1;
            _activeKitItem = null;
            _manuallyCancelledCurrentKit = false;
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
            _manuallyCancelledCurrentKit = false;
            SyncFromSelectedHotbarSlot();
        }

        private void HandleInventoryChanged()
        {
            if (_playerInventory == null || _playerInventory.Model == null) return;

            InventorySlot slot = _playerInventory.Model.SelectedSlot;
            ItemDataSO currentItem = (slot != null && !slot.IsEmpty) ? slot.item : null;

            // Nếu vật phẩm trong ô đang chọn vừa đổi (VD: từ Trống -> Campfire vừa thu hồi, hoặc kéo thả sang ô khác)
            if (currentItem != _lastObservedSelectedItem)
            {
                _manuallyCancelledCurrentKit = false;
                SyncFromSelectedHotbarSlot();
                return;
            }

            // Nếu vẫn là cùng BuildingKit và người chơi chưa chủ động hủy -> giữ đồng bộ
            if (!_manuallyCancelledCurrentKit && (_usingInventoryKit || _isBuildMode))
            {
                SyncFromSelectedHotbarSlot();
            }
        }

        private void SyncFromSelectedHotbarSlot()
        {
            if (_playerInventory == null || _playerInventory.Model == null) return;

            InventoryModel inv = _playerInventory.Model;
            InventorySlot slot = inv.SelectedSlot;
            ItemDataSO currentItem = (slot != null && !slot.IsEmpty) ? slot.item : null;
            _lastObservedSelectedItem = currentItem;

            if (currentItem != null &&
                currentItem.category == ItemCategory.BuildingKit &&
                currentItem.buildingToPlace != null)
            {
                _usingInventoryKit = true;
                _activeKitSlotIndex = inv.SelectedHotbarIndex;
                _activeKitItem = currentItem;
                _selectedData = currentItem.buildingToPlace;

                if (!_manuallyCancelledCurrentKit)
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

            float maxRange = _worldConfig != null ? _worldConfig.maxBuildRange : 1f;
            bool inRange = _playerTransform == null ||
                           Vector2.Distance(_playerTransform.position, snappedCenter) <= maxRange + 0.55f;

            bool hasCap = _selectedData.defenseCapCost <= 0 ||
                          DefenseCapManager.Instance == null ||
                          DefenseCapManager.Instance.Model.CanAffordNew(_selectedData.defenseCapCost);

            bool cellAvailable = _gridSystem.CanPlaceAt(_currentCell, checkPhysicsObstacles: true, ignorePlayer: true);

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

            if (_usingInventoryKit && _playerInventory != null && _playerInventory.Model != null)
            {
                InventorySlot slot = _playerInventory.Model.GetSlot(_activeKitSlotIndex);
                if (slot == null || slot.IsEmpty || slot.item != _activeKitItem)
                {
                    SyncFromSelectedHotbarSlot();
                    return;
                }
            }

            // Lưu tạm thông tin trước khi ConsumeFromSlot kích hoạt OnInventoryChanged làm _selectedData = null
            BuildingDataSO placedData = _selectedData;
            Vector2Int placedCell = _currentCell;

            BaseBuilding placed = _buildingFactory.CreateBuilding(placedData, placedCell, hpRatio: 1f);
            if (placed != null)
            {
                // Ghi nhận đúng frame đặt thành công để CombatSwing chờ nhả chuột trái mới cho đánh
                LastBuildPlacedFrame = UnityEngine.Time.frameCount;
                AudioEvents.RaiseSfx(SfxType.BuildPlace);

                if (_usingInventoryKit && _playerInventory != null && _playerInventory.Model != null)
                {
                    _playerInventory.Model.ConsumeFromSlot(_activeKitSlotIndex, 1);
                }

                Debug.Log($"[Placement] Đã xây {placedData.displayName} ({placedData.buildingId}) tại ô {placedCell}");
            }
        }
    }
}