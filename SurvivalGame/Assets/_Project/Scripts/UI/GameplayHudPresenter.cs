using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Gameplay.Survival;
using SurvivalGame.Systems.Defense;
using SurvivalGame.Systems.Time;
using SurvivalGame.Systems.Weather;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng Presenter cho HUD chính: lắng nghe GameEvents và đẩy dữ liệu đã định dạng sang các View.
    /// </summary>
    public class GameplayHudPresenter : MonoBehaviour
    {
        [Header("Các View HUD (Tầng hiển thị)")]
        [SerializeField] private SurvivalHudView _survivalView;
        [SerializeField] private WorldStatusHudView _worldStatusView;
        [SerializeField] private DefenseCapView _defenseCapView;

        [Header("Tham chiếu đồng bộ giá trị khởi đầu (Frame đầu tiên)")]
        [SerializeField] private PlayerSurvivalController _playerSurvival;
        [SerializeField] private TimeManager _timeManager;
        [SerializeField] private WeatherManager _weatherManager;
        [SerializeField] private DefenseCapManager _defenseCapManager;

        [Header("Màu hiển thị Pha & Thời tiết")]
        [SerializeField] private Color _dawnColor = new Color(1f, 0.78f, 0.45f);
        [SerializeField] private Color _dayColor = new Color(1f, 0.96f, 0.65f);
        [SerializeField] private Color _duskColor = new Color(1f, 0.55f, 0.35f);
        [SerializeField] private Color _nightColor = new Color(0.6f, 0.75f, 1f);
        [SerializeField] private Color _clearWeatherColor = Color.white;
        [SerializeField] private Color _rainWeatherColor = new Color(0.55f, 0.85f, 1f);

        private void OnEnable()
        {
            GameEvents.OnHealthChanged += HandleHealthChanged;
            GameEvents.OnHungerChanged += HandleHungerChanged;
            GameEvents.OnThirstChanged += HandleThirstChanged;
            GameEvents.OnTemperatureChanged += HandleTemperatureChanged;
            GameEvents.OnHygieneChanged += HandleHygieneChanged;

            GameEvents.OnTimeChanged += HandleTimeChanged;
            GameEvents.OnTimePhaseChanged += HandleTimePhaseChanged;
            GameEvents.OnWeatherChanged += HandleWeatherChanged;
            GameEvents.OnDefenseCapChanged += HandleDefenseCapChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnHealthChanged -= HandleHealthChanged;
            GameEvents.OnHungerChanged -= HandleHungerChanged;
            GameEvents.OnThirstChanged -= HandleThirstChanged;
            GameEvents.OnTemperatureChanged -= HandleTemperatureChanged;
            GameEvents.OnHygieneChanged -= HandleHygieneChanged;

            GameEvents.OnTimeChanged -= HandleTimeChanged;
            GameEvents.OnTimePhaseChanged -= HandleTimePhaseChanged;
            GameEvents.OnWeatherChanged -= HandleWeatherChanged;
            GameEvents.OnDefenseCapChanged -= HandleDefenseCapChanged;
        }

        private void Start()
        {
            SyncInitialState();
        }

        private void SyncInitialState()
        {
            if (_playerSurvival != null && _playerSurvival.Model != null)
            {
                SurvivalStatsModel m = _playerSurvival.Model;
                HandleHealthChanged(m.CurrentHP, m.MaxStat);
                HandleHungerChanged(m.CurrentHunger, m.MaxStat);
                HandleThirstChanged(m.CurrentThirst, m.MaxStat);
                HandleTemperatureChanged(m.CurrentTemperature, m.MaxStat);
                HandleHygieneChanged(m.CurrentHygiene, m.MaxStat);
            }

            if (_timeManager != null)
            {
                int hour = Mathf.FloorToInt(_timeManager.TimeInHours);
                int minute = Mathf.FloorToInt((_timeManager.TimeInHours - hour) * 60f);
                HandleTimeChanged(_timeManager.CurrentDay, hour, minute);
                HandleTimePhaseChanged(_timeManager.CurrentPhase);
            }

            if (_weatherManager != null)
            {
                HandleWeatherChanged(_weatherManager.CurrentWeather);
            }

            DefenseCapManager capMgr = _defenseCapManager != null ? _defenseCapManager : DefenseCapManager.Instance;
            if (capMgr != null && capMgr.Model != null)
            {
                HandleDefenseCapChanged(capMgr.Model.UsedCap, capMgr.Model.MaxCap);
            }
        }

        private void HandleHealthChanged(float current, float max) => _survivalView?.SetHealth(current, max);
        private void HandleHungerChanged(float current, float max) => _survivalView?.SetHunger(current, max);
        private void HandleThirstChanged(float current, float max) => _survivalView?.SetThirst(current, max);
        private void HandleTemperatureChanged(float current, float max) => _survivalView?.SetTemperature(current, max);
        private void HandleHygieneChanged(float current, float max) => _survivalView?.SetHygiene(current, max);

        private void HandleTimeChanged(int day, int hour, int minute) => _worldStatusView?.SetDayTime(day, hour, minute);

        private void HandleTimePhaseChanged(TimePhase phase)
        {
            if (_worldStatusView == null) return;

            switch (phase)
            {
                case TimePhase.Dawn:
                    _worldStatusView.SetPhase("Pha: Bình minh", _dawnColor);
                    break;
                case TimePhase.Day:
                    _worldStatusView.SetPhase("Pha: Ban ngày", _dayColor);
                    break;
                case TimePhase.Dusk:
                    _worldStatusView.SetPhase("Pha: Hoàng hôn", _duskColor);
                    break;
                case TimePhase.Night:
                    _worldStatusView.SetPhase("Pha: Ban đêm", _nightColor);
                    break;
            }
        }

        private void HandleWeatherChanged(WeatherState weather)
        {
            if (_worldStatusView == null) return;

            if (weather == WeatherState.Rain)
                _worldStatusView.SetWeather("Thời tiết: Đang mưa", _rainWeatherColor);
            else
                _worldStatusView.SetWeather("Thời tiết: Quang đãng", _clearWeatherColor);
        }

        private void HandleDefenseCapChanged(int used, int max) => _defenseCapView?.SetDefenseCap(used, max);
    }
}