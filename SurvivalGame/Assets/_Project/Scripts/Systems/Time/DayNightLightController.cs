using UnityEngine;
using UnityEngine.Rendering.Universal;
using SurvivalGame.Core;

namespace SurvivalGame.Systems.Time
{
    /// <summary>
    /// Thuần điều khiển ánh sáng 2D theo 4 pha Ngày/Đêm (URP Global Light 2D & đèn ban đêm của Player).
    /// Lắng nghe GameEvents.OnTimePhaseChanged, không phụ thuộc vào logic sinh tồn hay UI.
    /// </summary>
    public class DayNightLightController : MonoBehaviour
    {
        [Header("Tham chiếu Ánh sáng")]
        [SerializeField] private Light2D _globalLight;
        [SerializeField] private Light2D _playerNightLight;
        [SerializeField] private float _transitionSpeed = 1.5f;

        [Header("Màu & Độ sáng 4 Pha")]
        [SerializeField] private Color _dawnColor = new Color(1f, 0.85f, 0.72f);
        [SerializeField] private float _dawnIntensity = 0.75f;

        [SerializeField] private Color _dayColor = Color.white;
        [SerializeField] private float _dayIntensity = 1f;

        [SerializeField] private Color _duskColor = new Color(1f, 0.62f, 0.42f);
        [SerializeField] private float _duskIntensity = 0.6f;

        [SerializeField] private Color _nightColor = new Color(0.22f, 0.28f, 0.55f);
        [SerializeField] private float _nightIntensity = 0.18f;

        private Color _targetColor = Color.white;
        private float _targetIntensity = 1f;

        private void OnEnable()
        {
            GameEvents.OnTimePhaseChanged += HandlePhaseChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnTimePhaseChanged -= HandlePhaseChanged;
        }

        private void Update()
        {
            if (_globalLight == null) return;
            _globalLight.color = Color.Lerp(_globalLight.color, _targetColor, UnityEngine.Time.deltaTime * _transitionSpeed);
            _globalLight.intensity = Mathf.Lerp(_globalLight.intensity, _targetIntensity, UnityEngine.Time.deltaTime * _transitionSpeed);
        }

        private void HandlePhaseChanged(TimePhase phase)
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
                    _targetColor = _duskColor;
                    _targetIntensity = _duskIntensity;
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