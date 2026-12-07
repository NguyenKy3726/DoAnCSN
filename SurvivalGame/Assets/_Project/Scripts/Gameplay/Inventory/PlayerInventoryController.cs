using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SurvivalGame.Core;

namespace SurvivalGame.Gameplay.Inventory
{
    public class PlayerInventoryController : MonoBehaviour
    {
        [Header("Theo dõi Túi đồ trực tiếp khi Play (Chỉ đọc)")]
        [SerializeField] private int _selectedHotbarIndex;
        [SerializeField] private List<string> _debugSlots = new List<string>();

        public InventoryModel Model { get; private set; }

        private void Awake()
        {
            Model = new InventoryModel();
            RefreshDebugView();
        }

        private void OnEnable()
        {
            GameEvents.OnInventoryChanged += RefreshDebugView;
            GameEvents.OnHotbarSelectionChanged += HandleHotbarChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnInventoryChanged -= RefreshDebugView;
            GameEvents.OnHotbarSelectionChanged -= HandleHotbarChanged;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || Model == null) return;

            if (kb.digit1Key.wasPressedThisFrame) Model.SelectHotbarSlot(0);
            else if (kb.digit2Key.wasPressedThisFrame) Model.SelectHotbarSlot(1);
            else if (kb.digit3Key.wasPressedThisFrame) Model.SelectHotbarSlot(2);
            else if (kb.digit4Key.wasPressedThisFrame) Model.SelectHotbarSlot(3);
            else if (kb.digit5Key.wasPressedThisFrame) Model.SelectHotbarSlot(4);
            else if (kb.digit6Key.wasPressedThisFrame) Model.SelectHotbarSlot(5);
            else if (kb.digit7Key.wasPressedThisFrame) Model.SelectHotbarSlot(6);
            else if (kb.digit8Key.wasPressedThisFrame) Model.SelectHotbarSlot(7);
            //if (Mouse.current != null)
            //{
            //    float scroll = Mouse.current.scroll.ReadValue().y;
            //    if (scroll > 0f) Model.SelectHotbarSlot((Model.SelectedHotbarIndex + InventoryModel.HotbarSize - 1) % InventoryModel.HotbarSize);
            //    else if (scroll < 0f) Model.SelectHotbarSlot((Model.SelectedHotbarIndex + 1) % InventoryModel.HotbarSize);
            //}
        }

        private void HandleHotbarChanged(int index)
        {
            _selectedHotbarIndex = index;
            Debug.Log($"[Hotbar] Đang chọn ô số {index + 1}");
        }

        private void RefreshDebugView()
        {
            _debugSlots.Clear();
            if (Model == null) return;

            for (int i = 0; i < Model.Capacity; i++)
            {
                InventorySlot slot = Model.GetSlot(i);
                if (!slot.IsEmpty)
                {
                    _debugSlots.Add($"[Ô {i + 1}] {slot.item.displayName} x{slot.quantity}");
                }
            }
        }
    }
}