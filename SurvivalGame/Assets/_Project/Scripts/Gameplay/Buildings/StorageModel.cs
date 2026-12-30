using System;
using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Pure C# Model cho Rương đồ 20 ô (FS-12 / FS-34), dùng chung SlotContainerOps với InventoryModel.
    /// Quy ước chỉ số toàn cục để Kéo-Thả 2 chiều:
    /// - 0..31: Hotbar (0..7) + Ba lô (8..31)
    /// - 100..119: 20 ô của Rương đang mở (StorageSlotIndexOffset + localIndex).
    /// </summary>
    public class StorageModel
    {
        public const int DefaultCapacity = 20;
        public const int StorageSlotIndexOffset = 100;

        private readonly InventorySlot[] _slots;

        public int Capacity => _slots.Length;
        public event Action OnStorageChanged;

        public StorageModel(int capacity = DefaultCapacity)
        {
            int cap = Mathf.Max(1, capacity);
            _slots = new InventorySlot[cap];
            for (int i = 0; i < cap; i++)
                _slots[i] = new InventorySlot();
        }

        public static bool IsStorageGlobalIndex(int globalIndex) => globalIndex >= StorageSlotIndexOffset;
        public static int GlobalToLocalIndex(int globalIndex) => globalIndex - StorageSlotIndexOffset;
        public static int LocalToGlobalIndex(int localIndex) => StorageSlotIndexOffset + localIndex;

        public InventorySlot GetSlot(int localIndex)
        {
            if (localIndex < 0 || localIndex >= _slots.Length) return null;
            return _slots[localIndex];
        }

        public int GetUsedSlotCount()
        {
            int used = 0;
            for (int i = 0; i < _slots.Length; i++)
                if (!_slots[i].IsEmpty) used++;
            return used;
        }

        public bool TryTransferBetweenInventory(InventoryModel inv, int fromGlobal, int toGlobal)
        {
            if (inv == null || fromGlobal == toGlobal) return false;
            if (InventoryModel.IsEquipmentSlotIndex(fromGlobal) || InventoryModel.IsEquipmentSlotIndex(toGlobal))
                return false;

            bool fromStorage = IsStorageGlobalIndex(fromGlobal);
            bool toStorage = IsStorageGlobalIndex(toGlobal);
            if (!fromStorage && !toStorage) return false;

            InventorySlot source = fromStorage ? GetSlot(GlobalToLocalIndex(fromGlobal)) : inv.GetSlot(fromGlobal);
            InventorySlot target = toStorage ? GetSlot(GlobalToLocalIndex(toGlobal)) : inv.GetSlot(toGlobal);
            if (source == null || target == null || source.IsEmpty) return false;

            if (!SlotContainerOps.MergeOrSwap(source, target, allowStackMerge: true))
                return false;

            OnStorageChanged?.Invoke();
            inv.NotifyInventoryChanged();
            return true;
        }

        public bool TryQuickStoreFromInventory(InventoryModel inv, int invIndex)
        {
            if (inv == null || invIndex < 0 || invIndex >= inv.Capacity) return false;

            InventorySlot source = inv.GetSlot(invIndex);
            if (source == null || source.IsEmpty) return false;

            int leftover = SlotContainerOps.AddItemToSlots(
                _slots,
                source.item,
                source.quantity,
                source.currentDurability,
                source.savedBuildingHpRatio,
                source.savedCampfireUnlit);

            if (leftover == source.quantity) return false;

            if (leftover <= 0) source.Clear();
            else source.quantity = leftover;

            OnStorageChanged?.Invoke();
            inv.NotifyInventoryChanged();
            return true;
        }

        public bool TryQuickTakeToInventory(InventoryModel inv, int storageLocalIndex)
        {
            if (inv == null) return false;
            InventorySlot source = GetSlot(storageLocalIndex);
            if (source == null || source.IsEmpty) return false;

            int leftover = inv.AddItem(
                source.item,
                source.quantity,
                source.currentDurability,
                source.savedBuildingHpRatio,
                source.savedCampfireUnlit);

            if (leftover == source.quantity) return false;

            if (leftover <= 0) source.Clear();
            else source.quantity = leftover;

            OnStorageChanged?.Invoke();
            return true;
        }

        public bool DeleteSlot(int storageLocalIndex)
        {
            InventorySlot slot = GetSlot(storageLocalIndex);
            if (slot == null || slot.IsEmpty) return false;

            slot.Clear();
            OnStorageChanged?.Invoke();
            return true;
        }

        public void SetSlotDirect(
            int localIndex,
            ItemDataSO item,
            int quantity,
            int durability,
            float buildingHpRatio = 1f,
            bool campfireUnlit = false)
        {
            SlotContainerOps.SetSlotValueDirect(GetSlot(localIndex), item, quantity, durability, buildingHpRatio, campfireUnlit);
        }

        public void ClearAll(bool broadcast = false)
        {
            SlotContainerOps.ClearSlots(_slots);
            if (broadcast)
                OnStorageChanged?.Invoke();
        }

        public void NotifyChanged()
        {
            OnStorageChanged?.Invoke();
        }

        public List<InventorySlot> ExtractAllNonEmptySlots()
        {
            List<InventorySlot> extracted = new List<InventorySlot>();
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].IsEmpty) continue;
                InventorySlot copy = new InventorySlot();
                copy.CopyFrom(_slots[i]);
                extracted.Add(copy);
                _slots[i].Clear();
            }

            if (extracted.Count > 0)
                OnStorageChanged?.Invoke();

            return extracted;
        }
    }
}