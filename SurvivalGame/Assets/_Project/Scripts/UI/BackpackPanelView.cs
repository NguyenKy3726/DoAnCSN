using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    public struct HandcraftIconData
    {
        public Sprite Icon;
        public string ShortLabel;
        public bool CanCraft;
        public bool IsSelected;
    }

    /// <summary>
    /// Tầng View của bảng Ba lô + Chế tạo tay không Tier 0 phong cách Giấy da (Ảnh 2):
    /// - Trên trái: 2 ô Trang bị (Giáp & Giày)
    /// - Trên phải: Danh sách icon công thức Tier 0 + mô tả nguyên liệu + nút OK
    /// - Dưới: Lưới 24 ô Ba lô (3 hàng x 8 cột) + cột nút Thùng rác (Xóa) & 1/2 (Chia đôi).
    /// </summary>
    public class BackpackPanelView : MonoBehaviour
    {
        [Header("Khung tổng")]
        [SerializeField] private GameObject _panelRoot;

        [Header("Khung Chế tạo tay không Tier 0 (Trên phải)")]
        [SerializeField] private HotbarSlotView[] _handcraftSlots;
        [SerializeField] private TMP_Text _selectedRecipeInfoText;
        [SerializeField] private Button _craftOkButton;
        [SerializeField] private Image _craftOkButtonBg;

        [Header("Khung Ba lô 24 ô (Index 8..31) & Công cụ")]
        [SerializeField] private HotbarSlotView[] _bagSlots;
        [SerializeField] private Button _trashButton;
        [SerializeField] private Button _splitHalfButton;

        [Header("Màu nút OK")]
        [SerializeField] private Color _okReadyColor = new Color(0.42f, 0.72f, 0.24f, 1f);
        [SerializeField] private Color _okDisabledColor = new Color(0.48f, 0.48f, 0.50f, 1f);

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

        public event Action<int> OnHandcraftSlotClicked;
        public event Action OnCraftOkClicked;
        public event Action<int> OnBagSlotClicked;
        public event Action OnTrashClicked;
        public event Action OnSplitHalfClicked;

        private void Awake()
        {
            if (_handcraftSlots != null)
            {
                for (int i = 0; i < _handcraftSlots.Length; i++)
                {
                    if (_handcraftSlots[i] == null) continue;
                    _handcraftSlots[i].SetupIndex(i);
                    _handcraftSlots[i].OnClicked += idx => OnHandcraftSlotClicked?.Invoke(idx);
                }
            }

            if (_bagSlots != null)
            {
                for (int i = 0; i < _bagSlots.Length; i++)
                {
                    if (_bagSlots[i] == null) continue;
                    _bagSlots[i].SetupIndex(i);
                    _bagSlots[i].OnClicked += idx => OnBagSlotClicked?.Invoke(idx);
                }
            }

            if (_craftOkButton != null) _craftOkButton.onClick.AddListener(() => OnCraftOkClicked?.Invoke());
            if (_trashButton != null) _trashButton.onClick.AddListener(() => OnTrashClicked?.Invoke());
            if (_splitHalfButton != null) _splitHalfButton.onClick.AddListener(() => OnSplitHalfClicked?.Invoke());

            Hide();
        }

        public void Show()
        {
            if (_panelRoot != null) _panelRoot.SetActive(true);
        }

        public void Hide()
        {
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        public int BagSlotCount => _bagSlots != null ? _bagSlots.Length : 0;
        public int HandcraftSlotCount => _handcraftSlots != null ? _handcraftSlots.Length : 0;

        public void RenderHandcraftGrid(IReadOnlyList<HandcraftIconData> items, string selectedInfo, bool canCraftSelected)
        {
            if (_handcraftSlots != null)
            {
                for (int i = 0; i < _handcraftSlots.Length; i++)
                {
                    if (_handcraftSlots[i] == null) continue;

                    bool hasData = items != null && i < items.Count;
                    _handcraftSlots[i].gameObject.SetActive(hasData);
                    if (hasData)
                    {
                        HandcraftIconData d = items[i];
                        _handcraftSlots[i].RenderItem(d.Icon, d.ShortLabel, string.Empty);
                        _handcraftSlots[i].SetSelected(d.IsSelected);
                    }
                }
            }

            if (_selectedRecipeInfoText != null)
                _selectedRecipeInfoText.text = selectedInfo;

            if (_craftOkButton != null)
                _craftOkButton.interactable = canCraftSelected;

            if (_craftOkButtonBg != null)
                _craftOkButtonBg.color = canCraftSelected ? _okReadyColor : _okDisabledColor;
        }

        public void UpdateBagSlotEmpty(int bagIndex, bool isSelected)
        {
            if (_bagSlots == null || bagIndex < 0 || bagIndex >= _bagSlots.Length || _bagSlots[bagIndex] == null) return;
            _bagSlots[bagIndex].RenderEmpty();
            _bagSlots[bagIndex].SetSelected(isSelected);
        }

        public void UpdateBagSlotItem(int bagIndex, Sprite icon, string displayName, string badge, bool isSelected)
        {
            if (_bagSlots == null || bagIndex < 0 || bagIndex >= _bagSlots.Length || _bagSlots[bagIndex] == null) return;
            _bagSlots[bagIndex].RenderItem(icon, displayName, badge);
            _bagSlots[bagIndex].SetSelected(isSelected);
        }

        public void SetBagActionsInteractable(bool canTrash, bool canSplit)
        {
            if (_trashButton != null) _trashButton.interactable = canTrash;
            if (_splitHalfButton != null) _splitHalfButton.interactable = canSplit;
        }
    }
}
