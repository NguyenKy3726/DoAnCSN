using System;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    public struct CarouselEntryData
    {
        public string Id;
        public string DisplayTitle;
        public string StatPillText;
        public Sprite PreviewSprite;
        public bool IsUnlocked;
        public bool IsEquipped;
    }

    /// <summary>
    /// Một phần tử trên dải trượt Hàng ngang (Horizontal Carousel) phong cách Mine Survival:
    /// - Khi đã mở khóa: hiển thị đầy đủ màu sắc.
    /// - Khi chưa mở khóa: tô bóng xám đen đặc trưng (Silhouette) dựa trên kênh Alpha của Sprite.
    /// </summary>
    public class CarouselItemSlotView : MonoBehaviour
    {
        private static readonly Color SilhouetteLockedColor = new Color(0.17f, 0.19f, 0.21f, 1f);

        [SerializeField] private RectTransform _slotRect;
        [SerializeField] private Button _clickButton;
        [SerializeField] private Image _artworkImage;
        [SerializeField] private Image _equippedBadgeImage;
        [SerializeField] private Image _groundShadowImage;

        private int _boundIndex;
        private Action<int> _onClicked;

        public RectTransform SlotRect => _slotRect != null ? _slotRect : (_slotRect = GetComponent<RectTransform>());

        private void Awake()
        {
            if (_slotRect == null) _slotRect = GetComponent<RectTransform>();
            if (_clickButton != null)
                _clickButton.onClick.AddListener(() => _onClicked?.Invoke(_boundIndex));
        }

        public void Bind(int index, CarouselEntryData data, bool isCenterFocus, Action<int> onClicked)
        {
            _boundIndex = index;
            _onClicked = onClicked;

            if (_artworkImage != null)
            {
                _artworkImage.sprite = data.PreviewSprite;
                _artworkImage.preserveAspect = true;
                _artworkImage.enabled = data.PreviewSprite != null;
                _artworkImage.color = data.IsUnlocked ? Color.white : SilhouetteLockedColor;
            }

            // Huy hiệu tích xanh nhỏ trên các mục bên cạnh đang được trang bị (mục ở tâm đã có dấu tích lớn cạnh nút Chọn)
            if (_equippedBadgeImage != null)
            {
                _equippedBadgeImage.gameObject.SetActive(data.IsUnlocked && data.IsEquipped && !isCenterFocus);
            }

            if (_groundShadowImage != null)
            {
                _groundShadowImage.color = new Color(0.05f, 0.24f, 0.28f, isCenterFocus ? 0.34f : 0.20f);
            }
        }
    }
}

