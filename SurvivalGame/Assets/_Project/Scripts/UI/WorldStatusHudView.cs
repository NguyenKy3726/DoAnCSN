using TMPro;
using UnityEngine;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng View hiển thị Ngày, Giờ, Pha (Bình minh/Ngày/Hoàng hôn/Đêm) và Thời tiết.
    /// </summary>
    public class WorldStatusHudView : MonoBehaviour
    {
        [Header("Thành phần UI Đồng hồ & Thời tiết")]
        [SerializeField] private TMP_Text _dayTimeText;
        [SerializeField] private TMP_Text _phaseText;
        [SerializeField] private TMP_Text _weatherText;

        public void SetDayTime(int day, int hour, int minute)
        {
            if (_dayTimeText != null)
                _dayTimeText.text = $"Ngày {day} | {hour:00}:{minute:00}";
        }

        public void SetPhase(string phaseLabel, Color phaseColor)
        {
            if (_phaseText != null)
            {
                _phaseText.text = phaseLabel;
                _phaseText.color = phaseColor;
            }
        }

        public void SetWeather(string weatherLabel, Color weatherColor)
        {
            if (_weatherText != null)
            {
                _weatherText.text = weatherLabel;
                _weatherText.color = weatherColor;
            }
        }
    }
}