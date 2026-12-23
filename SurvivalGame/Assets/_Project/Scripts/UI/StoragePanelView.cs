using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SurvivalGame.Gameplay.Buildings;

namespace SurvivalGame.UI
{
    public class StoragePanelView : MonoBehaviour
    {
        [Header("Khung tổng Rương đồ (Tầng trên 768x256)")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _hintText;
        [SerializeField] private Button _closeButton;

        [Header("20 ô Rương (Lưới 10x2 — Global Index 100..119)")]
        [SerializeField] private HotbarSlotView[] _storageSlots;

        public bool IsOpen => _panelRoot != null && _panelRoot.activeSelf;
        public int SlotCount => _storageSlots != null ? _storageSlots.Length : 0;

        public event Action<int> OnStorageSlotClicked;      // localIndex (0..19)
        public event Action<int, int> OnSlotDragDropped;    // fromGlobal, toGlobal
        public event Action OnCloseClicked;

        private void Awake()
        {
            if (_closeButton != null)
                _closeButton.onClick.AddListener(() => OnCloseClicked?.Invoke());

            if (_storageSlots != null)
            {
                for (int i = 0; i < _storageSlots.Length; i++)
                {
                    if (_storageSlots[i] == null) continue;
                    int globalIdx = StorageModel.LocalToGlobalIndex(i);
                    _storageSlots[i].SetupInventorySlot(localIndex: i, globalSlotIndex: globalIdx, allowDrag: true);
                    _storageSlots[i].OnClicked += localIdx => OnStorageSlotClicked?.Invoke(localIdx);
                    _storageSlots[i].OnDroppedFromSlot += (fromIdx, toIdx) => OnSlotDragDropped?.Invoke(fromIdx, toIdx);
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

        public void SetHeader(string title, string hint)
        {
            if (_titleText != null) _titleText.text = title;
            if (_hintText != null) _hintText.text = hint;
        }

        public void UpdateSlotEmpty(int localIndex, bool isSelected)
        {
            if (_storageSlots == null || localIndex < 0 || localIndex >= _storageSlots.Length || _storageSlots[localIndex] == null)
                return;

            _storageSlots[localIndex].RenderEmpty();
            _storageSlots[localIndex].SetSelected(isSelected);
        }

        public void UpdateSlotItem(int localIndex, Sprite icon, string displayName, string badge, bool isSelected)
        {
            if (_storageSlots == null || localIndex < 0 || localIndex >= _storageSlots.Length || _storageSlots[localIndex] == null)
                return;

            _storageSlots[localIndex].RenderItem(icon, displayName, badge);
            _storageSlots[localIndex].SetSelected(isSelected);
        }
    }
}