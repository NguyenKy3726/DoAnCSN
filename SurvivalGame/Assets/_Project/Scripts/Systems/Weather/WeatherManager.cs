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

        private void Awake()
        {
            _daysUntilNextRain = Random.Range(4, 6); // 4 đến 5 ngày mưa 1 lần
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
                _daysUntilNextRain = Random.Range(4, 6);
            }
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