using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;

namespace SurvivalGame.Systems.Time
{
    public class TimeManager : MonoBehaviour
    {
        [Header("Cấu hình dữ liệu")]
        [SerializeField] private WorldConfigSO _worldConfig;

        [Header("Theo dõi trực tiếp (Chỉ đọc)")]
        [SerializeField] private int _currentDay = 1;
        [SerializeField] private int _currentHour = 5;
        [SerializeField] private int _currentMinute;
        [SerializeField] private TimePhase _currentPhase = TimePhase.Dawn;


        private float _timeInHours;
        private int _lastBroadcastMinute = -1;

        public int CurrentDay => _currentDay;
        public float TimeInHours => _timeInHours;
        public TimePhase CurrentPhase => _currentPhase;

        private void Awake()
        {
            // Khởi đầu Ngày 1 đúng mốc Bình minh 05:00 trong WorldConfigSO (FS-06)
            _timeInHours = _worldConfig != null ? _worldConfig.dawnHour : 5f;
            _currentPhase = TimePhase.Dawn;
            SyncClockFields();
        }


        private void Start()
        {
            UpdatePhase(forceBroadcast: true);
            BroadcastClock();
        }

        private void Update()
        {
            float scale = _worldConfig != null ? _worldConfig.timeScale : 120f;
            float prevHour = _timeInHours;

            // Cộng thời gian game (đổi giây thực -> giờ game)
            _timeInHours += (UnityEngine.Time.deltaTime * scale) / 3600f;

            if (_timeInHours >= 24f)
            {
                _timeInHours -= 24f;
            }

            // Kiểm tra vừa đi qua mốc Bình minh
            float dawnHour = _worldConfig != null ? _worldConfig.dawnHour : 5f;
            if (prevHour < dawnHour && _timeInHours >= dawnHour)
            {
                _currentDay++;
                GameEvents.RaiseDawnReached(_currentDay);
                Debug.Log($"[Time] Bình minh {dawnHour:00}:00 — Sang Ngày {_currentDay}!");
            }

            SyncClockFields();

            if (_currentMinute != _lastBroadcastMinute)
            {
                _lastBroadcastMinute = _currentMinute;
                BroadcastClock();
            }

            UpdatePhase(forceBroadcast: false);
        }

        private void SyncClockFields()
        {
            _currentHour = Mathf.FloorToInt(_timeInHours);
            _currentMinute = Mathf.FloorToInt((_timeInHours - _currentHour) * 60f);
        }

        private void UpdatePhase(bool forceBroadcast)
        {
            float dawn = _worldConfig != null ? _worldConfig.dawnHour : 5f;
            float day = _worldConfig != null ? _worldConfig.dayHour : 7f;
            float dusk = _worldConfig != null ? _worldConfig.duskHour : 17.5f;
            float night = _worldConfig != null ? _worldConfig.nightHour : 20f;

            TimePhase nextPhase;
            if (_timeInHours >= dawn && _timeInHours < day) nextPhase = TimePhase.Dawn;
            else if (_timeInHours >= day && _timeInHours < dusk) nextPhase = TimePhase.Day;
            else if (_timeInHours >= dusk && _timeInHours < night) nextPhase = TimePhase.Dusk;
            else nextPhase = TimePhase.Night;

            if (forceBroadcast || nextPhase != _currentPhase)
            {
                _currentPhase = nextPhase;
                GameEvents.RaiseTimePhaseChanged(_currentPhase);
                Debug.Log($"[Time] Chuyển pha: {_currentPhase} ({_currentHour:00}:{_currentMinute:00})");
            }
        }

        private void BroadcastClock()
        {
            GameEvents.RaiseTimeChanged(_currentDay, _currentHour, _currentMinute);
        }

        // --- Nút test nhanh trong Inspector (đọc mốc từ WorldConfigSO) ---
        [ContextMenu("Test: Nhảy tới Hoàng hôn")]
        private void JumpToDusk() => SetTime(_worldConfig != null ? _worldConfig.duskHour : 17.5f);

        [ContextMenu("Test: Nhảy tới Ban đêm")]
        private void JumpToNight() => SetTime(_worldConfig != null ? _worldConfig.nightHour : 20f);

        [ContextMenu("Test: Nhảy tới Trước Bình minh (2 phút)")]
        private void JumpToBeforeDawn() => SetTime((_worldConfig != null ? _worldConfig.dawnHour : 5f) - (2f / 60f));

        public void SetTime(float hour)
        {
            _timeInHours = Mathf.Repeat(hour, 24f);
            SyncClockFields();
            _lastBroadcastMinute = _currentMinute;
            BroadcastClock();
            UpdatePhase(forceBroadcast: true);
        }
        public void RestoreState(int day, float timeInHours)
        {
            _currentDay = Mathf.Max(1, day);
            _timeInHours = Mathf.Repeat(timeInHours, 24f);
            SyncClockFields();
            _lastBroadcastMinute = _currentMinute;
            BroadcastClock();
            UpdatePhase(forceBroadcast: true);
        }
    }
}