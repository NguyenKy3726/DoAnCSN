using UnityEngine;
using UnityEngine.Rendering.Universal;
using SurvivalGame.Core;

namespace SurvivalGame.Systems.Time
{
    /// <summary>
    /// Điều khiển ánh sáng 2D theo 4 pha Ngày/Đêm + 3 bậc đổi màu Hoàng hôn (D-15).
    /// Lắng nghe GameEvents, không phụ thuộc UI hay logic sinh tồn.
    /// </summary>
    public class DayNightLightController : MonoBehaviour
    {
        [Header("Tham chiếu Ánh sáng & Thời gian")]
        [SerializeField] private Light2D _globalLight;
        [SerializeField] private Light2D _playerNightLight;
        [SerializeField] private TimeManager _timeManager;
        [SerializeField] private float _transitionSpeed = 1.5f;

        [Header("Bình minh (05:00 - 06:00) & Ban ngày (06:00 - 17:30)")]
        [SerializeField] private Color _dawnColor = new Color(1f, 0.86f, 0.72f);
        [SerializeField] private float _dawnIntensity = 0.80f;

        [SerializeField] private Color _dayColor = Color.white;
        [SerializeField] private float _dayIntensity = 1f;

        [Header("Hoàng hôn 3 bậc (17:30 / 18:30 / 20:00)")]
        [SerializeField] private Color _duskStage1Color = new Color(1f, 0.82f, 0.50f);    // Vàng ấm
        [SerializeField] private float _duskStage1Intensity = 0.78f;

        [SerializeField] private Color _duskStage2Color = new Color(0.95f, 0.52f, 0.32f); // Cam sẫm / chạng vạng
        [SerializeField] private float _duskStage2Intensity = 0.58f;

        [SerializeField] private Color _duskStage3Color = new Color(0.38f, 0.36f, 0.64f); // Tím xanh sẫm
        [SerializeField] private float _duskStage3Intensity = 0.46f;

        [Header("Ban đêm tối hẳn (22:00 - 05:00)")]
        [SerializeField] private Color _nightColor = new Color(0.22f, 0.28f, 0.55f);
        [SerializeField] private float _nightIntensity = 0.42f;

        private Color _targetColor = Color.white;
        private float _targetIntensity = 1f;
        private TimePhase _currentPhase = TimePhase.Dawn;

        private void Awake()
        {
            if (_timeManager == null)
                _timeManager = FindFirstObjectByType<TimeManager>();
        }

        private void OnEnable()
        {
            GameEvents.OnTimePhaseChanged += HandlePhaseChanged;
            GameEvents.OnDuskStageChanged += HandleDuskStageChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnTimePhaseChanged -= HandlePhaseChanged;
            GameEvents.OnDuskStageChanged -= HandleDuskStageChanged;
        }

        private void Start()
        {
            if (_timeManager != null)
            {
                _currentPhase = _timeManager.CurrentPhase;
                ApplyTargetForState(_currentPhase, _timeManager.CurrentDuskStage);

                if (_globalLight != null)
                {
                    _globalLight.color = _targetColor;
                    _globalLight.intensity = _targetIntensity;
                }
            }
        }

        private void Update()
        {
            if (_globalLight == null) return;
            float step = UnityEngine.Time.deltaTime * _transitionSpeed;
            _globalLight.color = Color.Lerp(_globalLight.color, _targetColor, step);
            _globalLight.intensity = Mathf.Lerp(_globalLight.intensity, _targetIntensity, step);
        }

        private void HandlePhaseChanged(TimePhase phase)
        {
            _currentPhase = phase;
            int duskStage = (phase == TimePhase.Dusk && _timeManager != null)
                ? Mathf.Max(1, _timeManager.CurrentDuskStage)
                : 0;

            ApplyTargetForState(phase, duskStage);
        }

        private void HandleDuskStageChanged(int stage)
        {
            if (_currentPhase != TimePhase.Dusk || stage <= 0) return;
            ApplyTargetForState(TimePhase.Dusk, stage);
        }

        private void ApplyTargetForState(TimePhase phase, int duskStage)
        {
            switch (phase)
            {
                case TimePhase.Dawn:
                    _targetColor = _dawnColor;
                    _targetIntensity = _dawnIntensity;
                    break;
                case TimePhase.Day:
                    _targetColor = _dayColor;
                    _targetIntensity = _dayIntensity;
                    break;
                case TimePhase.Dusk:
                    if (duskStage >= 3)
                    {
                        _targetColor = _duskStage3Color;
                        _targetIntensity = _duskStage3Intensity;
                    }
                    else if (duskStage == 2)
                    {
                        _targetColor = _duskStage2Color;
                        _targetIntensity = _duskStage2Intensity;
                    }
                    else
                    {
                        _targetColor = _duskStage1Color;
                        _targetIntensity = _duskStage1Intensity;
                    }
                    break;
                case TimePhase.Night:
                    _targetColor = _nightColor;
                    _targetIntensity = _nightIntensity;
                    break;
            }

            if (_playerNightLight != null)
                _playerNightLight.enabled = (phase == TimePhase.Night);
        }
    }
}