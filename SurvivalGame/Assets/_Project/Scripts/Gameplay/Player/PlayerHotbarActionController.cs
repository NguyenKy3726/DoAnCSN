using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Survival;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Gameplay.Player
{
    /// <summary>
    /// Điều phối thao tác Hotbar & Chuột phải trên thế giới (Strict MVP — không tham chiếu UI):
    /// - Nhấn hoặc GIỮ phím F: ăn/uống/băng gạc liên tục theo nhịp WorldConfigSO.consumeRepeatInterval.
    /// - Nhấn hoặc GIỮ Chuột phải:
    ///   1) Cầm Chai/Xô rỗng ở mép Hồ nước ngọt -> múc nước liên tục theo nhịp WorldConfigSO.waterScoopCooldown.
    ///   2) Cầm Consumable (đồ ăn/nước uống/băng gạc) -> ăn/uống liên tục theo nhịp WorldConfigSO.consumeRepeatInterval.
    ///   3) Nhấn (1 lần) vào khoảng trống -> mở Ba lô qua Event Bus.
    /// </summary>
    public class PlayerHotbarActionController : MonoBehaviour
    {
        public const string BackpackStationKey = "Backpack";

        private enum RightHoldAction
        {
            None,
            ScoopWater,
            ConsumeItem,
            BlockedUntilRelease
        }

        [Header("Dữ liệu & Tham chiếu Gameplay")]
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private PlayerController _playerController;
        [SerializeField] private PlayerInventoryController _playerInventory;
        [SerializeField] private PlayerSurvivalController _playerSurvival;
        [SerializeField] private PlayerTargetSelector _targetSelector;
        [SerializeField] private GridSystem _gridSystem;
        [SerializeField] private LakeWaterManager _lakeWaterManager;
        [SerializeField] private BuildingPlacementController _placementController;
        [SerializeField] private Camera _mainCamera;

        private float _nextScoopTime;
        private float _nextConsumeTime;

        private RightHoldAction _activeRightHold = RightHoldAction.None;
        private ItemDataSO _heldActionItem;
        private bool _isHoldingFKey;
        private bool _rightPressStartedOnUI;

        private void Awake()
        {
            if (_playerController == null) _playerController = GetComponent<PlayerController>();
            if (_playerInventory == null) _playerInventory = GetComponent<PlayerInventoryController>();
            if (_playerSurvival == null) _playerSurvival = GetComponent<PlayerSurvivalController>();
            if (_targetSelector == null) _targetSelector = GetComponent<PlayerTargetSelector>();
            if (_gridSystem == null) _gridSystem = FindFirstObjectByType<GridSystem>();
            if (_lakeWaterManager == null) _lakeWaterManager = FindFirstObjectByType<LakeWaterManager>();
            if (_placementController == null) _placementController = FindFirstObjectByType<BuildingPlacementController>();
            if (_mainCamera == null) _mainCamera = Camera.main;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (mouse != null && !mouse.rightButton.isPressed)
            {
                _activeRightHold = RightHoldAction.None;
                _heldActionItem = null;
                _rightPressStartedOnUI = false;
            }

            if (kb != null && !kb.fKey.isPressed)
            {
                _isHoldingFKey = false;
            }

            if (Time.timeScale <= 0f) return;

            if (_playerController != null && (_playerController.IsStunned || _playerController.IsMovementLocked))
            {
                _activeRightHold = RightHoldAction.BlockedUntilRelease;
                _isHoldingFKey = false;
                return;
            }

            // 1. Nhấn hoặc GIỮ phím F để ăn/uống/dùng vật phẩm tiêu hao liên tục
            if (kb != null)
            {
                if (kb.fKey.wasPressedThisFrame)
                {
                    if (TryConsumeSelectedHotbarItem())
                        _isHoldingFKey = true;
                    return;
                }

                if (kb.fKey.isPressed && _isHoldingFKey)
                {
                    if (Time.time >= _nextConsumeTime && !TryConsumeSelectedHotbarItem())
                        _isHoldingFKey = false;
                    return;
                }
            }

            if (mouse == null) return;

            // Ghi nhận nếu cú nhấn chuột phải bắt đầu từ UI để không kích hoạt hành động thế giới khi kéo ra ngoài
            if (mouse.rightButton.wasPressedThisFrame)
                _rightPressStartedOnUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (_rightPressStartedOnUI)
                return;

            // Bỏ qua nếu có bảng phụ đang mở hoặc vừa đóng ở chính frame này
            if (InteractionUIEvents.IsAnyModalOpen || InteractionUIEvents.LastModalClosedFrame == Time.frameCount)
            {
                _activeRightHold = RightHoldAction.BlockedUntilRelease;
                return;
            }

            // Bỏ qua nếu Build Mode đang bật hoặc vừa hủy ở chính frame này
            if (_placementController != null &&
                (_placementController.IsBuildModeActive || _placementController.LastBuildModeChangedFrame == Time.frameCount))
            {
                _activeRightHold = RightHoldAction.BlockedUntilRelease;
                return;
            }

            // Bỏ qua nếu đang khóa 1 công trình có IInteractable (nhường cho PlayerTargetSelector)
            if (_targetSelector != null && _targetSelector.CurrentInteractable != null)
                return;

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            // 2. Xử lý cú nhấn chuột phải đầu tiên
            if (mouse.rightButton.wasPressedThisFrame)
            {
                HandleWorldRightClickPressed(mouse);
                return;
            }

            // 3. Xử lý GIỮ chuột phải để lặp thao tác liên tục (múc nước hoặc ăn/uống)
            if (mouse.rightButton.isPressed)
            {
                HandleWorldRightClickHeld(mouse);
            }
        }

        private void HandleWorldRightClickPressed(Mouse mouse)
        {
            InventorySlot selectedSlot = GetSelectedSlot();
            ItemDataSO selectedItem = (selectedSlot != null && !selectedSlot.IsEmpty) ? selectedSlot.item : null;

            bool holdingEmptyContainer = selectedItem != null && selectedItem.filledWaterItem != null;
            bool holdingConsumable = selectedItem != null && selectedItem.category == ItemCategory.Consumable;

            // A. Đang cầm Chai/Xô rỗng ở mép Hồ nước ngọt -> múc nước & bật chế độ giữ liên tục
            if (holdingEmptyContainer && TryFindReachableWaterPos(mouse, out Vector3 waterWorldPos))
            {
                if (TryScoopWithHeldContainer(waterWorldPos))
                {
                    _activeRightHold = RightHoldAction.ScoopWater;
                    _heldActionItem = selectedItem;
                }
                else
                {
                    _activeRightHold = RightHoldAction.BlockedUntilRelease;
                }
                return;
            }

            // B. Đang cầm đồ ăn / nước uống / băng gạc -> dùng ngay & bật chế độ giữ liên tục
            if (holdingConsumable)
            {
                if (TryConsumeSelectedHotbarItem())
                {
                    _activeRightHold = RightHoldAction.ConsumeItem;
                    _heldActionItem = selectedItem;
                }
                else
                {
                    _activeRightHold = RightHoldAction.BlockedUntilRelease;
                }
                return;
            }

            // C. Click thẳng vào mặt Hồ mà không cầm Chai/Xô rỗng -> nhắc người chơi, không mở Ba lô
            if (TryGetPointedWaterPos(mouse, out _))
            {
                Debug.Log("[HotbarAction] Hãy cầm Chai rỗng hoặc Xô rỗng trên Hotbar để múc nước từ hồ!");
                _activeRightHold = RightHoldAction.BlockedUntilRelease;
                return;
            }

            // D. Chuột phải khoảng trống -> Mở Ba lô 1 lần (không lặp khi giữ)
            InteractionUIEvents.RaiseStationPanelRequested(BackpackStationKey, null, gameObject);
            _activeRightHold = RightHoldAction.BlockedUntilRelease;
        }

        private void HandleWorldRightClickHeld(Mouse mouse)
        {
            if (_activeRightHold == RightHoldAction.None || _activeRightHold == RightHoldAction.BlockedUntilRelease)
                return;

            InventorySlot selectedSlot = GetSelectedSlot();
            ItemDataSO currentItem = (selectedSlot != null && !selectedSlot.IsEmpty) ? selectedSlot.item : null;

            // Nếu đã hết vật phẩm hoặc người chơi chuyển sang ô/món khác -> dừng giữ gọn gàng
            if (currentItem == null || currentItem != _heldActionItem)
            {
                _activeRightHold = RightHoldAction.BlockedUntilRelease;
                return;
            }

            if (_activeRightHold == RightHoldAction.ScoopWater)
            {
                if (Time.time < _nextScoopTime) return;

                if (!TryFindReachableWaterPos(mouse, out Vector3 waterWorldPos) ||
                    !TryScoopWithHeldContainer(waterWorldPos))
                {
                    _activeRightHold = RightHoldAction.BlockedUntilRelease;
                }
            }
            else if (_activeRightHold == RightHoldAction.ConsumeItem)
            {
                if (Time.time < _nextConsumeTime) return;

                if (!TryConsumeSelectedHotbarItem())
                {
                    _activeRightHold = RightHoldAction.BlockedUntilRelease;
                }
            }
        }

        public bool TryConsumeSelectedHotbarItem()
        {
            if (Time.time < _nextConsumeTime) return false;
            if (_playerInventory == null || _playerInventory.Model == null || _playerSurvival == null)
                return false;

            InventoryModel inv = _playerInventory.Model;
            int slotIndex = inv.SelectedHotbarIndex;
            InventorySlot slot = inv.SelectedSlot;

            if (slot == null || slot.IsEmpty || slot.item.category != ItemCategory.Consumable)
                return false;

            ItemDataSO itemToConsume = slot.item;
            if (!_playerSurvival.ConsumeItem(itemToConsume, _playerController))
                return false;

            inv.ConsumeFromSlot(slotIndex, 1);

            if (itemToConsume.returnContainerOnConsume != null)
            {
                inv.AddItem(itemToConsume.returnContainerOnConsume, 1);
            }

            float repeatInterval = _worldConfig != null ? _worldConfig.consumeRepeatInterval : 0.35f;
            _nextConsumeTime = Time.time + repeatInterval;
            return true;
        }

        public bool TryScoopWithHeldContainer(Vector3 waterWorldPos)
        {
            if (Time.time < _nextScoopTime) return false;
            if (_playerInventory == null || _playerInventory.Model == null) return false;

            InventoryModel inv = _playerInventory.Model;
            int slotIndex = inv.SelectedHotbarIndex;
            InventorySlot slot = inv.SelectedSlot;

            if (slot == null || slot.IsEmpty || slot.item.filledWaterItem == null)
                return false;

            LakeWaterManager lakeMgr = _lakeWaterManager != null ? _lakeWaterManager : LakeWaterManager.Instance;
            if (lakeMgr != null && !lakeMgr.HasWaterAvailableAtWorldPos(waterWorldPos))
            {
                Debug.Log("[HotbarAction] Hồ nước này đã cạn sạch! Hãy tìm hồ khác hoặc chờ cơn mưa để hồ đầy lại.");
                return false;
            }

            ItemDataSO emptyContainer = slot.item;
            ItemDataSO filledDirtyWater = emptyContainer.filledWaterItem;
            int unitsNeeded = Mathf.Max(1, emptyContainer.waterUnits > 0 ? emptyContainer.waterUnits : filledDirtyWater.waterUnits);

            if (!inv.ConsumeFromSlot(slotIndex, 1))
                return false;

            int leftover = inv.AddItem(filledDirtyWater, 1);
            if (leftover > 0)
            {
                inv.AddItem(emptyContainer, 1);
                Debug.LogWarning("[HotbarAction] Túi đồ đã đầy, không thể múc thêm nước!");
                return false;
            }

            string lakeStatus = string.Empty;
            if (lakeMgr != null && lakeMgr.TryScoopAtWorldPos(
                    waterWorldPos,
                    unitsNeeded,
                    out int remain,
                    out int max,
                    out int driedNow,
                    out int leftInRing))
            {
                if (remain <= 0)
                    lakeStatus = $" (Hồ đã cạn sạch 0/{max} đv — vừa cạn {driedNow} ô cuối!)";
                else if (driedNow > 0)
                    lakeStatus = $" (Hồ còn: {remain}/{max} đv — vừa cạn đồng loạt {driedNow} ô viền ngoài!)";
                else
                    lakeStatus = $" (Hồ còn: {remain}/{max} đv — còn {leftInRing} đv nữa cạn cả viền ngoài)";
            }

            _nextScoopTime = Time.time + (_worldConfig != null ? _worldConfig.waterScoopCooldown : 0.35f);
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.85f);
            Debug.Log($"[HotbarAction] Đã múc đầy 1 {filledDirtyWater.displayName} (-{unitsNeeded} đv){lakeStatus}");
            return true;
        }

        private InventorySlot GetSelectedSlot()
        {
            return _playerInventory != null && _playerInventory.Model != null
                ? _playerInventory.Model.SelectedSlot
                : null;
        }

        private bool TryFindReachableWaterPos(Mouse mouse, out Vector3 waterWorldPos)
        {
            if (TryGetPointedWaterPos(mouse, out waterWorldPos))
                return true;

            return TryGetFacingWaterPos(out waterWorldPos);
        }

        private bool TryGetPointedWaterPos(Mouse mouse, out Vector3 worldPos)
        {
            worldPos = Vector3.zero;
            if (_gridSystem == null || !_gridSystem.HasWaterTilemap || _mainCamera == null) return false;

            float range = _worldConfig != null ? _worldConfig.waterScoopRange : 1.6f;
            Vector2 screenPos = mouse.position.ReadValue();
            worldPos = _mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -_mainCamera.transform.position.z));
            worldPos.z = 0f;

            if (Vector2.Distance(transform.position, worldPos) > range)
                return false;

            return _gridSystem.IsWaterAtWorldPos(worldPos);
        }

        private bool TryGetFacingWaterPos(out Vector3 samplePos)
        {
            samplePos = Vector3.zero;
            if (_gridSystem == null || !_gridSystem.HasWaterTilemap) return false;

            float range = _worldConfig != null ? _worldConfig.waterScoopRange : 1.6f;
            Vector2 facing = _playerController != null ? _playerController.FacingDirection : Vector2.up;

            float[] steps = { range * 0.45f, range * 0.75f, range };
            for (int i = 0; i < steps.Length; i++)
            {
                samplePos = transform.position + (Vector3)(facing * steps[i]);
                samplePos.z = 0f;
                if (_gridSystem.IsWaterAtWorldPos(samplePos))
                    return true;
            }

            return false;
        }
    }
}