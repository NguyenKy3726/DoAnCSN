using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng View hiển thị cụm 5 chỉ số sinh tồn giữa cạnh trên + viền sương giá 4 góc màn hình (D-17 / AC-019).
    /// </summary>
    public class SurvivalHudView : MonoBehaviour
    {
        [Serializable]
        public struct StatMeterUI
        {
            public Image fillImage;
            public Image warningRing;
            public TMP_Text valueText;
        }

        [Header("Bán nguyệt HP ở giữa cạnh trên")]
        [SerializeField] private StatMeterUI _hpMeter;

        [Header("4 Vòng tròn chỉ số sinh tồn xếp hình chữ V")]
        [SerializeField] private StatMeterUI _temperatureMeter;
        [SerializeField] private StatMeterUI _hungerMeter;
        [SerializeField] private StatMeterUI _thirstMeter;
        [SerializeField] private StatMeterUI _hygieneMeter;

        [Header("Hiệu ứng viền sương giá HUD (Lạnh ngoài vùng lửa / Nhiệt thấp)")]
        [SerializeField] private Image _frostOverlayImage;
        [SerializeField] private Color _frostNightColor = new Color(0.68f, 0.88f, 1f, 1f);
        [SerializeField] private Color _frostCriticalColor = new Color(0.46f, 0.78f, 1f, 1f);
        [Range(0f, 1f)][SerializeField] private float _frostNightAlpha = 0.36f;
        [Range(0f, 1f)][SerializeField] private float _frostMaxAlpha = 0.78f;
        [Range(0.05f, 0.5f)][SerializeField] private float _frostLowTempRatio = 0.30f;
        [Min(0.5f)][SerializeField] private float _frostFadeSpeed = 2.2f;

        [Header("Màu viền thường & nhấp nháy cảnh báo")]
        [SerializeField] private Color _normalRingColor = Color.white;
        [SerializeField] private Color _dangerRingColor = new Color(1f, 0.22f, 0.22f, 1f);

        private bool _tempCritical;
        private bool _hungerCritical;
        private bool _thirstCritical;
        private bool _hygieneCritical;

        private bool _isNightChilled;
        private float _currentTempRatio = 1f;
        private float _currentFrostAlpha;
        private float _lastKnownHp = -1f;
        private float _hpHurtBlinkTimer;

        private void Awake()
        {
            if (_frostOverlayImage != null)
            {
                _frostOverlayImage.raycastTarget = false;
                Color c = _frostNightColor;
                c.a = 0f;
                _frostOverlayImage.color = c;
                _frostOverlayImage.enabled = false;
            }
        }

        private void Update()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
            Color blinkColor = Color.Lerp(_normalRingColor, _dangerRingColor, pulse);

            ApplyRingBlink(_temperatureMeter, _tempCritical, blinkColor);
            ApplyRingBlink(_hungerMeter, _hungerCritical, blinkColor);
            ApplyRingBlink(_thirstMeter, _thirstCritical, blinkColor);
            ApplyRingBlink(_hygieneMeter, _hygieneCritical, blinkColor);

            if (_hpHurtBlinkTimer > 0f)
            {
                _hpHurtBlinkTimer = Mathf.Max(0f, _hpHurtBlinkTimer - Time.unscaledDeltaTime);
                float t = Mathf.Clamp01(_hpHurtBlinkTimer / 0.28f);
                if (_hpMeter.warningRing != null)
                    _hpMeter.warningRing.color = Color.Lerp(_normalRingColor, _dangerRingColor, t);
                if (_hpMeter.valueText != null)
                    _hpMeter.valueText.color = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.35f, 1f), t);
            }

            UpdateFrostOverlay(pulse);
        }

        public void SetHealth(float current, float max)
        {
            if (_lastKnownHp > 0f && current < _lastKnownHp - 0.1f)
            {
                _hpHurtBlinkTimer = 0.28f;
            }
            _lastKnownHp = current;

            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (_hpMeter.fillImage != null) _hpMeter.fillImage.fillAmount = ratio;
            if (_hpMeter.valueText != null) _hpMeter.valueText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }

        public void SetTemperature(float current, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            _currentTempRatio = ratio;
            if (_temperatureMeter.fillImage != null) _temperatureMeter.fillImage.fillAmount = ratio;
            _tempCritical = ratio <= 0.15f;
            if (!_tempCritical && _temperatureMeter.warningRing != null)
                _temperatureMeter.warningRing.color = _normalRingColor;
        }

        public void SetColdExposure(bool isNightChilled)
        {
            _isNightChilled = isNightChilled;
        }

        public void SetHunger(float current, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (_hungerMeter.fillImage != null) _hungerMeter.fillImage.fillAmount = ratio;
            _hungerCritical = ratio <= 0.15f;
            if (!_hungerCritical && _hungerMeter.warningRing != null)
                _hungerMeter.warningRing.color = _normalRingColor;
        }

        public void SetThirst(float current, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (_thirstMeter.fillImage != null) _thirstMeter.fillImage.fillAmount = ratio;
            _thirstCritical = ratio <= 0.15f;
            if (!_thirstCritical && _thirstMeter.warningRing != null)
                _thirstMeter.warningRing.color = _normalRingColor;
        }

        /// <summary>
        /// Vệ sinh chạy từ 0 -> 150 (đầy lên dần, báo đỏ khi >= 85% / chạm 150).
        /// </summary>
        public void SetHygiene(float current, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (_hygieneMeter.fillImage != null) _hygieneMeter.fillImage.fillAmount = ratio;
            _hygieneCritical = ratio >= 0.85f;
            if (!_hygieneCritical && _hygieneMeter.warningRing != null)
                _hygieneMeter.warningRing.color = _normalRingColor;
        }

        private void UpdateFrostOverlay(float pulse)
        {
            if (_frostOverlayImage == null) return;

            float targetAlpha = _isNightChilled ? _frostNightAlpha : 0f;

            if (_currentTempRatio <= _frostLowTempRatio)
            {
                float coldSeverity = 1f - (_currentTempRatio / Mathf.Max(0.01f, _frostLowTempRatio));
                float lowTempAlpha = Mathf.Lerp(_frostNightAlpha, _frostMaxAlpha, coldSeverity);
                if (_tempCritical)
                    lowTempAlpha = Mathf.Lerp(lowTempAlpha * 0.82f, _frostMaxAlpha, pulse);

                targetAlpha = Mathf.Max(targetAlpha, lowTempAlpha);
            }

            _currentFrostAlpha = Mathf.MoveTowards(_currentFrostAlpha, targetAlpha, Time.unscaledDeltaTime * _frostFadeSpeed);

            if (_currentFrostAlpha <= 0.005f)
            {
                _frostOverlayImage.enabled = false;
                return;
            }

            _frostOverlayImage.enabled = true;
            Color targetColor = _currentTempRatio <= _frostLowTempRatio
                ? Color.Lerp(_frostNightColor, _frostCriticalColor, 1f - (_currentTempRatio / Mathf.Max(0.01f, _frostLowTempRatio)))
                : _frostNightColor;

            targetColor.a = _currentFrostAlpha;
            _frostOverlayImage.color = targetColor;
        }

        private static void ApplyRingBlink(StatMeterUI meter, bool isCritical, Color blinkColor)
        {
            if (isCritical && meter.warningRing != null)
                meter.warningRing.color = blinkColor;
        }
    }
}