using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng View của bảng phụ Nâng cấp công trình.
    /// Không chứa logic gameplay hay kiểm tra nguyên liệu; chỉ hiển thị và kiểm tra vùng giao diện UI.
    /// </summary>
    public class UpgradePanelView : MonoBehaviour
    {
        [Header("Thành phần UI")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _statsCompareText;
        [SerializeField] private TMP_Text _materialsText;
        [SerializeField] private Button _upgradeButton;
        [SerializeField] private TMP_Text _upgradeButtonLabel;
        [SerializeField] private Button _closeButton;

        private RectTransform _panelRectTransform;
        private Canvas _parentCanvas;

        public event Action OnUpgradeClicked;
        public event Action OnCloseClicked;

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

        private void Awake()
        {
            if (_panelRoot != null)
            {
                _panelRectTransform = _panelRoot.GetComponent<RectTransform>();
                _parentCanvas = _panelRoot.GetComponentInParent<Canvas>();
            }

            if (_upgradeButton != null)
                _upgradeButton.onClick.AddListener(() => OnUpgradeClicked?.Invoke());

            if (_closeButton != null)
                _closeButton.onClick.AddListener(() => OnCloseClicked?.Invoke());

            Hide();
        }

        public void Show(string title, string statsInfo, string materialsInfo, bool canExecuteUpgrade, string buttonText)
        {
            if (_panelRoot != null) _panelRoot.SetActive(true);
            if (_titleText != null) _titleText.text = title;
            if (_statsCompareText != null) _statsCompareText.text = statsInfo;
            if (_materialsText != null) _materialsText.text = materialsInfo;
            if (_upgradeButton != null) _upgradeButton.interactable = canExecuteUpgrade;
            if (_upgradeButtonLabel != null) _upgradeButtonLabel.text = buttonText;
        }

        public void Hide()
        {
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        /// <summary>
        /// Kiểm tra vị trí con trỏ chuột (tọa độ màn hình) có nằm bên trong khung Panel hay không.
        /// </summary>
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