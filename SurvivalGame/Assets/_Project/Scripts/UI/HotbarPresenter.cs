using System;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;

namespace SurvivalGame.UI
{
    public class HotbarPresenter : MonoBehaviour
    {
        [Header("Tham chiếu MVP")]
        [SerializeField] private HotbarView _view;
        [SerializeField] private PlayerInventoryController _playerInventory;
        [SerializeField] private BackpackPresenter _backpackPresenter;

        private Func<int, int, bool> _externalDropHandler;

        public void SetExternalDropHandler(Func<int, int, bool> handler) => _externalDropHandler = handler;
        public void ClearExternalDropHandler() => _externalDropHandler = null;

        private void OnEnable()
        {
            GameEvents.OnInventoryChanged += RefreshAllSlots;
            GameEvents.OnHotbarSelectionChanged += HandleSelectionChanged;

            if (_view != null)
            {
                _view.OnSlotClicked += HandleViewSlotClicked;
                _view.OnSlotDragDropped += HandleSlotDragDropped;
                _view.OnBackpackClicked += HandleBackpackClicked;
            }
        }

        private void OnDisable()
        {
            GameEvents.OnInventoryChanged -= RefreshAllSlots;
            GameEvents.OnHotbarSelectionChanged -= HandleSelectionChanged;

            if (_view != null)
            {
                _view.OnSlotClicked -= HandleViewSlotClicked;
                _view.OnSlotDragDropped -= HandleSlotDragDropped;
                _view.OnBackpackClicked -= HandleBackpackClicked;
            }
        }

        private void Start()
        {
            if (_playerInventory == null)
                _playerInventory = FindFirstObjectByType<PlayerInventoryController>();

            if (_backpackPresenter == null)
                _backpackPresenter = GetComponent<BackpackPresenter>();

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

        private void HandleSelectionChanged(int selectedIndex) => UpdateSelectionVisual(selectedIndex);

        private void UpdateSelectionVisual(int selectedIndex)
        {
            if (_view == null || _playerInventory == null || _playerInventory.Model == null)
                return;

            InventorySlot selectedSlot = _playerInventory.Model.GetSlot(selectedIndex);
            string label = "Tay không";

            if (selectedSlot != null && !selectedSlot.IsEmpty)
            {
                label = selectedSlot.item.displayName;
                if (selectedSlot.savedCampfireUnlit)
                    label += " (Tắt lửa)";
                else if (selectedSlot.savedBuildingHpRatio < 0.999f)
                    label += $" ({Mathf.RoundToInt(selectedSlot.savedBuildingHpRatio * 100f)}% HP)";
            }

            _view.SetSelectedSlot(selectedIndex, label);
        }

        private void HandleViewSlotClicked(int index)
        {
            if (_playerInventory == null || _playerInventory.Model == null) return;
            _playerInventory.Model.SelectHotbarSlot(index);
            _backpackPresenter?.SelectSlotForTools(index);
        }

        private void HandleSlotDragDropped(int fromGlobalIndex, int toGlobalIndex)
        {
            if (_externalDropHandler != null && _externalDropHandler.Invoke(fromGlobalIndex, toGlobalIndex))
            {
                _backpackPresenter?.SelectSlotForTools(toGlobalIndex);
                return;
            }

            if (_playerInventory == null || _playerInventory.Model == null) return;

            if (_playerInventory.Model.SwapOrMergeSlots(fromGlobalIndex, toGlobalIndex))
            {
                AudioEvents.RaiseSfx(SfxType.UiClick, 0.7f);
                _backpackPresenter?.SelectSlotForTools(toGlobalIndex);
            }
        }

        private void HandleBackpackClicked()
        {
            _backpackPresenter?.TogglePanel();
        }

        private static string FormatSlotBadge(InventorySlot slot)
        {
            if (slot.savedCampfireUnlit) return "Tắt";
            if (slot.savedBuildingHpRatio < 0.999f) return $"{Mathf.RoundToInt(slot.savedBuildingHpRatio * 100f)}%";
            if (slot.item is EquipmentDataSO eq && eq.maxDurability > 0) return $"{slot.currentDurability}";
            return slot.quantity > 1 ? slot.quantity.ToString() : string.Empty;
        }
    }
}