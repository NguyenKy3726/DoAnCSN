using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng View đại diện cho 1 ô trong thanh Hotbar 8 ô.
    /// Chỉ hiển thị dữ liệu do HotbarView đẩy xuống và phát sự kiện khi được bấm.
    /// </summary>
    public class HotbarSlotView : MonoBehaviour
    {
        [Header("Thành phần UI của 1 ô")]
        [SerializeField] private Button _slotButton;
        [SerializeField] private Image _backgroundImage;
        [SerializeField] private Image _selectionBorder;
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _keyNumberText;
        [SerializeField] private TMP_Text _quantityText;
        [SerializeField] private TMP_Text _fallbackNameText; // Hiện tên vật phẩm nếu chưa có Sprite (trước Bước 11)

        [Header("Màu trạng thái ô")]
        [SerializeField] private Color _normalBgColor = new Color(0.12f, 0.14f, 0.18f, 0.85f);
        [SerializeField] private Color _selectedBgColor = new Color(0.25f, 0.35f, 0.48f, 0.95f);

        private int _slotIndex;

        public event Action<int> OnClicked;

        public void SetupIndex(int index)
        {
            _slotIndex = index;

            if (_keyNumberText != null)
                _keyNumberText.text = (index + 1).ToString();

            if (_slotButton != null)
            {
                _slotButton.onClick.RemoveAllListeners();
                _slotButton.onClick.AddListener(() => OnClicked?.Invoke(_slotIndex));
            }
        }

        public void RenderEmpty()
        {
            if (_iconImage != null)
            {
                _iconImage.sprite = null;
                _iconImage.enabled = false;
            }

            if (_quantityText != null)
                _quantityText.text = string.Empty;

            if (_fallbackNameText != null)
            {
                _fallbackNameText.text = string.Empty;
                _fallbackNameText.enabled = false;
            }
        }

        public void RenderItem(Sprite icon, string displayName, string countOrDurabilityLabel)
        {
            bool hasIcon = icon != null;

            if (_iconImage != null)
            {
                _iconImage.sprite = icon;
                _iconImage.preserveAspect = true;
                _iconImage.enabled = hasIcon;
            }

            if (_fallbackNameText != null)
            {
                _fallbackNameText.enabled = !hasIcon;
                _fallbackNameText.text = !hasIcon ? displayName : string.Empty;
            }

            if (_quantityText != null)
                _quantityText.text = countOrDurabilityLabel;
        }

        public void SetSelected(bool isSelected)
        {
            if (_selectionBorder != null)
                _selectionBorder.enabled = isSelected;

            if (_backgroundImage != null)
                _backgroundImage.color = isSelected ? _selectedBgColor : _normalBgColor;
        }
    }
}