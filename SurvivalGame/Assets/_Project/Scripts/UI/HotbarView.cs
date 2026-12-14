using System;
using TMPro;
using UnityEngine;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng View quản lý cụm 8 ô Hotbar và nhãn tên vật phẩm đang cầm.
    /// </summary>
    public class HotbarView : MonoBehaviour
    {
        [Header("Danh sách đúng 8 ô Hotbar (theo thứ tự 1 -> 8)")]
        [SerializeField] private HotbarSlotView[] _slots;

        [Header("Nhãn tên vật phẩm đang chọn (Tùy chọn)")]
        [SerializeField] private TMP_Text _selectedItemNameText;

        public int SlotCount => _slots != null ? _slots.Length : 0;

        public event Action<int> OnSlotClicked;

        private void Awake()
        {
            if (_slots == null) return;

            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] == null) continue;
                _slots[i].SetupIndex(i);
                _slots[i].OnClicked += HandleSlotClicked;
            }
        }

        private void OnDestroy()
        {
            if (_slots == null) return;

            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] != null)
                    _slots[i].OnClicked -= HandleSlotClicked;
            }
        }

        public void UpdateSlotEmpty(int index)
        {
            if (!IsValidIndex(index)) return;
            _slots[index].RenderEmpty();
        }

        public void UpdateSlotItem(int index, Sprite icon, string displayName, string countOrDurabilityLabel)
        {
            if (!IsValidIndex(index)) return;
            _slots[index].RenderItem(icon, displayName, countOrDurabilityLabel);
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

        private bool IsValidIndex(int index) => _slots != null && index >= 0 && index < _slots.Length && _slots[index] != null;
    }
}