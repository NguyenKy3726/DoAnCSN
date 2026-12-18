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
        [SerializeField] private TMP_Text _selectedPetSummaryText;
        [SerializeField] private Image _previewPetImage;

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

        public bool IsSettingsOpen => _settingsPanelRoot != null && _settingsPanelRoot.activeSelf;
        public bool IsHelpOpen => _helpPanelRoot != null && _helpPanelRoot.activeSelf;

        public event Action OnPlayClicked;
        public event Action OnContinueClicked;
        public event Action OnPetShopClicked;
        public event Action OnSettingsClicked;
        public event Action OnHelpClicked;
        public event Action OnQuitClicked;
        public event Action OnCloseSettingsClicked;
        public event Action OnCloseHelpClicked;

        public event Action<float> OnMasterVolumeChanged;
        public event Action<float> OnBgmVolumeChanged;
        public event Action<float> OnSfxVolumeChanged;

        private void Awake()
        {
            if (_playButton != null) _playButton.onClick.AddListener(() => OnPlayClicked?.Invoke());
            if (_continueButton != null) _continueButton.onClick.AddListener(() => OnContinueClicked?.Invoke());
            if (_petShopButton != null) _petShopButton.onClick.AddListener(() => OnPetShopClicked?.Invoke());
            if (_settingsButton != null) _settingsButton.onClick.AddListener(() => OnSettingsClicked?.Invoke());
            if (_helpButton != null) _helpButton.onClick.AddListener(() => OnHelpClicked?.Invoke());
            if (_quitButton != null) _quitButton.onClick.AddListener(() => OnQuitClicked?.Invoke());
            if (_closeSettingsButton != null) _closeSettingsButton.onClick.AddListener(() => OnCloseSettingsClicked?.Invoke());
            if (_closeHelpButton != null) _closeHelpButton.onClick.AddListener(() => OnCloseHelpClicked?.Invoke());

            if (_masterSlider != null) _masterSlider.onValueChanged.AddListener(v => OnMasterVolumeChanged?.Invoke(v));
            if (_bgmSlider != null) _bgmSlider.onValueChanged.AddListener(v => OnBgmVolumeChanged?.Invoke(v));
            if (_sfxSlider != null) _sfxSlider.onValueChanged.AddListener(v => OnSfxVolumeChanged?.Invoke(v));

            SetSettingsVisible(false);
            SetHelpVisible(false);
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
                _previewPetImage.enabled = selectedPetSprite != null;
            }

            if (_continueButton != null)
                _continueButton.interactable = canContinueSave;
        }

        public void SetSettingsVisible(bool visible)
        {
            if (_settingsPanelRoot != null) _settingsPanelRoot.SetActive(visible);
        }

        public void SetHelpVisible(bool visible)
        {
            if (_helpPanelRoot != null) _helpPanelRoot.SetActive(visible);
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
