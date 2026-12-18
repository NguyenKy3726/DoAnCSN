using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng View của Menu Pause trong 02_Gameplay (bật/tắt bằng Esc, tích hợp chỉnh âm lượng).
    /// </summary>
    public class PausePanelView : MonoBehaviour
    {
        [Header("Khung bảng Pause")]
        [SerializeField] private GameObject _panelRoot;

        [Header("Thanh trượt âm lượng (Master / BGM / SFX)")]
        [SerializeField] private Slider _masterSlider;
        [SerializeField] private TMP_Text _masterValueText;
        [SerializeField] private Slider _bgmSlider;
        [SerializeField] private TMP_Text _bgmValueText;
        [SerializeField] private Slider _sfxSlider;
        [SerializeField] private TMP_Text _sfxValueText;

        [Header("Nút điều khiển")]
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _manualSaveButton;
        [SerializeField] private Button _mainMenuButton;

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

        public event Action OnResumeClicked;
        public event Action OnManualSaveClicked;
        public event Action OnMainMenuClicked;

        public event Action<float> OnMasterVolumeChanged;
        public event Action<float> OnBgmVolumeChanged;
        public event Action<float> OnSfxVolumeChanged;

        private void Awake()
        {
            if (_resumeButton != null) _resumeButton.onClick.AddListener(() => OnResumeClicked?.Invoke());
            if (_manualSaveButton != null) _manualSaveButton.onClick.AddListener(() => OnManualSaveClicked?.Invoke());
            if (_mainMenuButton != null) _mainMenuButton.onClick.AddListener(() => OnMainMenuClicked?.Invoke());

            if (_masterSlider != null) _masterSlider.onValueChanged.AddListener(v => OnMasterVolumeChanged?.Invoke(v));
            if (_bgmSlider != null) _bgmSlider.onValueChanged.AddListener(v => OnBgmVolumeChanged?.Invoke(v));
            if (_sfxSlider != null) _sfxSlider.onValueChanged.AddListener(v => OnSfxVolumeChanged?.Invoke(v));

            Hide();
        }

        public void Show(bool allowManualSave)
        {
            if (_panelRoot != null) _panelRoot.SetActive(true);
            if (_manualSaveButton != null) _manualSaveButton.interactable = allowManualSave;
        }

        public void Hide()
        {
            if (_panelRoot != null) _panelRoot.SetActive(false);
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
