using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng View cụm thông số góc trên phải (phong cách Ảnh 2 & 4):
    /// Hàng 1: [Cap ⚡ | DAY X | HH:MM] + chữ/icon Thời tiết
    /// Hàng 2: Thanh viên thuốc hiển thị Ví Điểm Sinh Tồn (SP)
    /// Kèm nút Pause || ở góc trên trái.
    /// </summary>
    public class WorldStatusHudView : MonoBehaviour
    {
        [Header("Cụm Viên thuốc góc trên phải")]
        [SerializeField] private TMP_Text _dayText;
        [SerializeField] private TMP_Text _clockText;
        [SerializeField] private TMP_Text _weatherText;
        [SerializeField] private TMP_Text _spText;

        [Header("Nút Pause || góc trên trái")]
        [SerializeField] private Button _pauseButton;

        public event Action OnPauseClicked;

        private void Awake()
        {
            if (_pauseButton != null)
                _pauseButton.onClick.AddListener(() => OnPauseClicked?.Invoke());
        }

        public void SetDayTime(int day, int hour, int minute)
        {
            if (_dayText != null) _dayText.text = $"DAY {day}";
            if (_clockText != null) _clockText.text = $"{hour:00}:{minute:00}";
        }

        public void SetWeather(string weatherLabel, Color weatherColor)
        {
            if (_weatherText != null)
            {
                _weatherText.text = weatherLabel;
                _weatherText.color = weatherColor;
            }
        }

        public void SetSpBalance(int sp)
        {
            if (_spText != null)
                _spText.text = sp.ToString("N0");
        }
    }
}
