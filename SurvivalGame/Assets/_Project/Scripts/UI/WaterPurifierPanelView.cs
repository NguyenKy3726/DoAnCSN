using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    public class WaterPurifierPanelView : MonoBehaviour
    {
        [Header("Khung tổng & Nút đóng")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private Button _closeButton;

        [Header("Cụm 2 Bình lọc nước (Trái: Drag Here | Phải: 0/10)")]
        [SerializeField] private Button _dragHereBottleButton;
        [SerializeField] private TMP_Text _rawWaterCountText;
        [SerializeField] private Image _cleanWaterFillImage;
        [SerializeField] private TMP_Text _cleanWaterCountText;

        [Header("Cột phải: 2 ô Chọn Chai/Xô + Trạng thái + Nút OK")]
        [SerializeField] private HotbarSlotView _bottleOptionSlot;
        [SerializeField] private HotbarSlotView _bucketOptionSlot;
        [SerializeField] private TMP_Text _hintStatusText;
        [SerializeField] private Button _okButton;
        [SerializeField] private Image _okButtonBg;

        [Header("Màu nút OK")]
        [SerializeField] private Color _okReadyColor = new Color(0.42f, 0.72f, 0.24f, 1f);
        [SerializeField] private Color _okDisabledColor = new Color(0.48f, 0.48f, 0.50f, 1f);

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

        public event Action<int> OnDirtySlotDropped; // globalSlotIndex kéo thả vào bình Drag Here
        public event Action OnDragHereClicked;       // Click trực tiếp bình Drag Here để đổ nhanh 1 vật chứa
        public event Action<bool> OnOptionSelected;  // false = Chai (1 đv), true = Xô (2 đv)
        public event Action OnOkClicked;
        public event Action OnCloseClicked;

        private void Awake()
        {
            if (_closeButton != null) _closeButton.onClick.AddListener(() => OnCloseClicked?.Invoke());
            if (_okButton != null) _okButton.onClick.AddListener(() => OnOkClicked?.Invoke());

            if (_dragHereBottleButton != null)
            {
                _dragHereBottleButton.onClick.AddListener(() => OnDragHereClicked?.Invoke());

                // Tái sử dụng InventoryTrashDropZone làm vùng nhận thả Drag & Drop từ 32 ô túi/Hotbar
                if (!_dragHereBottleButton.TryGetComponent(out InventoryTrashDropZone dropZone))
                    dropZone = _dragHereBottleButton.gameObject.AddComponent<InventoryTrashDropZone>();
                dropZone.OnSlotDropped += idx => OnDirtySlotDropped?.Invoke(idx);
            }

            if (_bottleOptionSlot != null)
            {
                _bottleOptionSlot.SetupInventorySlot(0, -1, false);
                _bottleOptionSlot.OnClicked += _ => OnOptionSelected?.Invoke(false);
            }

            if (_bucketOptionSlot != null)
            {
                _bucketOptionSlot.SetupInventorySlot(1, -1, false);
                _bucketOptionSlot.OnClicked += _ => OnOptionSelected?.Invoke(true);
            }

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

        public void RenderState(
            int rawUnits,
            int cleanUnits,
            int batchSize,
            Sprite bottleIcon,
            Sprite bucketIcon,
            bool bucketSelected,
            bool canTakeBottle,
            bool canTakeBucket,
            string hintText,
            bool canExecuteOk)
        {
            if (_rawWaterCountText != null) _rawWaterCountText.text = rawUnits.ToString();
            if (_cleanWaterCountText != null) _cleanWaterCountText.text = $"{cleanUnits}/{batchSize}";
            if (_cleanWaterFillImage != null)
                _cleanWaterFillImage.fillAmount = batchSize > 0 ? Mathf.Clamp01(cleanUnits / (float)batchSize) : 0f;

            if (_bottleOptionSlot != null)
            {
                _bottleOptionSlot.RenderItem(bottleIcon, "Chai", "1");
                _bottleOptionSlot.SetSlotStyle(true, !canTakeBottle);
                _bottleOptionSlot.SetSelected(!bucketSelected);
            }

            if (_bucketOptionSlot != null)
            {
                _bucketOptionSlot.RenderItem(bucketIcon, "Xô", "2");
                _bucketOptionSlot.SetSlotStyle(true, !canTakeBucket);
                _bucketOptionSlot.SetSelected(bucketSelected);
            }

            if (_hintStatusText != null) _hintStatusText.text = hintText;
            if (_okButton != null) _okButton.interactable = canExecuteOk;
            if (_okButtonBg != null) _okButtonBg.color = canExecuteOk ? _okReadyColor : _okDisabledColor;
        }
    }
}