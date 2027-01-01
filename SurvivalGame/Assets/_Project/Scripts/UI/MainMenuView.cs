using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng View của Sảnh chờ 01_MainMenu phong cách Ảnh 1:
    /// - Góc trên phải: Thanh viên thuốc SP
    /// - Cạnh trái: Nút xanh mở Cửa hàng Thú cưng & Loadout 1/1
    /// - Giữa trái: Nhân vật xem trước + Pet đang mang (nếu có)
    /// - Giữa phải: 2 nút vàng lớn CHƠI MỚI & TIẾP TỤC
    /// - Góc dưới phải: 3 nút tròn vàng (Cài đặt ⚙, Hướng dẫn ?, Thoát ⏻).
    /// </summary>
    public class MainMenuView : MonoBehaviour
    {
        [Header("Chỉ số & Sân khấu xem trước")]
        [SerializeField] private TMP_Text _spBalanceText;
        [SerializeField] private Image _previewCharacterImage;
        [SerializeField] private TMP_Text _heroNameText;
        [SerializeField] private TMP_Text _heroPerkSummaryText;
        [SerializeField] private TMP_Text _selectedPetSummaryText;
        [SerializeField] private Image _previewPetImage;
        [SerializeField] private Button _previewStageButton;

        [Header("Các nút Menu chính")]
        [SerializeField] private Button _playButton;
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _petShopButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _helpButton;
        [SerializeField] private Button _quitButton;

        [Header("Bảng Cài đặt Âm lượng (3 thanh trượt)")]
        [SerializeField] private GameObject _settingsPanelRoot;
        [SerializeField] private Slider _masterSlider;
        [SerializeField] private TMP_Text _masterValueText;
        [SerializeField] private Slider _bgmSlider;
        [SerializeField] private TMP_Text _bgmValueText;
        [SerializeField] private Slider _sfxSlider;
        [SerializeField] private TMP_Text _sfxValueText;
        [SerializeField] private Button _closeSettingsButton;

        [Header("Bảng Hướng dẫn điều khiển PC (?)")]
        [SerializeField] private GameObject _helpPanelRoot;
        [SerializeField] private Button _closeHelpButton;

        [Header("Hộp Xác nhận Chơi Mới (Tránh bấm nhầm mất ván lưu dở)")]
        [SerializeField] private GameObject _confirmNewGamePanelRoot;
        [SerializeField] private TMP_Text _confirmNewGameBodyText;
        [SerializeField] private Button _confirmNewGameAcceptButton;
        [SerializeField] private Button _confirmNewGameCancelButton;

        [Header("Hộp Thông báo Khôi phục / Hỏng Local Save (AC-101)")]
        [SerializeField] private GameObject _saveNoticePanelRoot;
        [SerializeField] private TMP_Text _saveNoticeTitleText;
        [SerializeField] private TMP_Text _saveNoticeBodyText;
        [SerializeField] private Button _saveNoticeConfirmButton;
        [SerializeField] private TMP_Text _saveNoticeConfirmLabel;

        public bool IsSettingsOpen => _settingsPanelRoot != null && _settingsPanelRoot.activeSelf;
        public bool IsHelpOpen => _helpPanelRoot != null && _helpPanelRoot.activeSelf;
        public bool IsConfirmNewGameOpen => _confirmNewGamePanelRoot != null && _confirmNewGamePanelRoot.activeSelf;
        public bool IsSaveNoticeOpen => _saveNoticePanelRoot != null && _saveNoticePanelRoot.activeSelf;
        public bool HasConfirmNewGamePanel => _confirmNewGamePanelRoot != null;
        public bool HasSaveNoticePanel => _saveNoticePanelRoot != null;

        public event Action OnPlayClicked;
        public event Action OnContinueClicked;
        public event Action OnPetShopClicked;
        public event Action OnSettingsClicked;
        public event Action OnHelpClicked;
        public event Action OnQuitClicked;
        public event Action OnCloseSettingsClicked;
        public event Action OnCloseHelpClicked;
        public event Action OnConfirmNewGameAccepted;
        public event Action OnConfirmNewGameCancelled;
        public event Action OnSaveNoticeConfirmed;

        public event Action<float> OnMasterVolumeChanged;
        public event Action<float> OnBgmVolumeChanged;
        public event Action<float> OnSfxVolumeChanged;

        private void Awake()
        {
            if (_playButton != null) _playButton.onClick.AddListener(() => OnPlayClicked?.Invoke());
            if (_continueButton != null) _continueButton.onClick.AddListener(() => OnContinueClicked?.Invoke());
            if (_petShopButton != null) _petShopButton.onClick.AddListener(() => OnPetShopClicked?.Invoke());
            if (_previewStageButton != null) _previewStageButton.onClick.AddListener(() => OnPetShopClicked?.Invoke());
            if (_settingsButton != null) _settingsButton.onClick.AddListener(() => OnSettingsClicked?.Invoke());
            if (_helpButton != null) _helpButton.onClick.AddListener(() => OnHelpClicked?.Invoke());
            if (_quitButton != null) _quitButton.onClick.AddListener(() => OnQuitClicked?.Invoke());
            if (_closeSettingsButton != null) _closeSettingsButton.onClick.AddListener(() => OnCloseSettingsClicked?.Invoke());
            if (_closeHelpButton != null) _closeHelpButton.onClick.AddListener(() => OnCloseHelpClicked?.Invoke());
            if (_confirmNewGameAcceptButton != null) _confirmNewGameAcceptButton.onClick.AddListener(() => OnConfirmNewGameAccepted?.Invoke());
            if (_confirmNewGameCancelButton != null) _confirmNewGameCancelButton.onClick.AddListener(() => OnConfirmNewGameCancelled?.Invoke());
            if (_saveNoticeConfirmButton != null) _saveNoticeConfirmButton.onClick.AddListener(() => OnSaveNoticeConfirmed?.Invoke());

            if (_masterSlider != null) _masterSlider.onValueChanged.AddListener(v => OnMasterVolumeChanged?.Invoke(v));
            if (_bgmSlider != null) _bgmSlider.onValueChanged.AddListener(v => OnBgmVolumeChanged?.Invoke(v));
            if (_sfxSlider != null) _sfxSlider.onValueChanged.AddListener(v => OnSfxVolumeChanged?.Invoke(v));

            SetSettingsVisible(false);
            SetHelpVisible(false);
            SetConfirmNewGameVisible(false);
            HideSaveNotice();
        }

        public void RenderLobbySummary(int currentSP, string selectedPetName, Sprite selectedPetSprite, bool canContinueSave)
        {
            if (_spBalanceText != null)
                _spBalanceText.text = currentSP.ToString("N0");

            if (_selectedPetSummaryText != null)
            {
                _selectedPetSummaryText.text = string.IsNullOrEmpty(selectedPetName)
                    ? "Thú cưng (0/1): Chưa chọn"
                    : $"Thú cưng (1/1): {selectedPetName}";
            }

            if (_previewPetImage != null)
            {
                _previewPetImage.sprite = selectedPetSprite;
                _previewPetImage.preserveAspect = true;
                _previewPetImage.enabled = selectedPetSprite != null;
            }

            if (_continueButton != null)
                _continueButton.interactable = canContinueSave;
        }

        public void RenderLobbyCharacter(string characterName, string perkSummary, Sprite characterSprite)
        {
            if (_heroNameText != null && !string.IsNullOrEmpty(characterName))
                _heroNameText.text = characterName.ToUpperInvariant();

            if (_heroPerkSummaryText != null)
                _heroPerkSummaryText.text = perkSummary ?? string.Empty;

            if (_previewCharacterImage != null && characterSprite != null)
            {
                _previewCharacterImage.sprite = characterSprite;
                _previewCharacterImage.preserveAspect = true;
                _previewCharacterImage.color = Color.white;
                _previewCharacterImage.enabled = true;
            }
        }

        public void SetSettingsVisible(bool visible)
        {
            if (_settingsPanelRoot != null) _settingsPanelRoot.SetActive(visible);
        }

        public void SetHelpVisible(bool visible)
        {
            if (_helpPanelRoot != null) _helpPanelRoot.SetActive(visible);
        }

        public void SetConfirmNewGameVisible(bool visible, string message = null)
        {
            if (_confirmNewGameBodyText != null && !string.IsNullOrEmpty(message))
                _confirmNewGameBodyText.text = message;

            if (_confirmNewGamePanelRoot != null)
                _confirmNewGamePanelRoot.SetActive(visible);
        }

        public void ShowSaveNotice(string title, string body, string buttonLabel)
        {
            if (_saveNoticeTitleText != null) _saveNoticeTitleText.text = title;
            if (_saveNoticeBodyText != null) _saveNoticeBodyText.text = body;
            if (_saveNoticeConfirmLabel != null) _saveNoticeConfirmLabel.text = buttonLabel;
            if (_saveNoticePanelRoot != null) _saveNoticePanelRoot.SetActive(true);
        }

        public void HideSaveNotice()
        {
            if (_saveNoticePanelRoot != null) _saveNoticePanelRoot.SetActive(false);
        }

        public void SyncVolumeSliders(float master, float bgm, float sfx)
        {
            if (_masterSlider != null) _masterSlider.SetValueWithoutNotify(master);
            if (_bgmSlider != null) _bgmSlider.SetValueWithoutNotify(bgm);
            if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(sfx);
            UpdateVolumeLabels(master, bgm, sfx);
        }

        public void UpdateVolumeLabels(float master, float bgm, float sfx)
        {
            if (_masterValueText != null) _masterValueText.text = $"{Mathf.RoundToInt(master * 100f)}%";
            if (_bgmValueText != null) _bgmValueText.text = $"{Mathf.RoundToInt(bgm * 100f)}%";
            if (_sfxValueText != null) _sfxValueText.text = $"{Mathf.RoundToInt(sfx * 100f)}%";
        }
    }
}
