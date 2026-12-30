using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng View của Menu Pause phong cách Giấy da lệch trái (Ảnh 3):
    /// - Nút xanh lá lớn Play (Tiếp tục)
    /// - Khung lõm chứa 2 nút tròn vàng Bật/Tắt nhanh BGM & SFX
    /// - Hàng dưới: 2 nút vuông Ngôi nhà + Đĩa mềm (Về Menu / Lưu) và Mũi tên xoay (Chơi lại).
    /// </summary>
    public class PausePanelView : MonoBehaviour
    {
        [Header("Khung bảng Pause")]
        [SerializeField] private GameObject _panelRoot;

        [Header("Các nút điều khiển")]
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _bgmToggleButton;
        [SerializeField] private Image _bgmToggleBg;
        [SerializeField] private TMP_Text _bgmStateLabel;
        [SerializeField] private Button _sfxToggleButton;
        [SerializeField] private Image _sfxToggleBg;
        [SerializeField] private TMP_Text _sfxStateLabel;
        [SerializeField] private Button _mainMenuButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Image _restartButtonBg;
        [SerializeField] private TMP_Text _restartConfirmLabel;

        [Header("Màu trạng thái Bật / Tắt Âm thanh & Xác nhận Chơi lại")]
        [SerializeField] private Color _audioOnColor = new Color(0.98f, 0.78f, 0.14f, 1f);
        [SerializeField] private Color _audioOffColor = new Color(0.55f, 0.55f, 0.58f, 1f);
        [SerializeField] private Color _restartNormalColor = new Color(0.24f, 0.68f, 0.28f, 1f);
        [SerializeField] private Color _restartConfirmColor = new Color(0.86f, 0.30f, 0.24f, 1f);

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

        public event Action OnResumeClicked;
        public event Action OnBgmToggleClicked;
        public event Action OnSfxToggleClicked;
        public event Action OnMainMenuClicked;
        public event Action OnRestartClicked;

        private void Awake()
        {
            if (_resumeButton != null) _resumeButton.onClick.AddListener(() => OnResumeClicked?.Invoke());
            if (_bgmToggleButton != null) _bgmToggleButton.onClick.AddListener(() => OnBgmToggleClicked?.Invoke());
            if (_sfxToggleButton != null) _sfxToggleButton.onClick.AddListener(() => OnSfxToggleClicked?.Invoke());
            if (_mainMenuButton != null) _mainMenuButton.onClick.AddListener(() => OnMainMenuClicked?.Invoke());
            if (_restartButton != null) _restartButton.onClick.AddListener(() => OnRestartClicked?.Invoke());

            Hide();
        }

        public void Show()
        {
            SetRestartConfirmState(false);
            if (_panelRoot != null) _panelRoot.SetActive(true);
        }

        public void Hide()
        {
            SetRestartConfirmState(false);
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        public void SetRestartConfirmState(bool waitingConfirm)
        {
            if (_restartButtonBg == null && _restartButton != null)
                _restartButton.TryGetComponent(out _restartButtonBg);

            if (_restartButtonBg != null)
                _restartButtonBg.color = waitingConfirm ? _restartConfirmColor : _restartNormalColor;

            if (_restartConfirmLabel != null)
            {
                _restartConfirmLabel.text = waitingConfirm ? "Bấm lại = Reset!" : string.Empty;
                _restartConfirmLabel.gameObject.SetActive(waitingConfirm);
            }
        }

        public void RenderAudioStates(bool isBgmMuted, bool isSfxMuted)
        {
            if (_bgmToggleBg != null) _bgmToggleBg.color = isBgmMuted ? _audioOffColor : _audioOnColor;
            if (_bgmStateLabel != null) _bgmStateLabel.text = isBgmMuted ? "BGM: TẮT" : "BGM: BẬT";

            if (_sfxToggleBg != null) _sfxToggleBg.color = isSfxMuted ? _audioOffColor : _audioOnColor;
            if (_sfxStateLabel != null) _sfxStateLabel.text = isSfxMuted ? "SFX: TẮT" : "SFX: BẬT";
        }
    }
}
