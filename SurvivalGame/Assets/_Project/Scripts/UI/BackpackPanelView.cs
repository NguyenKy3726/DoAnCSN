using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SurvivalGame.Gameplay.Inventory;

namespace SurvivalGame.UI
{
    public struct HandcraftIconData
    {
        public Sprite Icon;
        public string ShortLabel;
        public bool CanCraft;
        public bool IsSelected;
    }

    public class BackpackPanelView : MonoBehaviour
    {
        private const int BagSlotStartIndex = 8;

        [Header("Khung 2 Tầng dùng chung")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private GameObject _personalTopRoot;  // EquipBox + HandcraftBox (chỉ hiện khi mở Ba lô cá nhân)
        [SerializeField] private GameObject _sharedBagRoot;    // Khung 24 ô Ba lô (dùng chung cho Ba lô, Trạm T1-T4, Purifier)
        [SerializeField] private TMP_Text _sharedBagHeaderText;

        [Header("Khung Trang bị Giáp & Giày (Index 32 & 33)")]
        [SerializeField] private HotbarSlotView _armorSlot;
        [SerializeField] private HotbarSlotView _shoesSlot;
        [SerializeField] private Image _armorPlaceholderIcon;
        [SerializeField] private Image _shoesPlaceholderIcon;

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

        private RectTransform _personalTopRect;
        private RectTransform _sharedBagRect;
        private Canvas _parentCanvas;

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;
        public bool IsPersonalModeOpen => IsOpen && _personalTopRoot != null && _personalTopRoot.activeSelf;

        public event Action<int> OnHandcraftSlotClicked;
        public event Action OnCraftOkClicked;
        public event Action<int> OnBagSlotClicked;
        public event Action<int> OnEquipmentSlotClicked;
        public event Action<int, int> OnSlotDragDropped;
        public event Action<int> OnTrashSlotDropped;
        public event Action OnTrashClicked;
        public event Action OnSplitHalfClicked;

        private void Awake()
        {
            if (_personalTopRoot != null) _personalTopRect = _personalTopRoot.GetComponent<RectTransform>();
            if (_sharedBagRoot != null) _sharedBagRect = _sharedBagRoot.GetComponent<RectTransform>();
            if (_panelRoot != null) _parentCanvas = _panelRoot.GetComponentInParent<Canvas>();

            if (_armorSlot != null)
            {
                _armorSlot.SetupInventorySlot(localIndex: 0, globalSlotIndex: InventoryModel.ArmorSlotIndex, allowDrag: true);
                _armorSlot.OnClicked += _ => OnEquipmentSlotClicked?.Invoke(InventoryModel.ArmorSlotIndex);
                _armorSlot.OnDroppedFromSlot += (fromIdx, toIdx) => OnSlotDragDropped?.Invoke(fromIdx, toIdx);
            }

            if (_shoesSlot != null)
            {
                _shoesSlot.SetupInventorySlot(localIndex: 1, globalSlotIndex: InventoryModel.ShoesSlotIndex, allowDrag: true);
                _shoesSlot.OnClicked += _ => OnEquipmentSlotClicked?.Invoke(InventoryModel.ShoesSlotIndex);
                _shoesSlot.OnDroppedFromSlot += (fromIdx, toIdx) => OnSlotDragDropped?.Invoke(fromIdx, toIdx);
            }

            if (_handcraftSlots != null)
            {
                for (int i = 0; i < _handcraftSlots.Length; i++)
                {
                    if (_handcraftSlots[i] == null) continue;
                    _handcraftSlots[i].SetupInventorySlot(localIndex: i, globalSlotIndex: -1, allowDrag: false);
                    _handcraftSlots[i].OnClicked += idx => OnHandcraftSlotClicked?.Invoke(idx);
                }
            }

            if (_bagSlots != null)
            {
                for (int i = 0; i < _bagSlots.Length; i++)
                {
                    if (_bagSlots[i] == null) continue;
                    _bagSlots[i].SetupInventorySlot(localIndex: i, globalSlotIndex: BagSlotStartIndex + i, allowDrag: true);
                    _bagSlots[i].OnClicked += idx => OnBagSlotClicked?.Invoke(idx);
                    _bagSlots[i].OnDroppedFromSlot += (fromIdx, toIdx) => OnSlotDragDropped?.Invoke(fromIdx, toIdx);
                }
            }

            if (_craftOkButton != null) _craftOkButton.onClick.AddListener(() => OnCraftOkClicked?.Invoke());
            if (_trashButton != null)
            {
                _trashButton.onClick.AddListener(() => OnTrashClicked?.Invoke());
                if (!_trashButton.TryGetComponent(out InventoryTrashDropZone trashDrop))
                    trashDrop = _trashButton.gameObject.AddComponent<InventoryTrashDropZone>();
                trashDrop.OnSlotDropped += idx => OnTrashSlotDropped?.Invoke(idx);
            }
            if (_splitHalfButton != null) _splitHalfButton.onClick.AddListener(() => OnSplitHalfClicked?.Invoke());

            Hide();
        }

        public void ShowPersonalMode()
        {
            if (_panelRoot != null) _panelRoot.SetActive(true);
            if (_personalTopRoot != null) _personalTopRoot.SetActive(true);
            if (_sharedBagRoot != null) _sharedBagRoot.SetActive(true);
            SetSharedHeader(string.Empty);
        }

        public void ShowSharedBagOnly(string headerTitle)
        {
            if (_panelRoot != null) _panelRoot.SetActive(true);
            if (_personalTopRoot != null) _personalTopRoot.SetActive(false);
            if (_sharedBagRoot != null) _sharedBagRoot.SetActive(true);
            SetSharedHeader(headerTitle);
        }

        public void Hide()
        {
            if (_personalTopRoot != null) _personalTopRoot.SetActive(false);
            if (_sharedBagRoot != null) _sharedBagRoot.SetActive(false);
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        private void SetSharedHeader(string title)
        {
            if (_sharedBagHeaderText == null) return;
            bool hasTitle = !string.IsNullOrEmpty(title);
            _sharedBagHeaderText.gameObject.SetActive(hasTitle);
            if (hasTitle) _sharedBagHeaderText.text = title;
        }

        public bool IsScreenPointInsideAnyPart(Vector2 screenPoint)
        {
            if (!IsOpen) return false;
            Camera uiCam = (_parentCanvas != null && _parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? _parentCanvas.worldCamera
                : null;

            if (_personalTopRoot != null && _personalTopRoot.activeSelf && _personalTopRect != null &&
                RectTransformUtility.RectangleContainsScreenPoint(_personalTopRect, screenPoint, uiCam))
                return true;

            if (_sharedBagRoot != null && _sharedBagRoot.activeSelf && _sharedBagRect != null &&
                RectTransformUtility.RectangleContainsScreenPoint(_sharedBagRect, screenPoint, uiCam))
                return true;

            return false;
        }

        public int BagSlotCount => _bagSlots != null ? _bagSlots.Length : 0;
        public int HandcraftSlotCount => _handcraftSlots != null ? _handcraftSlots.Length : 0;

        public void RenderEquipmentSlot(int equipGlobalIndex, Sprite icon, string displayName, string badge, bool hasItem, bool isSelected)
        {
            HotbarSlotView targetSlot = equipGlobalIndex == InventoryModel.ArmorSlotIndex ? _armorSlot : _shoesSlot;
            Image placeholder = equipGlobalIndex == InventoryModel.ArmorSlotIndex ? _armorPlaceholderIcon : _shoesPlaceholderIcon;
            if (targetSlot == null) return;

            if (hasItem) targetSlot.RenderItem(icon, displayName, badge);
            else targetSlot.RenderEmpty();

            targetSlot.SetSelected(isSelected);
            if (placeholder != null) placeholder.enabled = !hasItem;
        }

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
                        _handcraftSlots[i].SetSlotStyle(true, !d.CanCraft);
                        _handcraftSlots[i].SetSelected(d.IsSelected);
                    }
                }
            }

            if (_selectedRecipeInfoText != null) _selectedRecipeInfoText.text = selectedInfo;
            if (_craftOkButton != null) _craftOkButton.interactable = canCraftSelected;
            if (_craftOkButtonBg != null) _craftOkButtonBg.color = canCraftSelected ? _okReadyColor : _okDisabledColor;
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