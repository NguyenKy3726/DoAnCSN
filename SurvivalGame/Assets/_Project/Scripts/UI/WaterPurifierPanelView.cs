using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng View của bảng phụ Máy lọc nước (thuần hiển thị & phát sự kiện nút bấm).
    /// </summary>
    public class WaterPurifierPanelView : MonoBehaviour
    {
        [Header("Thành phần UI Máy lọc nước")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private Image _progressFill;
        [SerializeField] private TMP_Text _inputInfoText;
        [SerializeField] private TMP_Text _outputInfoText;

        [Header("Nút chức năng")]
        [SerializeField] private Button _enqueueButton;
        [SerializeField] private TMP_Text _enqueueButtonLabel;
        [SerializeField] private Button _collectButton;
        [SerializeField] private TMP_Text _collectButtonLabel;
        [SerializeField] private Button _drinkButton;
        [SerializeField] private TMP_Text _drinkButtonLabel;
        [SerializeField] private Button _closeButton;

        private RectTransform _panelRectTransform;
        private Canvas _parentCanvas;

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

        public event Action OnEnqueueClicked;
        public event Action OnCollectClicked;
        public event Action OnDrinkClicked;
        public event Action OnCloseClicked;

        private void Awake()
        {
            if (_panelRoot != null)
            {
                _panelRectTransform = _panelRoot.GetComponent<RectTransform>();
                _parentCanvas = _panelRoot.GetComponentInParent<Canvas>();
            }

            if (_enqueueButton != null)
                _enqueueButton.onClick.AddListener(() => OnEnqueueClicked?.Invoke());

            if (_collectButton != null)
                _collectButton.onClick.AddListener(() => OnCollectClicked?.Invoke());

            if (_drinkButton != null)
                _drinkButton.onClick.AddListener(() => OnDrinkClicked?.Invoke());

            if (_closeButton != null)
                _closeButton.onClick.AddListener(() => OnCloseClicked?.Invoke());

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

        public void RenderState(
            string title,
            string status,
            float normalizedProgress,
            string inputInfo,
            string outputInfo,
            bool canEnqueue,
            string enqueueLabel,
            bool canCollect,
            string collectLabel,
            bool canDrink,
            string drinkLabel)
        {
            if (_titleText != null) _titleText.text = title;
            if (_statusText != null) _statusText.text = status;
            if (_progressFill != null) _progressFill.fillAmount = Mathf.Clamp01(normalizedProgress);
            if (_inputInfoText != null) _inputInfoText.text = inputInfo;
            if (_outputInfoText != null) _outputInfoText.text = outputInfo;

            if (_enqueueButton != null) _enqueueButton.interactable = canEnqueue;
            if (_enqueueButtonLabel != null) _enqueueButtonLabel.text = enqueueLabel;

            if (_collectButton != null) _collectButton.interactable = canCollect;
            if (_collectButtonLabel != null) _collectButtonLabel.text = collectLabel;

            if (_drinkButton != null) _drinkButton.interactable = canDrink;
            if (_drinkButtonLabel != null) _drinkButtonLabel.text = drinkLabel;
        }

        public void UpdateProgressOnly(float normalizedProgress, string status)
        {
            if (_progressFill != null) _progressFill.fillAmount = Mathf.Clamp01(normalizedProgress);
            if (_statusText != null) _statusText.text = status;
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