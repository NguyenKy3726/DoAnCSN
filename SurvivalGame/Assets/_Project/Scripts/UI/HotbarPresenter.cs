using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng Presenter kết nối PlayerInventoryController (InventoryModel) với HotbarView.
    /// </summary>
    public class HotbarPresenter : MonoBehaviour
    {
        [Header("Tham chiếu MVP")]
        [SerializeField] private HotbarView _view;
        [SerializeField] private PlayerInventoryController _playerInventory;

        private void OnEnable()
        {
            GameEvents.OnInventoryChanged += RefreshAllSlots;
            GameEvents.OnHotbarSelectionChanged += HandleSelectionChanged;

            if (_view != null)
                _view.OnSlotClicked += HandleViewSlotClicked;
        }

        private void OnDisable()
        {
            GameEvents.OnInventoryChanged -= RefreshAllSlots;
            GameEvents.OnHotbarSelectionChanged -= HandleSelectionChanged;

            if (_view != null)
                _view.OnSlotClicked -= HandleViewSlotClicked;
        }

        private void Start()
        {
            if (_playerInventory == null)
                _playerInventory = FindFirstObjectByType<PlayerInventoryController>();

            RefreshAllSlots();
        }

        private void RefreshAllSlots()
        {
            if (_view == null || _playerInventory == null || _playerInventory.Model == null)
                return;

            InventoryModel model = _playerInventory.Model;
            int count = Mathf.Min(InventoryModel.HotbarSize, _view.SlotCount);

            for (int i = 0; i < count; i++)
            {
                InventorySlot slot = model.GetSlot(i);
                if (slot == null || slot.IsEmpty)
                {
                    _view.UpdateSlotEmpty(i);
                }
                else
                {
                    string label = FormatSlotBadge(slot);
                    _view.UpdateSlotItem(i, slot.item.icon, slot.item.displayName, label);
                }
            }

            UpdateSelectionVisual(model.SelectedHotbarIndex);
        }

        private void HandleSelectionChanged(int selectedIndex)
        {
            UpdateSelectionVisual(selectedIndex);
        }

        private void UpdateSelectionVisual(int selectedIndex)
        {
            if (_view == null || _playerInventory == null || _playerInventory.Model == null)
                return;

            InventorySlot selectedSlot = _playerInventory.Model.GetSlot(selectedIndex);
            string label = (selectedSlot != null && !selectedSlot.IsEmpty)
                ? $"Đang cầm: {selectedSlot.item.displayName}"
                : "Tay không";

            _view.SetSelectedSlot(selectedIndex, label);
        }

        private void HandleViewSlotClicked(int index)
        {
            if (_playerInventory == null || _playerInventory.Model == null) return;
            _playerInventory.Model.SelectHotbarSlot(index);
        }

        private static string FormatSlotBadge(InventorySlot slot)
        {
            if (slot.item is EquipmentDataSO eq && eq.maxDurability > 0)
                return $"{slot.currentDurability}/{eq.maxDurability}";

            return slot.quantity > 1 ? $"x{slot.quantity}" : string.Empty;
        }
    }
}