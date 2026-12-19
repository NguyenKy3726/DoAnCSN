using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Survival;
using SurvivalGame.Systems.Save;
using SurvivalGame.Systems.SceneFlow;
using SurvivalGame.Systems.Time;


namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng Presenter của bảng Game Over:
    /// Lắng nghe GameEvents.OnPlayerDied, OnDawnReached, OnEnemyKilled ->
    /// Kết toán thưởng sống sót = Số ngày hoàn tất × WorldConfigSO.survivalSpRewardPerDay (đúng 1 lần) vào Ví SP chung.
    /// </summary>
    public class GameOverPresenter : MonoBehaviour
    {
        [Header("Tham chiếu MVP & Hệ thống")]
        [SerializeField] private GameOverPanelView _view;
        [SerializeField] private PausePanelView _pauseView;
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private TimeManager _timeManager;
        [SerializeField] private PlayerCraftingController _playerCrafting;

        private MatchStatsModel _statsModel;

        private void Awake()
        {
            int spPerDay = _worldConfig != null ? _worldConfig.survivalSpRewardPerDay : 10;
            _statsModel = new MatchStatsModel(spPerDay);
        }

        private void OnEnable()
        {
            GameEvents.OnDawnReached += HandleDawnReached;
            GameEvents.OnEnemyKilled += HandleEnemyKilled;
            GameEvents.OnPlayerDied += HandlePlayerDied;

            if (_view != null)
            {
                _view.OnRetryClicked += HandleRetryClicked;
                _view.OnMainMenuClicked += HandleMainMenuClicked;
            }
        }

        private void Start()
        {
            if (_timeManager == null)
                _timeManager = FindFirstObjectByType<TimeManager>();

            if (_playerCrafting == null)
                _playerCrafting = FindFirstObjectByType<PlayerCraftingController>();
        }

        private void OnDisable()
        {
            GameEvents.OnDawnReached -= HandleDawnReached;
            GameEvents.OnEnemyKilled -= HandleEnemyKilled;
            GameEvents.OnPlayerDied -= HandlePlayerDied;

            if (_view != null)
            {
                _view.OnRetryClicked -= HandleRetryClicked;
                _view.OnMainMenuClicked -= HandleMainMenuClicked;
            }
        }

        private void HandleDawnReached(int newDay)
        {
            _statsModel?.SetCurrentDay(newDay);
        }

        private void HandleEnemyKilled(int _)
        {
            _statsModel?.RegisterEnemyKilled();
        }

        private void HandlePlayerDied()
        {
            if (_view == null || _statsModel == null) return;

            int finalDay = _timeManager != null ? _timeManager.CurrentDay : _statsModel.CurrentDay;

            // Kết toán thưởng sống sót đúng 1 lần và lưu ngay vào Ví SP chung (an toàn kể cả khi Force Quit)
            if (_statsModel.TryFinalizeMatch(finalDay, out int rewardSP) && rewardSP > 0)
            {
                if (_playerCrafting != null && _playerCrafting.Wallet != null)
                    _playerCrafting.Wallet.AddSP(rewardSP);
                else
                    GlobalWalletStore.AddSP(rewardSP);
            }

            if (_pauseView != null && _pauseView.IsOpen)
                _pauseView.Hide();
            GameSaveManager.Instance?.ClearActiveMatchAndSaveMeta();
            UnityEngine.Time.timeScale = 0f;

            string summary =
                $"Ngày đạt được: Ngày {_statsModel.CurrentDay} (Hoàn tất {_statsModel.CompletedDays} ngày)\n" +
                $"Zombie đã tiêu diệt: {_statsModel.ZombiesKilled}\n" +
                $"Tổng số dư Ví SP: {GlobalWalletStore.CurrentSP} SP";

            string rewardMsg =
                $"Bạn đã sống sót qua {_statsModel.CompletedDays} ngày.\n" +
                $"Nhận được +{_statsModel.FinalSurvivalRewardSP} Điểm Sinh Tồn (SP)!";

            _view.Show("BẠN ĐÃ GỤC NGÃ", summary, rewardMsg);
        }

        private void HandleRetryClicked()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            SceneFlowManager.RestartGameplay();
        }

        private void HandleMainMenuClicked()
        {
            AudioEvents.RaiseSfx(SfxType.UiClick);
            SceneFlowManager.LoadMainMenu();
        }
    }
}
