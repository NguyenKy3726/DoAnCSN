using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng View của bảng Chế tạo: chỉ hiển thị đúng danh sách công thức của trạm đang tương tác
    /// (Tay không T0 khi bấm C, hoặc riêng từng trạm T1-T4 khi chuột phải vào trạm).
    /// </summary>
    public class CraftingPanelView : MonoBehaviour
    {
        [Header("Khung bảng & Thông tin chung")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private TMP_Text _headerTitleText;
        [SerializeField] private TMP_Text _spBalanceText;
        [SerializeField] private Button _closeButton;

        [Header("Thanh Tab Tier (Ẩn mặc định theo luật tách bạch từng trạm)")]
        [SerializeField] private Button[] _tierTabButtons;
        [SerializeField] private Image[] _tierTabBackgrounds;
        [SerializeField] private Color _tabNormalColor = new Color(0.18f, 0.2f, 0.25f, 1f);
        [SerializeField] private Color _tabSelectedColor = new Color(0.28f, 0.45f, 0.65f, 1f);

        [Header("Danh sách dòng công thức")]
        [SerializeField] private Transform _recipeListContainer;
        [SerializeField] private CraftingRecipeRowView _recipeRowTemplate;
        [SerializeField] private TMP_Text _emptyStateText;

        private readonly List<CraftingRecipeRowView> _rowPool = new List<CraftingRecipeRowView>();
        private RectTransform _panelRectTransform;
        private Canvas _parentCanvas;

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

        public event Action OnCloseClicked;
        public event Action<int> OnTierTabClicked;
        public event Action<int> OnRecipeCraftClicked;

        private void Awake()
        {
            if (_panelRoot != null)
            {
                _panelRectTransform = _panelRoot.GetComponent<RectTransform>();
                _parentCanvas = _panelRoot.GetComponentInParent<Canvas>();
            }

            if (_recipeRowTemplate != null && _recipeRowTemplate.gameObject.scene.IsValid())
                _recipeRowTemplate.gameObject.SetActive(false);

            if (_closeButton != null)
                _closeButton.onClick.AddListener(() => OnCloseClicked?.Invoke());

            if (_tierTabButtons != null)
            {
                for (int i = 0; i < _tierTabButtons.Length; i++)
                {
                    if (_tierTabButtons[i] == null) continue;
                    int tierIndex = i;
                    _tierTabButtons[i].onClick.RemoveAllListeners();
                    _tierTabButtons[i].onClick.AddListener(() => OnTierTabClicked?.Invoke(tierIndex));
                }
            }

            SetTierTabsVisible(false);
            Hide();
        }

        public void Show()
        {
            if (_panelRoot != null) _panelRoot.SetActive(true);
        }

        public void Hide()
        {
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        public void SetTierTabsVisible(bool visible)
        {
            if (_tierTabButtons == null || _tierTabButtons.Length == 0) return;

            Transform tabParent = null;
            for (int i = 0; i < _tierTabButtons.Length; i++)
            {
                if (_tierTabButtons[i] != null)
                {
                    tabParent = _tierTabButtons[i].transform.parent;
                    _tierTabButtons[i].gameObject.SetActive(visible);
                }
            }

            if (tabParent != null && _panelRoot != null && tabParent != _panelRoot.transform)
            {
                tabParent.gameObject.SetActive(visible);
            }
        }

        public void SetHeaderAndSP(string headerTitle, int currentSP)
        {
            if (_headerTitleText != null)
                _headerTitleText.text = headerTitle;

            if (_spBalanceText != null)
                _spBalanceText.text = $"SP: {currentSP}";
        }

        public void SetSelectedTierTab(int viewedTier)
        {
            if (_tierTabBackgrounds == null) return;

            for (int i = 0; i < _tierTabBackgrounds.Length; i++)
            {
                if (_tierTabBackgrounds[i] != null)
                    _tierTabBackgrounds[i].color = (i == viewedTier) ? _tabSelectedColor : _tabNormalColor;
            }
        }

        public void RenderRecipes(IReadOnlyList<CraftingRecipeRowData> rows)
        {
            int count = rows != null ? rows.Count : 0;

            if (_emptyStateText != null)
                _emptyStateText.gameObject.SetActive(count == 0);

            EnsureRowPoolSize(count);

            for (int i = 0; i < _rowPool.Count; i++)
            {
                bool active = i < count;
                _rowPool[i].gameObject.SetActive(active);
                if (active)
                {
                    _rowPool[i].Bind(i, rows[i]);
                }
            }
        }

        public bool IsScreenPointInsidePanel(Vector2 screenPoint)
        {
            if (!IsOpen || _panelRectTransform == null) return false;

            Camera uiCamera = (_parentCanvas != null && _parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? _parentCanvas.worldCamera
                : null;

            return RectTransformUtility.RectangleContainsScreenPoint(_panelRectTransform, screenPoint, uiCamera);
        }

        private void EnsureRowPoolSize(int requiredCount)
        {
            if (_recipeRowTemplate == null || _recipeListContainer == null) return;

            while (_rowPool.Count < requiredCount)
            {
                CraftingRecipeRowView row = Instantiate(_recipeRowTemplate, _recipeListContainer);
                row.OnCraftClicked += HandleRowCraftClicked;
                _rowPool.Add(row);
            }
        }

        private void HandleRowCraftClicked(int rowIndex) => OnRecipeCraftClicked?.Invoke(rowIndex);
    }
}