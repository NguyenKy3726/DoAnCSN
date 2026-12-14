using TMPro;
using UnityEngine;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng View hiển thị Trần phòng thủ (Used / MaxCap).
    /// </summary>
    public class DefenseCapView : MonoBehaviour
    {
        [Header("Thành phần UI Trần phòng thủ")]
        [SerializeField] private TMP_Text _capText;

        [Header("Màu hiển thị trạng thái")]
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _fullColor = new Color(1f, 0.85f, 0.3f);
        [SerializeField] private Color _overCapColor = new Color(1f, 0.35f, 0.35f);

        public void SetDefenseCap(int used, int max)
        {
            if (_capText == null) return;

            bool isOver = used > max;
            bool isFull = used == max;

            _capText.text = isOver
                ? $"Trần phòng thủ: {used}/{max} (VƯỢT TRẦN!)"
                : $"Trần phòng thủ: {used}/{max}";

            _capText.color = isOver ? _overCapColor : (isFull ? _fullColor : _normalColor);
        }
    }
}