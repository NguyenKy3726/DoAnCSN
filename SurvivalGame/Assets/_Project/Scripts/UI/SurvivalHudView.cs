using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng View hiển thị cụm 5 chỉ số sinh tồn giữa cạnh trên (phong cách Ảnh 2 & 4):
    /// - Bán nguyệt đỏ lớn ở giữa: HP (150 / 150)
    /// - 4 vòng tròn chữ V đối xứng: Nhiệt độ (Trái ngoài), Đói (Trái trong), Khát (Phải trong), Vệ sinh 0->150 (Phải ngoài).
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

        [Header("Màu viền thường & nhấp nháy cảnh báo")]
        [SerializeField] private Color _normalRingColor = Color.white;
        [SerializeField] private Color _dangerRingColor = new Color(1f, 0.22f, 0.22f, 1f);

        private bool _tempCritical;
        private bool _hungerCritical;
        private bool _thirstCritical;
        private bool _hygieneCritical;

        private void Update()
        {
            // Nhấp nháy viền đỏ ở tốc độ mượt cho các chỉ số đang chạm ngưỡng nguy hiểm
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
            Color blinkColor = Color.Lerp(_normalRingColor, _dangerRingColor, pulse);

            ApplyRingBlink(_temperatureMeter, _tempCritical, blinkColor);
            ApplyRingBlink(_hungerMeter, _hungerCritical, blinkColor);
            ApplyRingBlink(_thirstMeter, _thirstCritical, blinkColor);
            ApplyRingBlink(_hygieneMeter, _hygieneCritical, blinkColor);
        }

        public void SetHealth(float current, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (_hpMeter.fillImage != null) _hpMeter.fillImage.fillAmount = ratio;
            if (_hpMeter.valueText != null) _hpMeter.valueText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }

        public void SetTemperature(float current, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (_temperatureMeter.fillImage != null) _temperatureMeter.fillImage.fillAmount = ratio;
            _tempCritical = ratio <= 0.15f;
            if (!_tempCritical && _temperatureMeter.warningRing != null)
                _temperatureMeter.warningRing.color = _normalRingColor;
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

        private static void ApplyRingBlink(StatMeterUI meter, bool isCritical, Color blinkColor)
        {
            if (isCritical && meter.warningRing != null)
                meter.warningRing.color = blinkColor;
        }
    }
}
