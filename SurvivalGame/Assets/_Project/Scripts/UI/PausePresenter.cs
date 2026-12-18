using UnityEngine;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Systems.Audio;
using SurvivalGame.Systems.SceneFlow;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng Presenter điều khiển Menu Pause (phím Esc) trong 02_Gameplay:
    /// - Ưu tiên để Esc đóng các bảng phụ đang mở trước (không mở đè Pause trong cùng 1 frame).
    /// - Tạm dừng UnityEngine.Time.timeScale = 0f và nối trực tiếp 3 thanh trượt âm lượng vào AudioManager.
    /// </summary>
    public class PausePresenter : MonoBehaviour
    {
        [Header("Tham chiếu MVP")]
        [SerializeField] private PausePanelView _view;
        [SerializeField] private GameOverPanelView _gameOverView;

        [Header("Các bảng phụ cần ưu tiên đóng trước bằng Esc")]
        [SerializeField] private CraftingPanelView _craftingView;
        [SerializeField] private WaterPurifierPanelView _purifierView;
        [SerializeField] private UpgradePanelView _upgradeView;

        private bool _wasAnySubPanelOpen;

        public bool IsPaused => _view != null && _view.IsOpen;

        private void OnEnable()
        {
            if (_view != null)
            {
                _view.OnResumeClicked += ResumeGame;
                _view.OnManualSaveClicked += HandleManualSaveClicked;
                _view.OnMainMenuClicked += HandleReturnToMainMenu;
                _view.OnMasterVolumeChanged += HandleMasterChanged;
                _view.OnBgmVolumeChanged += HandleBgmChanged;
                _view.OnSfxVolumeChanged += HandleSfxChanged;
            }
        }

        private void OnDisable()
        {
            if (_view != null)
            {
                _view.OnResumeClicked -= ResumeGame;
                _view.OnManualSaveClicked -= HandleManualSaveClicked;
                _view.OnMainMenuClicked -= HandleReturnToMainMenu;
                _view.OnMasterVolumeChanged -= HandleMasterChanged;
                _view.OnBgmVolumeChanged -= HandleBgmChanged;
                _view.OnSfxVolumeChanged -= HandleSfxChanged;
            }
        }

        private void OnDestroy()
        {
            // Đảm bảo không bao giờ để kẹt timeScale = 0 khi thoát Scene
            if (UnityEngine.Time.timeScale == 0f)
                UnityEngine.Time.timeScale = 1f;
        }

        private void Update()
        {
            if (_view == null) return;
            if (_gameOverView != null && _gameOverView.IsOpen) return;

            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;

            // Nếu đang mở Pause -> tiếp tục game
            if (_view.IsOpen)
            {
                ResumeGame();
                return;
            }

            // Nếu vừa có bảng phụ mở (hoặc đang mở) -> đóng bảng phụ, không bật Pause cùng frame
            if (_wasAnySubPanelOpen || IsAnySubPanelOpen())
            {
                if (_upgradeView != null && _upgradeView.IsOpen)
                    _upgradeView.Hide();
                return;
            }

            PauseGame();
        }

        private void LateUpdate()
        {
            _wasAnySubPanelOpen = IsAnySubPanelOpen();
        }

        public void PauseGame()
        {
            if (_view == null) return;

            UnityEngine.Time.timeScale = 0f;
            SyncSlidersFromAudioManager();
            // Chưa mở Lưu tay ở 12.1 -> sẽ kích hoạt ở Bước 12.2
            _view.Show(allowManualSave: false);
            AudioEvents.RaiseSfx(SfxType.UiClick);
        }

        public void ResumeGame()
        {
            if (_view == null) return;

            _view.Hide();
            UnityEngine.Time.timeScale = 1f;
            AudioEvents.RaiseSfx(SfxType.UiClick);
        }

        private void HandleManualSaveClicked()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            Debug.Log("[Pause] Chức năng Lưu tay JSON sẽ được nối hoàn chỉnh ở Bước 12.2.");
        }

        private void HandleReturnToMainMenu()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            SceneFlowManager.LoadMainMenu();
        }

        private void HandleMasterChanged(float value)
        {
            AudioManager.Instance?.SetMasterVolume(value);
            RefreshVolumeLabels();
        }

        private void HandleBgmChanged(float value)
        {
            AudioManager.Instance?.SetBgmVolume(value);
            RefreshVolumeLabels();
        }

        private void HandleSfxChanged(float value)
        {
            AudioManager.Instance?.SetSfxVolume(value);
            RefreshVolumeLabels();
        }

        private void SyncSlidersFromAudioManager()
        {
            if (_view == null || AudioManager.Instance == null) return;
            _view.SyncVolumeSliders(
                AudioManager.Instance.MasterVolume,
                AudioManager.Instance.BgmVolume,
                AudioManager.Instance.SfxVolume);
        }

        private void RefreshVolumeLabels()
        {
            if (_view == null || AudioManager.Instance == null) return;
            _view.UpdateVolumeLabels(
                AudioManager.Instance.MasterVolume,
                AudioManager.Instance.BgmVolume,
                AudioManager.Instance.SfxVolume);
        }

        private bool IsAnySubPanelOpen()
        {
            return (_craftingView != null && _craftingView.IsOpen)
                || (_purifierView != null && _purifierView.IsOpen)
                || (_upgradeView != null && _upgradeView.IsOpen);
        }
    }
}
