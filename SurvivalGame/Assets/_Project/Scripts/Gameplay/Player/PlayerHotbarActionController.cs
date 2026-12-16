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
    /// Điều phối thao tác dùng vật phẩm trực tiếp từ Hotbar (ăn/uống Consumable kèm RawFoodPenalty)
    /// và múc Nước bẩn trực tiếp từ WaterTilemap khi đứng sát mép hồ.
    /// Hoàn toàn tách biệt khỏi UI (Zero-Hardcode từ WorldConfigSO).
    /// </summary>
    public class PlayerHotbarActionController : MonoBehaviour
    {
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
            if (_playerController != null && (_playerController.IsStunned || _playerController.IsMovementLocked)) return;

            var kb = Keyboard.current;
            var mouse = Mouse.current;

            // Phím F: ăn/uống nhanh vật phẩm Consumable đang cầm trên Hotbar mọi lúc
            if (kb != null && kb.fKey.wasPressedThisFrame)
            {
                TryConsumeSelectedHotbarItem();
                return;
            }

            if (mouse == null || !mouse.rightButton.wasPressedThisFrame) return;

            // Bỏ qua nếu đang click lên UI
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            // Bỏ qua nếu Build Mode đang bật hoặc vừa bị hủy ở chính frame này
            if (_placementController != null &&
                (_placementController.IsBuildModeActive || _placementController.LastBuildModeChangedFrame == Time.frameCount))
                return;

            // Bỏ qua nếu PlayerTargetSelector đang khóa một công trình có IInteractable
            if (_targetSelector != null && _targetSelector.CurrentInteractable != null)
                return;

            HandleWorldRightClick(mouse);
        }

        private void HandleWorldRightClick(Mouse mouse)
        {
            InventorySlot selectedSlot = _playerInventory != null && _playerInventory.Model != null
                ? _playerInventory.Model.SelectedSlot
                : null;

            ItemDataSO dirtyWater = _worldConfig != null ? _worldConfig.dirtyWaterItem : null;
            bool holdingConsumable = selectedSlot != null && !selectedSlot.IsEmpty && selectedSlot.item.category == ItemCategory.Consumable;
            bool holdingDirtyWater = holdingConsumable && dirtyWater != null && selectedSlot.item == dirtyWater;

            // 1. Nếu trỏ thẳng chuột vào mặt hồ trong tầm múc (và không cầm đồ ăn/nước sạch khác) -> ưu tiên múc nước bẩn
            if ((!holdingConsumable || holdingDirtyWater) && IsPointingAtReachableWater(mouse))
            {
                TryScoopDirtyWater();
                return;
            }

            // 2. Nếu đang cầm đồ ăn/uống (Consumable) -> tiêu thụ trực tiếp 1 cái
            if (holdingConsumable)
            {
                TryConsumeSelectedHotbarItem();
                return;
            }

            // 3. Nếu đang đứng sát mép hồ và quay mặt về phía nước -> múc nước bẩn
            if (IsFacingReachableWater())
            {
                TryScoopDirtyWater();
            }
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
            return true;
        }

        public bool TryScoopDirtyWater()
        {
            if (Time.time < _nextScoopTime) return false;
            if (_worldConfig == null || _worldConfig.dirtyWaterItem == null)
            {
                Debug.LogWarning("[HotbarAction] WorldConfigSO chưa gán dirtyWaterItem!");
                return false;
            }

            if (_playerInventory == null || _playerInventory.Model == null) return false;

            int leftover = _playerInventory.Model.AddItem(_worldConfig.dirtyWaterItem, 1);
            if (leftover > 0)
            {
                Debug.LogWarning("[HotbarAction] Túi đồ đã đầy, không thể múc thêm Nước bẩn!");
                return false;
            }

            _nextScoopTime = Time.time + _worldConfig.waterScoopCooldown;
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.85f);
            Debug.Log($"[HotbarAction] Đã múc +1 {_worldConfig.dirtyWaterItem.displayName} từ mặt hồ!");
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

            // Quét 3 mốc ngắn phía trước mặt nhân vật để bắt trúng mép hồ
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