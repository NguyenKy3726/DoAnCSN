using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    /// <summary>
    /// DTO thuần hiển thị cho 1 dòng công thức, giúp tầng View không phụ thuộc RecipeDataSO.
    /// </summary>
    public struct CraftingRecipeRowData
    {
        public Sprite Icon;
        public string Title;
        public string IngredientsInfo;
        public string SpCostInfo;
        public bool CanCraft;
        public string ButtonLabel;
    }

    /// <summary>
    /// Tầng View hiển thị 1 dòng công thức chế tạo và phát sự kiện khi bấm nút Chế tạo.
    /// </summary>
    public class CraftingRecipeRowView : MonoBehaviour
    {
        [Header("Thành phần UI của 1 dòng công thức")]
        [SerializeField] private Image _iconImage;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _ingredientsText;
        [SerializeField] private TMP_Text _spCostText;
        [SerializeField] private Button _craftButton;
        [SerializeField] private TMP_Text _craftButtonLabel;

        private int _rowIndex;

        public event Action<int> OnCraftClicked;

        private void Awake()
        {
            if (_craftButton != null)
            {
                _craftButton.onClick.RemoveAllListeners();
                _craftButton.onClick.AddListener(() => OnCraftClicked?.Invoke(_rowIndex));
            }
        }

        public void Bind(int rowIndex, CraftingRecipeRowData data)
        {
            _rowIndex = rowIndex;

            if (_iconImage != null)
            {
                _iconImage.sprite = data.Icon;
                _iconImage.preserveAspect = true;
                _iconImage.enabled = data.Icon != null;
            }

            if (_titleText != null)
                _titleText.text = data.Title;

            if (_ingredientsText != null)
                _ingredientsText.text = data.IngredientsInfo;

            if (_spCostText != null)
                _spCostText.text = data.SpCostInfo;

            if (_craftButton != null)
                _craftButton.interactable = data.CanCraft;

            if (_craftButtonLabel != null)
                _craftButtonLabel.text = data.ButtonLabel;
        }
    }
}