using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    public struct StationGridSlotData
    {
        public bool HasItem;
        public Sprite Icon;
        public string ShortLabel;
        public string BadgeText;
        public bool CanExecute;
        public bool IsSelected;
    }

    /// <summary>
    /// Tầng View của bảng Trạm chế tạo (Worktable / Factory / Laboratory / Anvil) phong cách Mine Survival:
    /// Lưới 2x6 phân trang, ruy-băng đổi màu theo Trạm, mũi tên ◀/▶ tự ẩn khi chỉ có 1 trang, nút OK & nút X.
    /// </summary>
    public class CraftingPanelView : MonoBehaviour
    {
        public const int SlotsPerPage = 12;

        [Header("Khung tổng & Nhận diện Trạm")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private Image _ribbonBgImage;
        [SerializeField] private Image _ribbonIconImage;
        [SerializeField] private TMP_Text _pageNumberText;
        [SerializeField] private TMP_Text _selectedInfoText;
        [SerializeField] private Button _closeButton;

        [Header("Lưới 12 ô (2 hàng x 6 cột) & Điều khiển")]
        [SerializeField] private HotbarSlotView[] _gridSlots;
        [SerializeField] private Button _prevPageButton;
        [SerializeField] private Button _nextPageButton;
        [SerializeField] private Button _okButton;
        [SerializeField] private Image _okButtonBg;

        [Header("Bảng màu trạng thái")]
        [SerializeField] private Color _slotReadyBg = new Color(0.84f, 0.71f, 0.52f, 1f);
        [SerializeField] private Color _slotMissingBg = new Color(0.54f, 0.48f, 0.39f, 1f);
        [SerializeField] private Color _slotEmptyBg = new Color(0.88f, 0.78f, 0.62f, 0.85f);
        [SerializeField] private Color _okReadyColor = new Color(0.42f, 0.72f, 0.24f, 1f);
        [SerializeField] private Color _okDisabledColor = new Color(0.48f, 0.48f, 0.50f, 1f);

        private RectTransform _panelRectTransform;
        private Canvas _parentCanvas;

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

        public event Action OnCloseClicked;
        public event Action<int> OnGridSlotClicked;
        public event Action OnPrevPageClicked;
        public event Action OnNextPageClicked;
        public event Action OnOkClicked;

        private void Awake()
        {
            if (_panelRoot != null)
            {
                _panelRectTransform = _panelRoot.GetComponent<RectTransform>();
                _parentCanvas = _panelRoot.GetComponentInParent<Canvas>();
            }

            if (_gridSlots != null)
            {
                for (int i = 0; i < _gridSlots.Length; i++)
                {
                    if (_gridSlots[i] == null) continue;
                    _gridSlots[i].SetupInventorySlot(localIndex: i, globalSlotIndex: -1, allowDrag: false);
                    _gridSlots[i].OnClicked += idx => OnGridSlotClicked?.Invoke(idx);
                }
            }

            if (_closeButton != null) _closeButton.onClick.AddListener(() => OnCloseClicked?.Invoke());
            if (_prevPageButton != null) _prevPageButton.onClick.AddListener(() => OnPrevPageClicked?.Invoke());
            if (_nextPageButton != null) _nextPageButton.onClick.AddListener(() => OnNextPageClicked?.Invoke());
            if (_okButton != null) _okButton.onClick.AddListener(() => OnOkClicked?.Invoke());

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

        public void SetStationTheme(Color ribbonColor, Sprite ribbonIcon = null)
        {
            if (_ribbonBgImage != null) _ribbonBgImage.color = ribbonColor;
            if (_ribbonIconImage != null && ribbonIcon != null) _ribbonIconImage.sprite = ribbonIcon;
        }

        public void RenderPage(
            IReadOnlyList<StationGridSlotData> pageSlots,
            int currentPageIndex,
            int totalPages,
            string selectedInfoText,
            bool canExecuteSelected)
        {
            bool showPaging = totalPages > 1;

            if (_pageNumberText != null)
            {
                _pageNumberText.gameObject.SetActive(showPaging);
                if (showPaging) _pageNumberText.text = (currentPageIndex + 1).ToString();
            }

            if (_prevPageButton != null)
            {
                _prevPageButton.gameObject.SetActive(showPaging);
                _prevPageButton.interactable = currentPageIndex > 0;
            }

            if (_nextPageButton != null)
            {
                _nextPageButton.gameObject.SetActive(showPaging);
                _nextPageButton.interactable = currentPageIndex < totalPages - 1;
            }

            if (_gridSlots != null)
            {
                for (int i = 0; i < _gridSlots.Length; i++)
                {
                    if (_gridSlots[i] == null) continue;

                    bool hasData = pageSlots != null && i < pageSlots.Count && pageSlots[i].HasItem;
                    if (hasData)
                    {
                        StationGridSlotData d = pageSlots[i];
                        _gridSlots[i].RenderItem(d.Icon, d.ShortLabel, d.BadgeText);
                        _gridSlots[i].SetSlotStyle(true, !d.CanExecute, d.CanExecute ? _slotReadyBg : _slotMissingBg);
                        _gridSlots[i].SetSelected(d.IsSelected);
                    }
                    else
                    {
                        _gridSlots[i].RenderEmpty();
                        _gridSlots[i].SetSlotStyle(false, false, _slotEmptyBg);
                        _gridSlots[i].SetSelected(false);
                    }
                }
            }

            if (_selectedInfoText != null) _selectedInfoText.text = selectedInfoText;
            if (_okButton != null) _okButton.interactable = canExecuteSelected;
            if (_okButtonBg != null) _okButtonBg.color = canExecuteSelected ? _okReadyColor : _okDisabledColor;
        }

        public bool IsScreenPointInsidePanel(Vector2 screenPoint)
        {
            if (!IsOpen || _panelRectTransform == null) return false;
            Camera uiCamera = (_parentCanvas != null && _parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? _parentCanvas.worldCamera
                : null;
            return RectTransformUtility.RectangleContainsScreenPoint(_panelRectTransform, screenPoint, uiCamera);
        }
    }
}