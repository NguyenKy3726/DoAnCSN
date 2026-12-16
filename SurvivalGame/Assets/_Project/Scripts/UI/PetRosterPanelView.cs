using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng View của bảng quản lý 4 Pet đồng hành (bật/tắt bằng phím P).
    /// </summary>
    public class PetRosterPanelView : MonoBehaviour
    {
        [Header("Khung bảng & Thông tin chung")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private TMP_Text _headerTitleText;
        [SerializeField] private TMP_Text _spBalanceText;
        [SerializeField] private Button _dismissButton;
        [SerializeField] private Button _closeButton;

        [Header("4 Dòng hiển thị Pet")]
        [SerializeField] private PetRowView[] _petRows;

        private RectTransform _panelRectTransform;
        private Canvas _parentCanvas;

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

        public event Action<int> OnPetRowActionClicked;
        public event Action OnDismissClicked;
        public event Action OnCloseClicked;

        private void Awake()
        {
            if (_panelRoot != null)
            {
                _panelRectTransform = _panelRoot.GetComponent<RectTransform>();
                _parentCanvas = _panelRoot.GetComponentInParent<Canvas>();
            }

            if (_dismissButton != null)
                _dismissButton.onClick.AddListener(() => OnDismissClicked?.Invoke());

            if (_closeButton != null)
                _closeButton.onClick.AddListener(() => OnCloseClicked?.Invoke());

            if (_petRows != null)
            {
                for (int i = 0; i < _petRows.Length; i++)
                {
                    if (_petRows[i] == null) continue;
                    _petRows[i].SetupIndex(i);
                    _petRows[i].OnActionClicked += idx => OnPetRowActionClicked?.Invoke(idx);
                }
            }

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

        public void Render(string headerTitle, int currentSP, bool hasActivePet, IReadOnlyList<PetRowData> rows)
        {
            if (_headerTitleText != null) _headerTitleText.text = headerTitle;
            if (_spBalanceText != null) _spBalanceText.text = $"SP: {currentSP}";
            if (_dismissButton != null) _dismissButton.interactable = hasActivePet;

            if (_petRows == null) return;

            for (int i = 0; i < _petRows.Length; i++)
            {
                if (_petRows[i] == null) continue;

                bool visible = rows != null && i < rows.Count;
                _petRows[i].gameObject.SetActive(visible);
                if (visible)
                {
                    _petRows[i].Bind(rows[i]);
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
    }
}