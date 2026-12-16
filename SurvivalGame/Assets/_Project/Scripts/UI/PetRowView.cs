using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    public struct PetRowData
    {
        public Sprite Icon;
        public string Title;
        public string Description;
        public string StatusText;
        public bool ButtonInteractable;
        public string ButtonLabel;
        public Color ButtonColor;
    }

    /// <summary>
    /// Tầng View đại diện cho 1 dòng Pet trong bảng chọn Pet.
    /// </summary>
    public class PetRowView : MonoBehaviour
    {
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _descriptionText;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private Button _actionButton;
        [SerializeField] private Image _actionButtonBg;
        [SerializeField] private TMP_Text _actionButtonLabel;

        private int _index;

        public event Action<int> OnActionClicked;

        public void SetupIndex(int index)
        {
            _index = index;
            if (_actionButton != null)
            {
                _actionButton.onClick.RemoveAllListeners();
                _actionButton.onClick.AddListener(() => OnActionClicked?.Invoke(_index));
            }
        }

        public void Bind(PetRowData data)
        {
            if (_iconImage != null)
            {
                _iconImage.sprite = data.Icon;
                _iconImage.preserveAspect = true;
                _iconImage.enabled = data.Icon != null;
            }

            if (_titleText != null) _titleText.text = data.Title;
            if (_descriptionText != null) _descriptionText.text = data.Description;
            if (_statusText != null) _statusText.text = data.StatusText;

            if (_actionButton != null) _actionButton.interactable = data.ButtonInteractable;
            if (_actionButtonBg != null) _actionButtonBg.color = data.ButtonColor;
            if (_actionButtonLabel != null) _actionButtonLabel.text = data.ButtonLabel;
        }
    }
}