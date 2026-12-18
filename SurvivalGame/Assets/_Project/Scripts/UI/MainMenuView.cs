using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng View của Sảnh chờ 01_MainMenu (chuẩn MVP, kích thước chẵn 1080p).
    /// </summary>
    public class MainMenuView : MonoBehaviour
    {
        [Header("Thông tin Sảnh chờ")]
        [SerializeField] private TMP_Text _spBalanceText;
        [SerializeField] private TMP_Text _selectedPetSummaryText;

        [Header("Các nút Menu chính")]
        [SerializeField] private Button _playButton;
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _petShopButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _quitButton;

        [Header("Bảng Cài đặt Âm lượng")]
        [SerializeField] private GameObject _settingsPanelRoot;
        [SerializeField] private Slider _masterSlider;
        [SerializeField] private TMP_Text _masterValueText;
        [SerializeField] private Slider _bgmSlider;
        [SerializeField] private TMP_Text _bgmValueText;
        [SerializeField] private Slider _sfxSlider;
        [SerializeField] private TMP_Text _sfxValueText;
        [SerializeField] private Button _closeSettingsButton;

        public bool IsSettingsOpen => _settingsPanelRoot != null && _settingsPanelRoot.activeSelf;

        public event Action OnPlayClicked;
        public event Action OnContinueClicked;
        public event Action OnPetShopClicked;
        public event Action OnSettingsClicked;
        public event Action OnQuitClicked;
        public event Action OnCloseSettingsClicked;

        public event Action<float> OnMasterVolumeChanged;
        public event Action<float> OnBgmVolumeChanged;
        public event Action<float> OnSfxVolumeChanged;

        private void Awake()
        {
            if (_playButton != null) _playButton.onClick.AddListener(() => OnPlayClicked?.Invoke());
            if (_continueButton != null) _continueButton.onClick.AddListener(() => OnContinueClicked?.Invoke());
            if (_petShopButton != null) _petShopButton.onClick.AddListener(() => OnPetShopClicked?.Invoke());
            if (_settingsButton != null) _settingsButton.onClick.AddListener(() => OnSettingsClicked?.Invoke());
            if (_quitButton != null) _quitButton.onClick.AddListener(() => OnQuitClicked?.Invoke());
            if (_closeSettingsButton != null) _closeSettingsButton.onClick.AddListener(() => OnCloseSettingsClicked?.Invoke());

            if (_masterSlider != null) _masterSlider.onValueChanged.AddListener(v => OnMasterVolumeChanged?.Invoke(v));
            if (_bgmSlider != null) _bgmSlider.onValueChanged.AddListener(v => OnBgmVolumeChanged?.Invoke(v));
            if (_sfxSlider != null) _sfxSlider.onValueChanged.AddListener(v => OnSfxVolumeChanged?.Invoke(v));

            SetSettingsVisible(false);
        }

        public void RenderLobbySummary(int currentSP, string selectedPetName, bool canContinueSave)
        {
            if (_spBalanceText != null)
                _spBalanceText.text = $"Ví Điểm Sinh Tồn (SP): {currentSP}";

            if (_selectedPetSummaryText != null)
            {
                string petInfo = string.IsNullOrEmpty(selectedPetName)
                    ? "Loadout Thú cưng (0/1): Chưa chọn"
                    : $"Loadout Thú cưng (1/1): {selectedPetName}";
                _selectedPetSummaryText.text = petInfo;
            }

            if (_continueButton != null)
                _continueButton.interactable = canContinueSave;
        }

        public void SetSettingsVisible(bool visible)
        {
            if (_settingsPanelRoot != null)
                _settingsPanelRoot.SetActive(visible);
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
