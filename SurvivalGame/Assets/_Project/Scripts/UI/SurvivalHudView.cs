using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng View hiển thị 5 thanh chỉ số Sinh tồn (HP, Đói, Khát, Nhiệt độ, Vệ sinh).
    /// </summary>
    public class SurvivalHudView : MonoBehaviour
    {
        [Serializable]
        public struct StatBarUI
        {
            public Image fillImage;
            public TMP_Text valueText;
        }

        [Header("5 Thanh chỉ số Sinh tồn")]
        [SerializeField] private StatBarUI _hpBar;
        [SerializeField] private StatBarUI _hungerBar;
        [SerializeField] private StatBarUI _thirstBar;
        [SerializeField] private StatBarUI _temperatureBar;
        [SerializeField] private StatBarUI _hygieneBar;

        public void SetHealth(float current, float max) => UpdateBar(_hpBar, "HP", current, max);
        public void SetHunger(float current, float max) => UpdateBar(_hungerBar, "Đói", current, max);
        public void SetThirst(float current, float max) => UpdateBar(_thirstBar, "Khát", current, max);
        public void SetTemperature(float current, float max) => UpdateBar(_temperatureBar, "Nhiệt", current, max);
        public void SetHygiene(float current, float max) => UpdateBar(_hygieneBar, "Vệ sinh", current, max);

        private static void UpdateBar(StatBarUI bar, string label, float current, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;

            if (bar.fillImage != null)
                bar.fillImage.fillAmount = ratio;

            if (bar.valueText != null)
                bar.valueText.text = $"{label}: {Mathf.CeilToInt(current)}/{Mathf.CeilToInt(max)}";
        }
    }
}