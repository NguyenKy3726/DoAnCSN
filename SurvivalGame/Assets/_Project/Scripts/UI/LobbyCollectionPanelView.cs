using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    public enum LobbyCollectionTab
    {
        Characters = 0,
        Pets = 1,
        Gacha = 2
    }

    /// <summary>
    /// Màn hình Sưu tập Hàng ngang 3 Tab phong cách Mine Survival (Strict MVP View):
    /// - Tab 1 (Nhân vật) & Tab 2 (Thú cưng): Dải trượt ngang phóng to mục ở tâm, bóng đen Silhouette cho mục khóa,
    ///   bộ đếm Đã mở / Tổng, khung viên thuốc chỉ số và nút vàng CHỌN kèm dấu tích xanh.
    /// - Tab 3 (Gacha): 2 máy quay Gacha (Quay Nhân vật & Quay Thú cưng) bằng SP kèm thẻ chúc mừng khi trúng.
    /// </summary>
    public class LobbyCollectionPanelView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private static readonly Color ActiveTabColor = new Color(0.99f, 0.76f, 0.08f, 1f);
        private static readonly Color InactiveTabColor = new Color(0.38f, 0.68f, 0.86f, 1f);
        private static readonly Color SelectReadyColor = new Color(0.99f, 0.75f, 0.08f, 1f);
        private static readonly Color SelectLockedDimColor = new Color(0.56f, 0.74f, 0.66f, 0.48f);
        private static readonly Color GachaReadyBtnColor = new Color(0.99f, 0.75f, 0.08f, 1f);
        private static readonly Color GachaDisabledBtnColor = new Color(0.46f, 0.62f, 0.64f, 0.62f);

        [Header("Gốc Panel & Thanh trên cùng")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private Button _backButton;
        [SerializeField] private TMP_Text _spBalanceText;

        [Header("3 Nút Tab (Nhân vật | Thú cưng | Gacha)")]
        [SerializeField] private Button _characterTabButton;
        [SerializeField] private Image _characterTabBg;
        [SerializeField] private Button _petTabButton;
        [SerializeField] private Image _petTabBg;
        [SerializeField] private Button _gachaTabButton;
        [SerializeField] private Image _gachaTabBg;

        [Header("Nội dung Dải trượt Hàng ngang (Tab 1 & Tab 2)")]
        [SerializeField] private GameObject _carouselSectionRoot;
        [SerializeField] private TMP_Text _ownedCounterText;
        [SerializeField] private TMP_Text _focusedTitleText;
        [SerializeField] private RectTransform _carouselTrackRoot;
        [SerializeField] private List<CarouselItemSlotView> _carouselSlots = new List<CarouselItemSlotView>();
        [SerializeField] private Button _prevItemButton;
        [SerializeField] private Button _nextItemButton;
        [SerializeField] private TMP_Text _statPillText;
        [SerializeField] private Button _selectActionButton;
        [SerializeField] private Image _selectActionBg;
        [SerializeField] private TMP_Text _selectActionLabel;
        [SerializeField] private GameObject _equippedCheckmarkRoot;
        [SerializeField] private TMP_Text _carouselHintText;

        [Header("Nội dung 2 Máy quay Gacha (Tab 3)")]
        [SerializeField] private GameObject _gachaSectionRoot;
        [SerializeField] private RectTransform _charMachineRect;
        [SerializeField] private TMP_Text _charGachaTitleText;
        [SerializeField] private TMP_Text _charGachaRemainingText;
        [SerializeField] private Button _rollCharacterButton;
        [SerializeField] private Image _rollCharacterBtnBg;
        [SerializeField] private TMP_Text _rollCharacterCostText;
        [SerializeField] private GameObject _rollCharacterCoinIcon;

        [SerializeField] private RectTransform _petMachineRect;
        [SerializeField] private TMP_Text _petGachaTitleText;
        [SerializeField] private TMP_Text _petGachaRemainingText;
        [SerializeField] private Button _rollPetButton;
        [SerializeField] private Image _rollPetBtnBg;
        [SerializeField] private TMP_Text _rollPetCostText;
        [SerializeField] private GameObject _rollPetCoinIcon;
        [SerializeField] private TMP_Text _gachaNoticeText;

        [Header("Hộp Mở Bóng Gacha Trúng Thưởng")]
        [SerializeField] private GameObject _gachaRevealRoot;
        [SerializeField] private TMP_Text _revealHeaderText;
        [SerializeField] private Image _revealArtworkImage;
        [SerializeField] private TMP_Text _revealNameText;
        [SerializeField] private TMP_Text _revealPerkText;
        [SerializeField] private Button _revealEquipNowButton;
        [SerializeField] private Button _revealContinueButton;

        private LobbyCollectionTab _currentTab = LobbyCollectionTab.Characters;
        private int _activeItemCount;
        private int _targetFocusIndex;
        private float _visualFocusIndex;
        private bool _snapImmediateNextLayout;
        private float _dragStartX;
        private bool _dragConsumed;
        private float _charMachineBounceTimer;
        private float _petMachineBounceTimer;
        private bool _hasExplicitVisibilityRequest;
        private readonly List<int> _renderOrderIndices = new List<int>(12);

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;
        public bool IsRevealPopupOpen => _gachaRevealRoot != null && _gachaRevealRoot.activeSelf;

        public event Action OnCloseClicked;
        public event Action<LobbyCollectionTab> OnTabSelected;
        public event Action<int> OnFocusIndexRequested;
        public event Action OnSelectActionClicked;
        public event Action OnRollCharacterGachaClicked;
        public event Action OnRollPetGachaClicked;
        public event Action OnRevealEquipNowClicked;
        public event Action OnRevealContinueClicked;

        private void Awake()
        {
            if (_backButton != null) _backButton.onClick.AddListener(() => OnCloseClicked?.Invoke());
            if (_characterTabButton != null) _characterTabButton.onClick.AddListener(() => OnTabSelected?.Invoke(LobbyCollectionTab.Characters));
            if (_petTabButton != null) _petTabButton.onClick.AddListener(() => OnTabSelected?.Invoke(LobbyCollectionTab.Pets));
            if (_gachaTabButton != null) _gachaTabButton.onClick.AddListener(() => OnTabSelected?.Invoke(LobbyCollectionTab.Gacha));

            if (_prevItemButton != null) _prevItemButton.onClick.AddListener(() => StepFocus(-1));
            if (_nextItemButton != null) _nextItemButton.onClick.AddListener(() => StepFocus(1));
            if (_selectActionButton != null) _selectActionButton.onClick.AddListener(() => OnSelectActionClicked?.Invoke());

            if (_rollCharacterButton != null) _rollCharacterButton.onClick.AddListener(() => OnRollCharacterGachaClicked?.Invoke());
            if (_rollPetButton != null) _rollPetButton.onClick.AddListener(() => OnRollPetGachaClicked?.Invoke());

            if (_revealEquipNowButton != null) _revealEquipNowButton.onClick.AddListener(() => OnRevealEquipNowClicked?.Invoke());
            if (_revealContinueButton != null) _revealContinueButton.onClick.AddListener(() => OnRevealContinueClicked?.Invoke());

            HideRevealPopup();
            if (!_hasExplicitVisibilityRequest)
                Hide();
        }

        private void Update()
        {
            if (!IsOpen) return;

            float dt = UnityEngine.Time.unscaledDeltaTime;

            if (_currentTab != LobbyCollectionTab.Gacha && _activeItemCount > 0)
            {
                HandleCarouselKeyboardAndWheelInput();
                _visualFocusIndex = Mathf.Lerp(_visualFocusIndex, _targetFocusIndex, 1f - Mathf.Exp(-14f * dt));
                if (Mathf.Abs(_visualFocusIndex - _targetFocusIndex) < 0.002f)
                    _visualFocusIndex = _targetFocusIndex;

                UpdateCarouselSlotTransforms();
            }

            UpdateMachineBounce(dt);
        }

        public void Show(bool snapCarouselImmediate = true)
        {
            _hasExplicitVisibilityRequest = true;
            _snapImmediateNextLayout = snapCarouselImmediate;
            if (_panelRoot != null) _panelRoot.SetActive(true);
        }

        public void Hide()
        {
            _hasExplicitVisibilityRequest = true;
            HideRevealPopup();
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        public void RenderHeader(int spBalance, LobbyCollectionTab activeTab)
        {
            if (_currentTab != activeTab)
                _snapImmediateNextLayout = true;

            _currentTab = activeTab;

            if (_spBalanceText != null)
                _spBalanceText.text = spBalance.ToString("N0");

            if (_characterTabBg != null)
                _characterTabBg.color = activeTab == LobbyCollectionTab.Characters ? ActiveTabColor : InactiveTabColor;
            if (_petTabBg != null)
                _petTabBg.color = activeTab == LobbyCollectionTab.Pets ? ActiveTabColor : InactiveTabColor;
            if (_gachaTabBg != null)
                _gachaTabBg.color = activeTab == LobbyCollectionTab.Gacha ? ActiveTabColor : InactiveTabColor;

            bool showCarousel = activeTab != LobbyCollectionTab.Gacha;
            if (_carouselSectionRoot != null) _carouselSectionRoot.SetActive(showCarousel);
            if (_gachaSectionRoot != null) _gachaSectionRoot.SetActive(!showCarousel);
        }

        public void RenderCarousel(
            IReadOnlyList<CarouselEntryData> entries,
            int focusIndex,
            int unlockedCount,
            string actionLabel,
            bool actionInteractable,
            bool isLockedDimStyle,
            bool showEquippedCheckmark,
            string hintNotice)
        {
            _activeItemCount = entries != null ? Mathf.Min(entries.Count, _carouselSlots.Count) : 0;
            _targetFocusIndex = _activeItemCount > 0 ? Mathf.Clamp(focusIndex, 0, _activeItemCount - 1) : 0;

            if (_snapImmediateNextLayout)
            {
                _visualFocusIndex = _targetFocusIndex;
                _snapImmediateNextLayout = false;
            }

            int totalCount = entries != null ? entries.Count : 0;
            if (_ownedCounterText != null)
                _ownedCounterText.text = $"{unlockedCount} / {totalCount}";

            if (_activeItemCount > 0 && entries != null)
            {
                CarouselEntryData focused = entries[_targetFocusIndex];
                if (_focusedTitleText != null)
                    _focusedTitleText.text = focused.IsUnlocked ? focused.DisplayTitle : "?";

                if (_statPillText != null)
                    _statPillText.text = focused.StatPillText;
            }
            else
            {
                if (_focusedTitleText != null) _focusedTitleText.text = "?";
                if (_statPillText != null) _statPillText.text = string.Empty;
            }

            for (int i = 0; i < _carouselSlots.Count; i++)
            {
                CarouselItemSlotView slot = _carouselSlots[i];
                if (slot == null) continue;

                bool active = i < _activeItemCount;
                slot.gameObject.SetActive(active);
                if (active && entries != null)
                {
                    slot.Bind(i, entries[i], i == _targetFocusIndex, HandleSlotClicked);
                }
            }

            if (_prevItemButton != null) _prevItemButton.interactable = _targetFocusIndex > 0;
            if (_nextItemButton != null) _nextItemButton.interactable = _targetFocusIndex < _activeItemCount - 1;

            if (_selectActionLabel != null)
                _selectActionLabel.text = actionLabel;

            if (_selectActionButton != null)
                _selectActionButton.interactable = actionInteractable;

            if (_selectActionBg != null)
                _selectActionBg.color = isLockedDimStyle ? SelectLockedDimColor : SelectReadyColor;

            if (_equippedCheckmarkRoot != null)
                _equippedCheckmarkRoot.SetActive(showEquippedCheckmark);

            if (_carouselHintText != null)
            {
                _carouselHintText.text = hintNotice ?? string.Empty;
                _carouselHintText.gameObject.SetActive(!string.IsNullOrEmpty(hintNotice));
            }

            UpdateCarouselSlotTransforms();
        }

        public void RenderGachaTab(
            int charSpCost,
            int remainingCharacters,
            int totalUnlockableCharacters,
            bool canAffordCharGacha,
            int petSpCost,
            int remainingPets,
            int totalUnlockablePets,
            bool canAffordPetGacha,
            string gachaNotice)
        {
            bool charAvailable = remainingCharacters > 0;
            if (_charGachaTitleText != null)
                _charGachaTitleText.text = "Quay Nhân Vật";
            if (_charGachaRemainingText != null)
                _charGachaRemainingText.text = charAvailable
                    ? $"Chưa mở: {remainingCharacters} / {totalUnlockableCharacters} (Không trùng)"
                    : "Đã sở hữu trọn bộ Nhân vật!";
            if (_rollCharacterCostText != null)
                _rollCharacterCostText.text = charAvailable ? charSpCost.ToString("N0") : "ĐÃ MỞ ĐỦ";
            if (_rollCharacterCoinIcon != null)
                _rollCharacterCoinIcon.SetActive(charAvailable);
            if (_rollCharacterButton != null)
                _rollCharacterButton.interactable = charAvailable;
            if (_rollCharacterBtnBg != null)
                _rollCharacterBtnBg.color = (charAvailable && canAffordCharGacha) ? GachaReadyBtnColor : GachaDisabledBtnColor;

            bool petAvailable = remainingPets > 0;
            if (_petGachaTitleText != null)
                _petGachaTitleText.text = "Quay Thú Cưng";
            if (_petGachaRemainingText != null)
                _petGachaRemainingText.text = petAvailable
                    ? $"Chưa mở: {remainingPets} / {totalUnlockablePets} (Không trùng)"
                    : "Đã sở hữu trọn bộ Thú cưng!";
            if (_rollPetCostText != null)
                _rollPetCostText.text = petAvailable ? petSpCost.ToString("N0") : "ĐÃ MỞ ĐỦ";
            if (_rollPetCoinIcon != null)
                _rollPetCoinIcon.SetActive(petAvailable);
            if (_rollPetButton != null)
                _rollPetButton.interactable = petAvailable;
            if (_rollPetBtnBg != null)
                _rollPetBtnBg.color = (petAvailable && canAffordPetGacha) ? GachaReadyBtnColor : GachaDisabledBtnColor;

            if (_gachaNoticeText != null)
            {
                _gachaNoticeText.text = gachaNotice ?? string.Empty;
                _gachaNoticeText.gameObject.SetActive(!string.IsNullOrEmpty(gachaNotice));
            }
        }

        public void TriggerMachineBounce(bool isCharacterMachine)
        {
            if (isCharacterMachine)
                _charMachineBounceTimer = 0.36f;
            else
                _petMachineBounceTimer = 0.36f;
        }

        public void ShowRevealPopup(string header, Sprite artwork, string displayName, string perkText)
        {
            if (_gachaRevealRoot == null) return;

            if (_revealHeaderText != null) _revealHeaderText.text = header;
            if (_revealArtworkImage != null)
            {
                _revealArtworkImage.sprite = artwork;
                _revealArtworkImage.preserveAspect = true;
                _revealArtworkImage.enabled = artwork != null;
                _revealArtworkImage.color = Color.white;
            }
            if (_revealNameText != null) _revealNameText.text = displayName;
            if (_revealPerkText != null) _revealPerkText.text = perkText;

            _gachaRevealRoot.SetActive(true);
        }

        public void HideRevealPopup()
        {
            if (_gachaRevealRoot != null)
                _gachaRevealRoot.SetActive(false);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_currentTab == LobbyCollectionTab.Gacha || IsRevealPopupOpen) return;
            _dragStartX = eventData.position.x;
            _dragConsumed = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_currentTab == LobbyCollectionTab.Gacha || IsRevealPopupOpen || _dragConsumed) return;

            float dx = eventData.position.x - _dragStartX;
            if (Mathf.Abs(dx) >= 48f)
            {
                _dragConsumed = true;
                StepFocus(dx < 0f ? 1 : -1);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            _dragConsumed = false;
        }

        private void HandleSlotClicked(int index)
        {
            if (IsRevealPopupOpen) return;
            if (index >= 0 && index < _activeItemCount)
                OnFocusIndexRequested?.Invoke(index);
        }

        private void StepFocus(int direction)
        {
            if (_activeItemCount <= 0 || IsRevealPopupOpen) return;
            int next = Mathf.Clamp(_targetFocusIndex + direction, 0, _activeItemCount - 1);
            if (next != _targetFocusIndex)
                OnFocusIndexRequested?.Invoke(next);
        }

        private void HandleCarouselKeyboardAndWheelInput()
        {
            if (IsRevealPopupOpen) return;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)
                {
                    StepFocus(-1);
                    return;
                }
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
                {
                    StepFocus(1);
                    return;
                }
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                float scrollY = mouse.scroll.ReadValue().y;
                if (scrollY > 0.1f)
                    StepFocus(-1);
                else if (scrollY < -0.1f)
                    StepFocus(1);
            }
        }

        private void UpdateCarouselSlotTransforms()
        {
            if (_activeItemCount <= 0) return;

            _renderOrderIndices.Clear();

            for (int i = 0; i < _activeItemCount; i++)
            {
                CarouselItemSlotView slot = _carouselSlots[i];
                if (slot == null) continue;

                float delta = i - _visualFocusIndex;
                float absDelta = Mathf.Abs(delta);
                float sign = delta >= 0f ? 1f : -1f;

                // Khoảng cách thoáng rộng quanh mục phóng to ở chính giữa, xếp dọc trục ngang chuẩn Mine Survival
                float x = sign * (Mathf.Min(absDelta, 1f) * 256f + Mathf.Max(0f, absDelta - 1f) * 184f);
                float y = Mathf.Lerp(10f, -14f, Mathf.Clamp01(absDelta));
                float scale = absDelta <= 1f
                    ? Mathf.Lerp(1.68f, 0.86f, absDelta)
                    : Mathf.Lerp(0.86f, 0.66f, Mathf.Clamp01((absDelta - 1f) * 0.5f));

                RectTransform rt = slot.SlotRect;
                rt.anchoredPosition = new Vector2(x, y);
                rt.localScale = new Vector3(scale, scale, 1f);

                _renderOrderIndices.Add(i);
            }

            // Vẽ mục gần tâm nhất ở trên cùng để quá trình trượt phóng to luôn mượt
            _renderOrderIndices.Sort((a, b) =>
            {
                float da = Mathf.Abs(a - _visualFocusIndex);
                float db = Mathf.Abs(b - _visualFocusIndex);
                return db.CompareTo(da);
            });

            for (int order = 0; order < _renderOrderIndices.Count; order++)
            {
                int slotIdx = _renderOrderIndices[order];
                if (slotIdx >= 0 && slotIdx < _carouselSlots.Count && _carouselSlots[slotIdx] != null)
                    _carouselSlots[slotIdx].transform.SetSiblingIndex(order);
            }
        }

        private void UpdateMachineBounce(float dt)
        {
            if (_charMachineRect != null)
            {
                if (_charMachineBounceTimer > 0f)
                {
                    _charMachineBounceTimer = Mathf.Max(0f, _charMachineBounceTimer - dt);
                    float t = 1f - (_charMachineBounceTimer / 0.36f);
                    float punch = 1f + Mathf.Sin(t * Mathf.PI * 2f) * 0.08f * (1f - t);
                    _charMachineRect.localScale = new Vector3(punch, 2f - punch, 1f);
                }
                else
                {
                    _charMachineRect.localScale = Vector3.one;
                }
            }

            if (_petMachineRect != null)
            {
                if (_petMachineBounceTimer > 0f)
                {
                    _petMachineBounceTimer = Mathf.Max(0f, _petMachineBounceTimer - dt);
                    float t = 1f - (_petMachineBounceTimer / 0.36f);
                    float punch = 1f + Mathf.Sin(t * Mathf.PI * 2f) * 0.08f * (1f - t);
                    _petMachineRect.localScale = new Vector3(punch, 2f - punch, 1f);
                }
                else
                {
                    _petMachineRect.localScale = Vector3.one;
                }
            }
        }
    }
}

