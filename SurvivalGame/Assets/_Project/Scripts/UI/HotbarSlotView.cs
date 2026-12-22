using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng View đại diện cho 1 ô vật phẩm (Hotbar 0..7, Ba lô 8..31, Trang bị 32..33, hoặc ô công thức 2x6).
    /// Hỗ trợ Kéo-thả 2 chiều kèm bóng mờ bay theo con trỏ chuột trên Canvas.
    /// </summary>
    public class HotbarSlotView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        [Header("Thành phần UI của 1 ô")]
        [SerializeField] private Button _slotButton;
        [SerializeField] private Image _backgroundImage;
        [SerializeField] private Image _selectionBorder;
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _keyNumberText;
        [SerializeField] private TMP_Text _quantityText;
        [SerializeField] private TMP_Text _fallbackNameText;

        [Header("Màu trạng thái ô")]
        [SerializeField] private Color _normalBgColor = new Color(0.12f, 0.14f, 0.18f, 0.85f);
        [SerializeField] private Color _selectedBgColor = new Color(0.25f, 0.35f, 0.48f, 0.95f);

        private static Image _sharedDragGhostImage;
        private static RectTransform _sharedDragGhostRect;
        private static Canvas _sharedDragCanvas;

        private int _slotIndex;
        private int _globalSlotIndex = -1;
        private bool _allowDrag;
        private bool _hasItem;
        private bool _isDragging;
        private int _lastDragEndFrame = -1;
        private Color _activeNormalBgColor;
        private bool _useOverrideBg;

        public int GlobalSlotIndex => _globalSlotIndex;
        public bool IsDraggableItem => _allowDrag && _hasItem && _globalSlotIndex >= 0;

        public event Action<int> OnClicked;
        public event Action<int, int> OnDroppedFromSlot;

        public void SetupIndex(int index)
        {
            SetupInventorySlot(index, globalSlotIndex: -1, allowDrag: false);
        }

        public void SetupInventorySlot(int localIndex, int globalSlotIndex, bool allowDrag)
        {
            _slotIndex = localIndex;
            _globalSlotIndex = globalSlotIndex;
            _allowDrag = allowDrag;
            _useOverrideBg = false;

            if (_keyNumberText != null)
                _keyNumberText.text = (localIndex + 1).ToString();

            if (_slotButton != null)
            {
                _slotButton.onClick.RemoveAllListeners();
                _slotButton.onClick.AddListener(HandleButtonClick);
            }
        }

        public void RenderEmpty()
        {
            _hasItem = false;
            _useOverrideBg = false;

            if (_iconImage != null)
            {
                _iconImage.sprite = null;
                _iconImage.color = Color.white;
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
            _hasItem = true;
            _useOverrideBg = false;
            bool hasIcon = icon != null;

            if (_iconImage != null)
            {
                _iconImage.sprite = icon;
                _iconImage.preserveAspect = true;
                _iconImage.color = Color.white;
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

        /// <summary>
        /// Tùy chỉnh trạng thái hiển thị cho ô công thức / lựa chọn (sẫm màu khi thiếu nguyên liệu, khóa bấm khi là ô trống).
        /// </summary>
        public void SetSlotStyle(bool interactable, bool dimmed, Color? overrideBgColor = null)
        {
            if (_slotButton != null)
                _slotButton.interactable = interactable;

            if (_iconImage != null && _iconImage.enabled)
                _iconImage.color = dimmed ? new Color(0.75f, 0.72f, 0.68f, 0.82f) : Color.white;

            if (overrideBgColor.HasValue)
            {
                _useOverrideBg = true;
                _activeNormalBgColor = overrideBgColor.Value;
                if (_backgroundImage != null)
                    _backgroundImage.color = _activeNormalBgColor;
            }
            else
            {
                _useOverrideBg = false;
            }
        }

        public void SetSelected(bool isSelected)
        {
            if (_selectionBorder != null)
                _selectionBorder.enabled = isSelected;

            if (_backgroundImage != null)
            {
                Color baseCol = _useOverrideBg ? _activeNormalBgColor : _normalBgColor;
                _backgroundImage.color = isSelected && !_useOverrideBg ? _selectedBgColor : baseCol;
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !IsDraggableItem)
                return;

            _isDragging = true;

            if (_iconImage != null && _iconImage.enabled)
                _iconImage.color = new Color(1f, 1f, 1f, 0.45f);

            ShowDragGhost(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDragging) return;
            UpdateDragGhostPosition(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_isDragging) return;

            _isDragging = false;
            _lastDragEndFrame = Time.frameCount;

            if (_iconImage != null && _iconImage.enabled)
                _iconImage.color = Color.white;

            HideDragGhost();
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (!_allowDrag || _globalSlotIndex < 0 || eventData.pointerDrag == null)
                return;

            HotbarSlotView source = eventData.pointerDrag.GetComponent<HotbarSlotView>();
            if (source == null || !source.IsDraggableItem)
                return;

            if (source.GlobalSlotIndex == _globalSlotIndex)
                return;

            OnDroppedFromSlot?.Invoke(source.GlobalSlotIndex, _globalSlotIndex);
        }

        private void OnDisable()
        {
            if (_isDragging)
            {
                _isDragging = false;
                if (_iconImage != null) _iconImage.color = Color.white;
                HideDragGhost();
            }
        }

        private void HandleButtonClick()
        {
            if (_isDragging || Time.frameCount == _lastDragEndFrame)
                return;

            OnClicked?.Invoke(_slotIndex);
        }

        private void ShowDragGhost(PointerEventData eventData)
        {
            Canvas rootCanvas = GetComponentInParent<Canvas>();
            if (rootCanvas == null) return;
            rootCanvas = rootCanvas.rootCanvas;

            if (_sharedDragGhostImage == null || _sharedDragCanvas != rootCanvas)
            {
                GameObject ghostObj = new GameObject("InventoryDragGhost", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                ghostObj.layer = LayerMask.NameToLayer("UI");
                ghostObj.transform.SetParent(rootCanvas.transform, false);

                _sharedDragGhostRect = ghostObj.GetComponent<RectTransform>();
                _sharedDragGhostRect.sizeDelta = new Vector2(64f, 64f);

                _sharedDragGhostImage = ghostObj.GetComponent<Image>();
                _sharedDragGhostImage.preserveAspect = true;
                _sharedDragGhostImage.raycastTarget = false;
                _sharedDragCanvas = rootCanvas;
            }

            _sharedDragGhostImage.sprite = (_iconImage != null && _iconImage.enabled) ? _iconImage.sprite : null;
            _sharedDragGhostImage.color = new Color(1f, 1f, 1f, 0.88f);
            _sharedDragGhostImage.transform.SetAsLastSibling();
            _sharedDragGhostImage.gameObject.SetActive(true);

            UpdateDragGhostPosition(eventData);
        }

        private static void UpdateDragGhostPosition(PointerEventData eventData)
        {
            if (_sharedDragGhostRect == null || _sharedDragCanvas == null) return;

            Camera uiCam = _sharedDragCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : _sharedDragCanvas.worldCamera;

            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                _sharedDragCanvas.transform as RectTransform,
                eventData.position,
                uiCam,
                out Vector3 worldPoint))
            {
                _sharedDragGhostRect.position = worldPoint;
            }
        }

        private static void HideDragGhost()
        {
            if (_sharedDragGhostImage != null)
                _sharedDragGhostImage.gameObject.SetActive(false);
        }
    }
}