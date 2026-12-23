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
        [SerializeField] private int _currentDuskStage; // 0 = ngoài Hoàng hôn, 1/2/3 = 3 bậc Hoàng hôn

        private float _timeInHours;
        private int _lastBroadcastMinute = -1;

        public int CurrentDay => _currentDay;
        public float TimeInHours => _timeInHours;
        public TimePhase CurrentPhase => _currentPhase;
        public int CurrentDuskStage => _currentDuskStage;

        private void Awake()
        {
            // Khởi đầu Ngày 1 đúng mốc Bình minh 05:00 trong WorldConfigSO (FS-06)
            _timeInHours = _worldConfig != null ? _worldConfig.dawnHour : 5f;
            _currentPhase = TimePhase.Dawn;
            _currentDuskStage = 0;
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

            // Chỉ mốc 05:00 sáng mới tăng Ngày và Auto-save (qua 00:00 không tăng ngày)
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
            float day = _worldConfig != null ? _worldConfig.dayHour : 6f;
            float dusk1 = _worldConfig != null ? _worldConfig.duskHour : 17.5f;
            float dusk2 = _worldConfig != null ? _worldConfig.duskStage2Hour : 18.5f;
            float dusk3 = _worldConfig != null ? _worldConfig.duskStage3Hour : 20f;
            float night = _worldConfig != null ? _worldConfig.nightHour : 22f;

            TimePhase nextPhase;
            int nextDuskStage = 0;

            if (_timeInHours >= dawn && _timeInHours < day)
            {
                nextPhase = TimePhase.Dawn;
            }
            else if (_timeInHours >= day && _timeInHours < dusk1)
            {
                nextPhase = TimePhase.Day;
            }
            else if (_timeInHours >= dusk1 && _timeInHours < night)
            {
                nextPhase = TimePhase.Dusk;
                if (_timeInHours >= dusk3) nextDuskStage = 3;
                else if (_timeInHours >= dusk2) nextDuskStage = 2;
                else nextDuskStage = 1;
            }
            else
            {
                nextPhase = TimePhase.Night;
            }

            bool phaseChanged = forceBroadcast || nextPhase != _currentPhase;
            bool duskStageChanged = forceBroadcast || nextDuskStage != _currentDuskStage;

            // Cập nhật biến trạng thái TRƯỚC khi phát event để listener đọc CurrentDuskStage khớp ngay
            _currentPhase = nextPhase;
            _currentDuskStage = nextDuskStage;

            if (phaseChanged)
            {
                GameEvents.RaiseTimePhaseChanged(_currentPhase);
                Debug.Log($"[Time] Chuyển pha: {_currentPhase} ({_currentHour:00}:{_currentMinute:00})");
            }

            if (duskStageChanged)
            {
                GameEvents.RaiseDuskStageChanged(_currentDuskStage);
                if (_currentDuskStage > 0)
                    Debug.Log($"[Time] Hoàng hôn Bậc {_currentDuskStage}/3 ({_currentHour:00}:{_currentMinute:00})");
            }
        }

        private void BroadcastClock()
        {
            GameEvents.RaiseTimeChanged(_currentDay, _currentHour, _currentMinute);
        }

        // --- Nút test nhanh trong Inspector (đọc mốc từ WorldConfigSO) ---
        [ContextMenu("Test 12.4b: Nhảy tới Hoàng hôn Bậc 1 (17:30)")]
        private void JumpToDusk1() => SetTime(_worldConfig != null ? _worldConfig.duskHour : 17.5f);

        [ContextMenu("Test 12.4b: Nhảy tới Hoàng hôn Bậc 2 (18:30)")]
        private void JumpToDusk2() => SetTime(_worldConfig != null ? _worldConfig.duskStage2Hour : 18.5f);

        [ContextMenu("Test 12.4b: Nhảy tới Hoàng hôn Bậc 3 (20:00)")]
        private void JumpToDusk3() => SetTime(_worldConfig != null ? _worldConfig.duskStage3Hour : 20f);

        [ContextMenu("Test 12.4b: Nhảy tới Ban đêm (22:00)")]
        private void JumpToNight() => SetTime(_worldConfig != null ? _worldConfig.nightHour : 22f);

        [ContextMenu("Test 12.4b: Nhảy tới Trước Đợt 2 (00:25)")]
        private void JumpBeforeWave2() => SetTime(25f / 60f);

        [ContextMenu("Test 12.4b: Nhảy tới Trước Đợt 3 (02:55)")]
        private void JumpBeforeWave3() => SetTime(2f + 55f / 60f);

        [ContextMenu("Test 12.4b: Nhảy tới Trước Bình minh (04:58)")]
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