using UnityEngine;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Systems.Audio;
using SurvivalGame.Systems.SceneFlow;
using SurvivalGame.Systems.Save;

namespace SurvivalGame.UI
{
    public class PausePresenter : MonoBehaviour
    {
        [Header("Tham chiếu MVP")]
        [SerializeField] private PausePanelView _view;
        [SerializeField] private GameOverPanelView _gameOverView;

        [Header("Các bảng phụ cần ưu tiên đóng trước bằng Esc")]
        [SerializeField] private BackpackPanelView _backpackView;
        [SerializeField] private CraftingPanelView _craftingView;
        [SerializeField] private WaterPurifierPanelView _purifierView;
        [SerializeField] private StoragePanelView _storageView;
        [SerializeField] private UpgradePanelView _upgradeView;

        private const float RestartConfirmWindowSeconds = 3.5f;

        private bool _wasAnySubPanelOpen;
        private bool _waitingRestartConfirm;
        private float _restartConfirmTimer;

        public bool IsPaused => _view != null && _view.IsOpen;

        private void OnEnable()
        {
            if (_view != null)
            {
                _view.OnResumeClicked += ResumeGame;
                _view.OnBgmToggleClicked += HandleBgmToggle;
                _view.OnSfxToggleClicked += HandleSfxToggle;
                _view.OnMainMenuClicked += HandleReturnToMainMenu;
                _view.OnRestartClicked += HandleRestartClicked;
            }
        }

        private void OnDisable()
        {
            if (_view != null)
            {
                _view.OnResumeClicked -= ResumeGame;
                _view.OnBgmToggleClicked -= HandleBgmToggle;
                _view.OnSfxToggleClicked -= HandleSfxToggle;
                _view.OnMainMenuClicked -= HandleReturnToMainMenu;
                _view.OnRestartClicked -= HandleRestartClicked;
            }
        }

        private void OnDestroy()
        {
            if (UnityEngine.Time.timeScale == 0f)
                UnityEngine.Time.timeScale = 1f;
        }

        private void Update()
        {
            if (_view == null) return;
            if (_gameOverView != null && _gameOverView.IsOpen) return;

            if (_waitingRestartConfirm)
            {
                _restartConfirmTimer -= UnityEngine.Time.unscaledDeltaTime;
                if (_restartConfirmTimer <= 0f)
                {
                    _waitingRestartConfirm = false;
                    _view.SetRestartConfirmState(false);
                }
            }

            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;

            if (_view.IsOpen)
            {
                ResumeGame();
                return;
            }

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

            _waitingRestartConfirm = false;
            UnityEngine.Time.timeScale = 0f;
            RefreshAudioButtons();
            _view.Show();
            AudioEvents.RaiseSfx(SfxType.UiClick);
        }

        public void ResumeGame()
        {
            if (_view == null) return;

            _waitingRestartConfirm = false;
            _view.Hide();
            UnityEngine.Time.timeScale = 1f;
            AudioEvents.RaiseSfx(SfxType.UiClick);
        }

        private void HandleBgmToggle()
        {
            AudioManager.Instance?.ToggleBgmMute();
            AudioEvents.RaiseSfx(SfxType.UiClick);
            RefreshAudioButtons();
        }

        private void HandleSfxToggle()
        {
            AudioManager.Instance?.ToggleSfxMute();
            AudioEvents.RaiseSfx(SfxType.UiClick);
            RefreshAudioButtons();
        }

        private void HandleReturnToMainMenu()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            GameSaveManager.Instance?.SaveMatch(alsoWriteDawnBackup: false);
            SceneFlowManager.LoadMainMenu();
        }

        private void HandleRestartClicked()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);

            if (!_waitingRestartConfirm)
            {
                _waitingRestartConfirm = true;
                _restartConfirmTimer = RestartConfirmWindowSeconds;
                _view?.SetRestartConfirmState(true);
                return;
            }

            _waitingRestartConfirm = false;
            _view?.SetRestartConfirmState(false);
            SceneFlowManager.RestartGameplay();
        }

        private void RefreshAudioButtons()
        {
            if (_view == null || AudioManager.Instance == null) return;
            _view.RenderAudioStates(AudioManager.Instance.IsBgmMuted, AudioManager.Instance.IsSfxMuted);
        }

        private bool IsAnySubPanelOpen()
        {
            return (_backpackView != null && _backpackView.IsOpen)
                || (_craftingView != null && _craftingView.IsOpen)
                || (_purifierView != null && _purifierView.IsOpen)
                || (_storageView != null && _storageView.IsOpen)
                || (_upgradeView != null && _upgradeView.IsOpen);
        }
    }
}