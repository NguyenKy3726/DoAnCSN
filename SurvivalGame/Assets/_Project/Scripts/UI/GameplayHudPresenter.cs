using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Survival;
using SurvivalGame.Systems.Defense;
using SurvivalGame.Systems.Time;
using SurvivalGame.Systems.Weather;

namespace SurvivalGame.UI
{
    public class GameplayHudPresenter : MonoBehaviour
    {
        [Header("Các View HUD (Tầng hiển thị)")]
        [SerializeField] private SurvivalHudView _survivalView;
        [SerializeField] private WorldStatusHudView _worldStatusView;
        [SerializeField] private DefenseCapView _defenseCapView;
        [SerializeField] private PausePresenter _pausePresenter;

        [Header("Tham chiếu đồng bộ khởi đầu")]
        [SerializeField] private PlayerSurvivalController _playerSurvival;
        [SerializeField] private TimeManager _timeManager;
        [SerializeField] private WeatherManager _weatherManager;
        [SerializeField] private DefenseCapManager _defenseCapManager;

        [Header("Nhãn & Màu hiển thị Thời tiết theo Pha")]
        [SerializeField] private string _dawnLabel = "Sáng";
        [SerializeField] private Color _dawnColor = new Color(1f, 0.88f, 0.70f);
        [SerializeField] private string _dayLabel = "Nắng";
        [SerializeField] private Color _clearWeatherColor = new Color(1f, 0.94f, 0.62f);
        [SerializeField] private string _duskLabel = "Chiều";
        [SerializeField] private Color _duskColor = new Color(1f, 0.72f, 0.44f);
        [SerializeField] private string _nightFogLabel = "Sương";
        [SerializeField] private Color _nightFogColor = new Color(0.76f, 0.86f, 0.96f);
        [SerializeField] private string _rainLabel = "Mưa";
        [SerializeField] private Color _rainWeatherColor = new Color(0.55f, 0.85f, 1f);

        private WeatherState _currentWeather = WeatherState.Clear;
        private TimePhase _currentPhase = TimePhase.Dawn;

        private void OnEnable()
        {
            GameEvents.OnHealthChanged += HandleHealthChanged;
            GameEvents.OnHungerChanged += HandleHungerChanged;
            GameEvents.OnThirstChanged += HandleThirstChanged;
            GameEvents.OnTemperatureChanged += HandleTemperatureChanged;
            GameEvents.OnColdExposureChanged += HandleColdExposureChanged;
            GameEvents.OnHygieneChanged += HandleHygieneChanged;

            GameEvents.OnTimeChanged += HandleTimeChanged;
            GameEvents.OnTimePhaseChanged += HandleTimePhaseChanged;
            GameEvents.OnWeatherChanged += HandleWeatherChanged;
            GameEvents.OnDefenseCapChanged += HandleDefenseCapChanged;
            GlobalWalletStore.OnGlobalSPChanged += HandleSpChanged;

            if (_worldStatusView != null)
                _worldStatusView.OnPauseClicked += HandlePauseClicked;
        }

        private void OnDisable()
        {
            GameEvents.OnHealthChanged -= HandleHealthChanged;
            GameEvents.OnHungerChanged -= HandleHungerChanged;
            GameEvents.OnThirstChanged -= HandleThirstChanged;
            GameEvents.OnTemperatureChanged -= HandleTemperatureChanged;
            GameEvents.OnColdExposureChanged -= HandleColdExposureChanged;
            GameEvents.OnHygieneChanged -= HandleHygieneChanged;

            GameEvents.OnTimeChanged -= HandleTimeChanged;
            GameEvents.OnTimePhaseChanged -= HandleTimePhaseChanged;
            GameEvents.OnWeatherChanged -= HandleWeatherChanged;
            GameEvents.OnDefenseCapChanged -= HandleDefenseCapChanged;
            GlobalWalletStore.OnGlobalSPChanged -= HandleSpChanged;

            if (_worldStatusView != null)
                _worldStatusView.OnPauseClicked -= HandlePauseClicked;
        }

