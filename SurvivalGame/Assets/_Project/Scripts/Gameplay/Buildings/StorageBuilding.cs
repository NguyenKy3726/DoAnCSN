using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Systems.Grid;
using SurvivalGame.Systems.Save;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Công trình Rương đồ 20 ô (FS-12, FS-34 / AC-096):
    /// - Chuột phải mở bảng StoragePanel dùng chung Ba lô 24 ô bên dưới (Strict MVP qua InteractionUIEvents).
    /// - Khi bị tháo dỡ hoặc phá hủy: rơi vung toàn bộ vật phẩm bên trong ra đất dạng ItemDropPickup (bảo toàn độ bền & % HP).
    /// </summary>
    public class StorageBuilding : BaseBuilding, ISaveableBuilding
    {
        public const string StationKey = "Storage";

        [Header("Prefab rơi vật phẩm khi Rương bị tháo / vỡ")]
        [SerializeField] private GameObject _itemDropPrefab;

        public StorageModel Model { get; private set; }

        private void Awake()
        {
            EnsureModelInitialized();
        }

        public override void Initialize(
            BuildingDataSO data,
            Vector2Int cellPos,
            GridSystem gridSystem,
            WorldConfigSO worldConfig,
            float hpRatio = 1f)
        {
            base.Initialize(data, cellPos, gridSystem, worldConfig, hpRatio);
            EnsureModelInitialized();
        }

        public override string GetPromptText()
        {
            string display = _data != null ? _data.displayName : "Rương đồ";
            int used = Model != null ? Model.GetUsedSlotCount() : 0;
            int cap = Model != null ? Model.Capacity : StorageModel.DefaultCapacity;
            return $"Chuột phải: Mở {display} ({used}/{cap} ô)";
        }

        public override void Interact(GameObject interactor)
        {
            EnsureModelInitialized();
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.85f);
            InteractionUIEvents.RaiseStationPanelRequested(StationKey, this, interactor);
        }

        public void CaptureSaveState(BuildingSaveData data)
        {
            if (data == null || Model == null) return;
            for (int s = 0; s < Model.Capacity; s++)
            {
                InventorySlot slot = Model.GetSlot(s);
                if (slot == null || slot.IsEmpty || string.IsNullOrEmpty(slot.item.itemId)) continue;
                data.storageSlots.Add(new SlotSaveData
                {
                    slotIndex = s,
                    itemId = slot.item.itemId,
                    quantity = slot.quantity,
                    currentDurability = slot.currentDurability,
                    savedBuildingHpRatio = slot.savedBuildingHpRatio,
                    savedCampfireUnlit = slot.savedCampfireUnlit
                });
            }
        }

        public void RestoreSaveState(BuildingSaveData data, SaveCatalogSO catalog)
        {
            if (data == null || catalog == null || data.storageSlots == null) return;
            EnsureModelInitialized();
            Model.ClearAll(broadcast: false);

            for (int s = 0; s < data.storageSlots.Count; s++)
            {
                SlotSaveData slotData = data.storageSlots[s];
                ItemDataSO item = catalog.FindItem(slotData.itemId);
                if (item != null)
                {
                    float hpRatio = slotData.savedBuildingHpRatio > 0.001f ? slotData.savedBuildingHpRatio : 1f;
                    Model.SetSlotDirect(
                        slotData.slotIndex,
                        item,
                        slotData.quantity,
                        slotData.currentDurability,
                        hpRatio,
                        slotData.savedCampfireUnlit);
                }
            }
            Model.NotifyChanged();
        }

        protected override void HandleDismantled()
        {
            DropAllStoredItems();
            base.HandleDismantled();
        }

        protected override void HandleDestroyed()
        {
            DropAllStoredItems();
            base.HandleDestroyed();
        }

        private void EnsureModelInitialized()
        {
            if (Model != null) return;
            int cap = _data != null ? Mathf.Max(1, _data.storageCapacity) : StorageModel.DefaultCapacity;
            Model = new StorageModel(cap);
        }

        private void DropAllStoredItems()
        {
            if (Model == null) return;

            List<InventorySlot> items = Model.ExtractAllNonEmptySlots();
            if (items.Count == 0) return;

            PlayerController player = FindFirstObjectByType<PlayerController>();
            Transform collector = player != null ? player.transform : null;
            float scatter = _data != null ? _data.storageDropScatter : 0.55f;

            for (int i = 0; i < items.Count; i++)
            {
                InventorySlot slot = items[i];
                if (slot == null || slot.IsEmpty) continue;

                if (_itemDropPrefab != null)
                {
                    Vector3 dropPos = transform.position + (Vector3)(Random.insideUnitCircle * scatter);
                    dropPos.z = 0f;

                    GameObject dropObj = ObjectPoolManager.Instance != null
                        ? ObjectPoolManager.Instance.Spawn(ItemDropPickup.PoolKey, _itemDropPrefab, dropPos, Quaternion.identity)
                        : Instantiate(_itemDropPrefab, dropPos, Quaternion.identity);

                    if (dropObj != null && dropObj.TryGetComponent(out ItemDropPickup pickup))
                    {
                        int dur = slot.item is EquipmentDataSO ? slot.currentDurability : -1;
                        pickup.Initialize(
                            slot.item,
                            slot.quantity,
                            collector,
                            savedDurability: dur,
                            savedBuildingHpRatio: slot.savedBuildingHpRatio,
                            savedCampfireUnlit: slot.savedCampfireUnlit);
                    }
                }
                else if (collector != null && collector.TryGetComponent(out PlayerInventoryController inv) && inv.Model != null)
                {
                    int dur = slot.item is EquipmentDataSO ? slot.currentDurability : -1;
                    inv.Model.AddItem(slot.item, slot.quantity, dur, slot.savedBuildingHpRatio, slot.savedCampfireUnlit);
                }
            }
        }
    }
}