using TMPro;
using UnityEngine;

namespace SurvivalGame.UI
{
    public class DefenseCapView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _capText;

        [Header("Màu trạng thái Trần phòng thủ")]
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _fullColor = new Color(1f, 0.85f, 0.3f);
        [SerializeField] private Color _overCapColor = new Color(1f, 0.35f, 0.35f);

        public void SetDefenseCap(int used, int max)
        {
            if (_capText == null) return;

            bool isOver = used > max;
            bool isFull = used == max;

            _capText.text = $"{used} / {max}";
            _capText.color = isOver ? _overCapColor : (isFull ? _fullColor : _normalColor);
        }
    }
}
