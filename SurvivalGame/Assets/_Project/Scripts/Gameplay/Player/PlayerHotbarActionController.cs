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
    /// - Phím F: ăn/uống nhanh Consumable đang cầm (tự trả vỏ rỗng Chai/Xô).
    /// - Chuột phải khoảng trống:
    ///   1) Đang cầm Chai/Xô rỗng ở mép Hồ nước ngọt -> múc nước bẩn (đổi vỏ rỗng -> đầy nước bẩn).
    ///   2) Đang cầm Consumable (đồ ăn/nước) -> ăn/uống luôn (Cách 1).
    ///   3) Mọi trường hợp còn lại (tay không, công cụ, tài nguyên...) -> phát sự kiện mở Ba lô.
    /// </summary>
    public class PlayerHotbarActionController : MonoBehaviour
    {
        public const string BackpackStationKey = "Backpack";

        [Header("Dữ liệu & Tham chiếu Gameplay")]
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private PlayerController _playerController;
        [SerializeField] private PlayerInventoryController _playerInventory;
        [SerializeField] private PlayerSurvivalController _playerSurvival;
        [SerializeField] private PlayerTargetSelector _targetSelector;
        [SerializeField] private GridSystem _gridSystem;
        [SerializeField] private BuildingPlacementController _placementController;
        [SerializeField] private Camera _mainCamera;

        private float _nextScoopTime;

        private void Awake()
        {
            if (_playerController == null) _playerController = GetComponent<PlayerController>();
            if (_playerInventory == null) _playerInventory = GetComponent<PlayerInventoryController>();
            if (_playerSurvival == null) _playerSurvival = GetComponent<PlayerSurvivalController>();
            if (_targetSelector == null) _targetSelector = GetComponent<PlayerTargetSelector>();
            if (_gridSystem == null) _gridSystem = FindFirstObjectByType<GridSystem>();
            if (_placementController == null) _placementController = FindFirstObjectByType<BuildingPlacementController>();
            if (_mainCamera == null) _mainCamera = Camera.main;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (_playerController != null && (_playerController.IsStunned || _playerController.IsMovementLocked)) return;

            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (kb != null && kb.fKey.wasPressedThisFrame)
            {
                TryConsumeSelectedHotbarItem();
                return;
            }

            if (mouse == null || !mouse.rightButton.wasPressedThisFrame) return;

            // Bỏ qua nếu chuột đang trên UI
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            // Bỏ qua nếu có bảng phụ đang mở hoặc vừa đóng ở chính frame này
            if (InteractionUIEvents.IsAnyModalOpen || InteractionUIEvents.LastModalClosedFrame == Time.frameCount)
                return;

            // Bỏ qua nếu Build Mode đang bật hoặc vừa hủy ở chính frame này
            if (_placementController != null &&
                (_placementController.IsBuildModeActive || _placementController.LastBuildModeChangedFrame == Time.frameCount))
                return;

            // Bỏ qua nếu đang khóa 1 công trình có IInteractable
            if (_targetSelector != null && _targetSelector.CurrentInteractable != null)
                return;

            HandleWorldRightClick(mouse);
        }

        private void HandleWorldRightClick(Mouse mouse)
        {
            InventorySlot selectedSlot = _playerInventory != null && _playerInventory.Model != null
                ? _playerInventory.Model.SelectedSlot
                : null;

            bool holdingEmptyContainer = selectedSlot != null && !selectedSlot.IsEmpty && selectedSlot.item.filledWaterItem != null;
            bool holdingConsumable = selectedSlot != null && !selectedSlot.IsEmpty && selectedSlot.item.category == ItemCategory.Consumable;

            // 1. Đang cầm Chai rỗng hoặc Xô rỗng và trỏ chuột / quay mặt sát Hồ nước ngọt -> múc nước bẩn
            if (holdingEmptyContainer && (IsPointingAtReachableWater(mouse) || IsFacingReachableWater()))
            {
                TryScoopWithHeldContainer();
                return;
            }

            // 2. Cách 1: Đang cầm đồ ăn / nước uống -> ưu tiên ăn/uống luôn
            if (holdingConsumable)
            {
                TryConsumeSelectedHotbarItem();
                return;
            }

            // 3. Nếu click thẳng vào mặt Hồ nước ngọt mà không cầm Chai/Xô rỗng -> nhắc người chơi thay vì bật Ba lô
            if (IsPointingAtReachableWater(mouse))
            {
                Debug.Log("[HotbarAction] Hãy cầm Chai rỗng hoặc Xô rỗng trên Hotbar để múc nước từ hồ!");
                return;
            }

            // 4. Chuột phải vào khoảng trống -> Mở Ba lô qua kênh Event Bus (Strict MVP)
            InteractionUIEvents.RaiseStationPanelRequested(BackpackStationKey, null, gameObject);
        }

        public bool TryConsumeSelectedHotbarItem()
        {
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

            // Trả lại Chai rỗng / Xô rỗng ngay sau khi uống xong (D-19)
            if (itemToConsume.returnContainerOnConsume != null)
            {
                inv.AddItem(itemToConsume.returnContainerOnConsume, 1);
            }

            return true;
        }

        public bool TryScoopWithHeldContainer()
        {
            if (Time.time < _nextScoopTime) return false;
            if (_playerInventory == null || _playerInventory.Model == null) return false;

            InventoryModel inv = _playerInventory.Model;
            int slotIndex = inv.SelectedHotbarIndex;
            InventorySlot slot = inv.SelectedSlot;

            if (slot == null || slot.IsEmpty || slot.item.filledWaterItem == null)
                return false;

            ItemDataSO emptyContainer = slot.item;
            ItemDataSO filledDirtyWater = emptyContainer.filledWaterItem;

            if (!inv.ConsumeFromSlot(slotIndex, 1))
                return false;

            int leftover = inv.AddItem(filledDirtyWater, 1);
            if (leftover > 0)
            {
                // Túi đầy không thể thêm -> hoàn lại vỏ rỗng
                inv.AddItem(emptyContainer, 1);
                Debug.LogWarning("[HotbarAction] Túi đồ đã đầy, không thể múc thêm nước!");
                return false;
            }

            _nextScoopTime = Time.time + (_worldConfig != null ? _worldConfig.waterScoopCooldown : 0.5f);
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.85f);
            Debug.Log($"[HotbarAction] Đã múc đầy 1 {filledDirtyWater.displayName} từ hồ!");
            return true;
        }

        private bool IsPointingAtReachableWater(Mouse mouse)
        {
            if (_gridSystem == null || !_gridSystem.HasWaterTilemap || _mainCamera == null) return false;

            float range = _worldConfig != null ? _worldConfig.waterScoopRange : 1.6f;
            Vector2 screenPos = mouse.position.ReadValue();
            Vector3 worldPos = _mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -_mainCamera.transform.position.z));
            worldPos.z = 0f;

            if (Vector2.Distance(transform.position, worldPos) > range)
                return false;

            return _gridSystem.IsWaterAtWorldPos(worldPos);
        }

        private bool IsFacingReachableWater()
        {
            if (_gridSystem == null || !_gridSystem.HasWaterTilemap) return false;

            float range = _worldConfig != null ? _worldConfig.waterScoopRange : 1.6f;
            Vector2 facing = _playerController != null ? _playerController.FacingDirection : Vector2.up;

            float[] steps = { range * 0.45f, range * 0.75f, range };
            for (int i = 0; i < steps.Length; i++)
            {
                Vector3 samplePos = transform.position + (Vector3)(facing * steps[i]);
                if (_gridSystem.IsWaterAtWorldPos(samplePos))
                    return true;
            }

            return false;
        }
    }
}