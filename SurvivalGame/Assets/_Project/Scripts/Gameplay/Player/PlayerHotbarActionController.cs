using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Survival;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Gameplay.Player
{
    /// <summary>
    /// Điều phối thao tác Hotbar & Chuột phải trên thế giới (Strict MVP — không tham chiếu UI):
    /// - Phím F / Chuột phải khi cầm Đá Dịch Chuyển (Item_Hearthstone) -> dịch chuyển tức thì về Lều (TentBuilding).
    /// - Nhấn hoặc GIỮ phím F / Chuột phải khi cầm Consumable -> ăn/uống/băng gạc liên tục.
    /// - Nhấn hoặc GIỮ Chuột phải khi cầm Chai/Xô rỗng ở mép Hồ -> múc nước liên tục.
    /// - Nhấn (1 lần) Chuột phải khoảng trống -> mở Ba lô.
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
                _isHoldingFKey = false;

            if (Time.timeScale <= 0f) return;

            if (_playerController != null && _playerController.IsMovementLocked)
            {
                _activeRightHold = RightHoldAction.BlockedUntilRelease;
                _isHoldingFKey = false;
                return;
            }

            // 1. Phím F: ưu tiên kích hoạt Hearthstone (1 lần) hoặc ăn/uống liên tục khi giữ
            if (kb != null)
            {
                if (kb.fKey.wasPressedThisFrame)
                {
                    InventorySlot slot = GetSelectedSlot();
                    if (slot != null && !slot.IsEmpty && slot.item.teleportsToTent)
                    {
                        TryUseHearthstone();
                        _isHoldingFKey = false;
                        return;
                    }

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

            if (mouse.rightButton.wasPressedThisFrame)
                _rightPressStartedOnUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (_rightPressStartedOnUI)
                return;

            if (InteractionUIEvents.IsAnyModalOpen || InteractionUIEvents.LastModalClosedFrame == Time.frameCount)
            {
                _activeRightHold = RightHoldAction.BlockedUntilRelease;
                return;
            }

            if (_placementController != null &&
                (_placementController.IsBuildModeActive || _placementController.LastBuildModeChangedFrame == Time.frameCount))
            {
                _activeRightHold = RightHoldAction.BlockedUntilRelease;
                return;
            }

            if (_targetSelector != null && _targetSelector.CurrentInteractable != null)
                return;

            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            if (mouse.rightButton.wasPressedThisFrame)
            {
                HandleWorldRightClickPressed(mouse);
                return;
            }

            if (mouse.rightButton.isPressed)
                HandleWorldRightClickHeld(mouse);
        }

        private void HandleWorldRightClickPressed(Mouse mouse)
        {
            InventorySlot selectedSlot = GetSelectedSlot();
            ItemDataSO selectedItem = (selectedSlot != null && !selectedSlot.IsEmpty) ? selectedSlot.item : null;

            // A. Đang cầm Đá Dịch Chuyển (Hearthstone) -> dịch chuyển ngay về Lều (không lặp khi giữ chuột)
            if (selectedItem != null && selectedItem.teleportsToTent)
            {
                TryUseHearthstone();
                _activeRightHold = RightHoldAction.BlockedUntilRelease;
                return;
            }

            bool holdingEmptyContainer = selectedItem != null && selectedItem.filledWaterItem != null;
            bool holdingConsumable = selectedItem != null && selectedItem.category == ItemCategory.Consumable;

            // B. Cầm Chai/Xô rỗng ở mép Hồ -> múc nước & cho giữ liên tục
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

            // C. Cầm Consumable -> ăn/uống/băng gạc & cho giữ liên tục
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

            // D. Click vào Hồ mà không cầm Chai/Xô rỗng -> nhắc người chơi
            if (TryGetPointedWaterPos(mouse, out _))
            {
                GameEvents.RaiseHudToast("Hãy cầm Chai rỗng hoặc Xô rỗng trên Hotbar để múc nước hồ!", isWarning: true);
                Debug.Log("[HotbarAction] Hãy cầm Chai rỗng hoặc Xô rỗng trên Hotbar để múc nước từ hồ!");
                _activeRightHold = RightHoldAction.BlockedUntilRelease;
                return;
            }

            // E. Chuột phải khoảng trống -> Mở Ba lô 1 lần
            InteractionUIEvents.RaiseStationPanelRequested(BackpackStationKey, null, gameObject);
            _activeRightHold = RightHoldAction.BlockedUntilRelease;
        }

        private void HandleWorldRightClickHeld(Mouse mouse)
        {
            if (_activeRightHold == RightHoldAction.None || _activeRightHold == RightHoldAction.BlockedUntilRelease)
                return;

            InventorySlot selectedSlot = GetSelectedSlot();
            ItemDataSO currentItem = (selectedSlot != null && !selectedSlot.IsEmpty) ? selectedSlot.item : null;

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
                    _activeRightHold = RightHoldAction.BlockedUntilRelease;
            }
        }

        public bool TryUseHearthstone()
        {
            if (_playerInventory == null || _playerInventory.Model == null) return false;

            InventoryModel inv = _playerInventory.Model;
            int slotIndex = inv.SelectedHotbarIndex;
            InventorySlot slot = inv.SelectedSlot;

            if (slot == null || slot.IsEmpty || !slot.item.teleportsToTent)
                return false;

            TentBuilding targetTent = TentBuilding.PrimaryTent;
            if (targetTent == null)
            {
                GameEvents.RaiseHudToast("Chưa có Lều (Tent) nào trên đảo để dịch chuyển về!", isWarning: true);
                Debug.LogWarning("[Hearthstone] Chưa có Lều (Tent) nào được đặt trên đảo để dịch chuyển về!");
                return false;
            }

            Vector3 departurePos = transform.position;
            Vector3 arrivalPos = targetTent.GetSafeTeleportPosition(_gridSystem, transform, _worldConfig);

            if (!inv.ConsumeFromSlot(slotIndex, 1))
                return false;

            VfxEvents.Raise(VfxType.ElectricSpark, departurePos, 1.1f);

            transform.position = arrivalPos;
            if (TryGetComponent(out Rigidbody2D rb))
            {
                rb.position = new Vector2(arrivalPos.x, arrivalPos.y);
                rb.linearVelocity = Vector2.zero;
            }
            Physics2D.SyncTransforms();

            VfxEvents.Raise(VfxType.ElectricSpark, arrivalPos, 1.25f);
            AudioEvents.RaiseSfx(SfxType.CraftSuccess, 0.95f);
            GameEvents.RaiseHudToast("Đã dịch chuyển an toàn về Lều!", isWarning: false);
            Debug.Log($"[Hearthstone] Đã dịch chuyển tức thì về Lều tại ô {targetTent.CellPosition}!");
            return true;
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
                inv.AddItem(itemToConsume.returnContainerOnConsume, 1);

            float speedMult = _playerController != null ? Mathf.Max(0.15f, _playerController.ActionSpeedMultiplier) : 1f;
            float repeatInterval = (_worldConfig != null ? _worldConfig.consumeRepeatInterval : 0.35f) / speedMult;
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
                GameEvents.RaiseHudToast("Hồ nước này đã cạn sạch! Hãy chờ cơn mưa hoặc tìm hồ khác.", isWarning: true);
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
                GameEvents.RaiseHudToast("Hòm đồ đã đầy, không thể múc thêm nước!", isWarning: true);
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

            float speedMult = _playerController != null ? Mathf.Max(0.15f, _playerController.ActionSpeedMultiplier) : 1f;
            float scoopCooldown = (_worldConfig != null ? _worldConfig.waterScoopCooldown : 0.35f) / speedMult;
            _nextScoopTime = Time.time + scoopCooldown;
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
            if (TryGetPointedWaterPos(mouse, out waterWorldPos)) return true;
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

            if (Vector2.Distance(transform.position, worldPos) > range) return false;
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