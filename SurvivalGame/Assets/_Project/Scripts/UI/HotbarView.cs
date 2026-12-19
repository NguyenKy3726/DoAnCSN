using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    public class HotbarView : MonoBehaviour
    {
        [Header("Danh sách đúng 8 ô Hotbar (theo thứ tự 1 -> 8)")]
        [SerializeField] private HotbarSlotView[] _slots;

        [Header("Nút Ba lô mở Túi đồ & Chế tạo tay không (Ảnh 2 & 4)")]
        [SerializeField] private Button _backpackButton;

        [Header("Nhãn tên vật phẩm đang chọn")]
        [SerializeField] private TMP_Text _selectedItemNameText;

        public int SlotCount => _slots != null ? _slots.Length : 0;

        public event Action<int> OnSlotClicked;
        public event Action<int, int> OnSlotDragDropped; // (fromGlobalIndex, toGlobalIndex)
        public event Action OnBackpackClicked;

        private void Awake()
        {
            if (_backpackButton != null)
                _backpackButton.onClick.AddListener(() => OnBackpackClicked?.Invoke());

            if (_slots == null) return;

            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] == null) continue;
                _slots[i].SetupInventorySlot(localIndex: i, globalSlotIndex: i, allowDrag: true);
                _slots[i].OnClicked += HandleSlotClicked;
                _slots[i].OnDroppedFromSlot += HandleSlotDropped;
            }
        }

        private void OnDestroy()
        {
            if (_slots == null) return;

            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] != null)
                {
                    _slots[i].OnClicked -= HandleSlotClicked;
                    _slots[i].OnDroppedFromSlot -= HandleSlotDropped;
                }
            }
        }

        public void UpdateSlotEmpty(int index)
        {
            if (IsValidIndex(index)) _slots[index].RenderEmpty();
        }

        public void UpdateSlotItem(int index, Sprite icon, string displayName, string countOrDurabilityLabel)
        {
            if (IsValidIndex(index)) _slots[index].RenderItem(icon, displayName, countOrDurabilityLabel);
        }

        public void SetSelectedSlot(int selectedIndex, string selectedItemLabel)
        {
            if (_slots != null)
            {
                for (int i = 0; i < _slots.Length; i++)
                {
                    if (_slots[i] != null)
                        _slots[i].SetSelected(i == selectedIndex);
                }
            }

            if (_selectedItemNameText != null)
                _selectedItemNameText.text = selectedItemLabel;
        }

        private void HandleSlotClicked(int index) => OnSlotClicked?.Invoke(index);
        private void HandleSlotDropped(int fromGlobal, int toGlobal) => OnSlotDragDropped?.Invoke(fromGlobal, toGlobal);

        private bool IsValidIndex(int index) => _slots != null && index >= 0 && index < _slots.Length && _slots[index] != null;
    }
}