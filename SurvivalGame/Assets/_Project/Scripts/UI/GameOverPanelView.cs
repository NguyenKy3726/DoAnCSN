using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng View của bảng Game Over trong 02_Gameplay.
    /// </summary>
    public class GameOverPanelView : MonoBehaviour
    {
        [Header("Thành phần UI Game Over")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _statsSummaryText;
        [SerializeField] private TMP_Text _rewardText;
        [SerializeField] private Button _retryButton;
        [SerializeField] private Button _mainMenuButton;

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;

        public event Action OnRetryClicked;
        public event Action OnMainMenuClicked;

        private void Awake()
        {
            if (_retryButton != null) _retryButton.onClick.AddListener(() => OnRetryClicked?.Invoke());
            if (_mainMenuButton != null) _mainMenuButton.onClick.AddListener(() => OnMainMenuClicked?.Invoke());
            Hide();
        }

        public void Show(string title, string statsSummary, string rewardMessage)
        {
            if (_panelRoot != null) _panelRoot.SetActive(true);
            if (_titleText != null) _titleText.text = title;
            if (_statsSummaryText != null) _statsSummaryText.text = statsSummary;
            if (_rewardText != null) _rewardText.text = rewardMessage;
        }

        public void Hide()
        {
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }
    }
}