        private void Start()
        {
            if (_pausePresenter == null)
                _pausePresenter = GetComponent<PausePresenter>();

            SyncInitialState();
        }

        private void SyncInitialState()
        {
            if (_playerSurvival != null && _playerSurvival.Model != null)
            {
                SurvivalStatsModel m = _playerSurvival.Model;
                HandleHealthChanged(m.CurrentHP, m.MaxHP);
                HandleHungerChanged(m.CurrentHunger, m.MaxStat);
                HandleThirstChanged(m.CurrentThirst, m.MaxStat);
                HandleTemperatureChanged(m.CurrentTemperature, m.MaxStat);
                HandleColdExposureChanged(_playerSurvival.IsNightColdExposed);
                HandleHygieneChanged(m.CurrentHygiene, m.MaxStat);
            }

            if (_timeManager != null)
            {
                _currentPhase = _timeManager.CurrentPhase;
                int hour = Mathf.FloorToInt(_timeManager.TimeInHours);
                int minute = Mathf.FloorToInt((_timeManager.TimeInHours - hour) * 60f);
                HandleTimeChanged(_timeManager.CurrentDay, hour, minute);
            }

            if (_weatherManager != null)
                _currentWeather = _weatherManager.CurrentWeather;

            RefreshWeatherDisplay();

            DefenseCapManager capMgr = _defenseCapManager != null ? _defenseCapManager : DefenseCapManager.Instance;
            if (capMgr != null && capMgr.Model != null)
                HandleDefenseCapChanged(capMgr.Model.UsedCap, capMgr.Model.MaxCap);

            HandleSpChanged(GlobalWalletStore.CurrentSP);
        }

        private void HandleHealthChanged(float current, float max) => _survivalView?.SetHealth(current, max);
        private void HandleHungerChanged(float current, float max) => _survivalView?.SetHunger(current, max);
        private void HandleThirstChanged(float current, float max) => _survivalView?.SetThirst(current, max);
        private void HandleTemperatureChanged(float current, float max) => _survivalView?.SetTemperature(current, max);
        private void HandleColdExposureChanged(bool isNightChilled) => _survivalView?.SetColdExposure(isNightChilled);
        private void HandleHygieneChanged(float current, float max) => _survivalView?.SetHygiene(current, max);

        private void HandleTimeChanged(int day, int hour, int minute) => _worldStatusView?.SetDayTime(day, hour, minute);
        private void HandleDefenseCapChanged(int used, int max) => _defenseCapView?.SetDefenseCap(used, max);
        private void HandleSpChanged(int sp) => _worldStatusView?.SetSpBalance(sp);

        private void HandleTimePhaseChanged(TimePhase phase)
        {
            _currentPhase = phase;
            RefreshWeatherDisplay();
        }

        private void HandleWeatherChanged(WeatherState weather)
        {
            _currentWeather = weather;
            RefreshWeatherDisplay();
        }

        private void RefreshWeatherDisplay()
        {
            if (_worldStatusView == null) return;

            if (_currentWeather == WeatherState.Rain)
            {
                _worldStatusView.SetWeather(_rainLabel, _rainWeatherColor);
                return;
            }

            switch (_currentPhase)
            {
                case TimePhase.Dawn:
                    _worldStatusView.SetWeather(_dawnLabel, _dawnColor);
                    break;
                case TimePhase.Day:
                    _worldStatusView.SetWeather(_dayLabel, _clearWeatherColor);
                    break;
                case TimePhase.Dusk:
                    _worldStatusView.SetWeather(_duskLabel, _duskColor);
                    break;
                case TimePhase.Night:
                    _worldStatusView.SetWeather(_nightFogLabel, _nightFogColor);
                    break;
            }
        }

        private void HandlePauseClicked()
        {
            if (_pausePresenter == null) return;
            if (_pausePresenter.IsPaused) _pausePresenter.ResumeGame();
            else _pausePresenter.PauseGame();
        }
    }
}