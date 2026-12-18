using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;

namespace SurvivalGame.Gameplay.Inventory
{
    public class PlayerInventoryController : MonoBehaviour
    {
        [Header("Prefab vật phẩm rơi khi tháo dỡ công trình (Tự nối bằng Editor Tool)")]
        [SerializeField] private GameObject _itemDropPrefab;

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
            GameEvents.OnBuildingDismantled += HandleBuildingDismantled;
        }

        private void OnDisable()
        {
            GameEvents.OnInventoryChanged -= RefreshDebugView;
            GameEvents.OnHotbarSelectionChanged -= HandleHotbarChanged;
            GameEvents.OnBuildingDismantled -= HandleBuildingDismantled;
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
        }

        private void HandleBuildingDismantled(BaseBuilding building, float savedHpRatio)
        {
            if (building == null || building.Data == null) return;

            ItemDataSO returnItem = building.Data.returnItemOnDismantle;
            if (returnItem == null)
            {
                Debug.LogWarning($"[Inventory] {building.Data.displayName} chưa gán Return Item On Dismantle trong BuildingDataSO!");
                return;
            }

            // Ưu tiên rơi ra đất qua Pool để tự hút vào túi (~0.35s) và giữ nguyên trên đất nếu túi đầy 32 ô
            if (_itemDropPrefab != null)
            {
                Vector3 spawnPos = building.transform.position;
                spawnPos.z = 0f;

                GameObject dropObj = ObjectPoolManager.Instance != null
                    ? ObjectPoolManager.Instance.Spawn(ItemDropPickup.PoolKey, _itemDropPrefab, spawnPos, Quaternion.identity)
                    : Instantiate(_itemDropPrefab, spawnPos, Quaternion.identity);

                if (dropObj != null && dropObj.TryGetComponent(out ItemDropPickup pickup))
                {
                    pickup.Initialize(returnItem, 1, transform);
                    return;
                }
            }

            // Dự phòng nếu chưa gắn Prefab ItemDrop: nạp thẳng vào túi đồ
            if (Model != null)
            {
                int leftover = Model.AddItem(returnItem, 1);
                if (leftover > 0)
                    Debug.LogWarning($"[Inventory] Túi đồ đã đầy, không thể nhận {returnItem.displayName}!");
            }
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
