using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;

namespace SurvivalGame.Systems.Weather
{
    public class WeatherManager : MonoBehaviour
    {
        [SerializeField] private WorldConfigSO _worldConfig;

        [Header("Theo dõi trực tiếp (Chỉ đọc)")]
        [SerializeField] private WeatherState _currentWeather = WeatherState.Clear;
        [SerializeField] private int _daysUntilNextRain = 4;
        [SerializeField] private float _rainTimer;
        public WeatherState CurrentWeather => _currentWeather;
        public int DaysUntilNextRain => _daysUntilNextRain;
        public float RemainingRainTime => _rainTimer;

        public void RestoreState(WeatherState weather, int daysUntilNextRain, float remainingRainSeconds)
        {
            _currentWeather = weather;
            _daysUntilNextRain = Mathf.Max(1, daysUntilNextRain);
            _rainTimer = weather == WeatherState.Rain ? Mathf.Max(0.5f, remainingRainSeconds) : 0f;
            GameEvents.RaiseWeatherChanged(_currentWeather);
        }
        private void Awake()
        {
            ResetRainCountdown();
        }

        private void OnEnable()
        {
            GameEvents.OnDawnReached += HandleDawnReached;
        }

        private void OnDisable()
        {
            GameEvents.OnDawnReached -= HandleDawnReached;
        }

        private void Update()
        {
            if (_currentWeather != WeatherState.Rain) return;

            _rainTimer -= UnityEngine.Time.deltaTime;
            if (_rainTimer <= 0f)
            {
                EndRain();
            }
        }

        private void HandleDawnReached(int newDay)
        {
            _daysUntilNextRain--;
            if (_daysUntilNextRain <= 0 && _currentWeather == WeatherState.Clear)
            {
                float duration = _worldConfig != null ? _worldConfig.rainDurationSeconds : 60f;
                StartRain(duration);
                ResetRainCountdown();
            }
        }

        private void ResetRainCountdown()
        {
            int minDays = _worldConfig != null ? Mathf.Max(1, _worldConfig.minDaysBetweenRain) : 4;
            int maxDays = _worldConfig != null ? Mathf.Max(minDays, _worldConfig.maxDaysBetweenRain) : 5;
            _daysUntilNextRain = Random.Range(minDays, maxDays + 1);
        }

        public void StartRain(float durationSeconds)
        {
            _currentWeather = WeatherState.Rain;
            _rainTimer = durationSeconds;
            GameEvents.RaiseWeatherChanged(WeatherState.Rain);
            Debug.Log($"[Weather] Bắt đầu mưa trong {durationSeconds}s!");
        }

        private void EndRain()
        {
            _currentWeather = WeatherState.Clear;
            GameEvents.RaiseWeatherChanged(WeatherState.Clear);
            GameEvents.RaiseRainEnded();
            Debug.Log("[Weather] Tạnh mưa! Đã phát sự kiện hồi hồ nước & mọc lại tài nguyên.");
        }

        [ContextMenu("Test: Kích hoạt Mưa nhanh (3 giây)")]
        private void TestShortRain() => StartRain(3f);
    }
}