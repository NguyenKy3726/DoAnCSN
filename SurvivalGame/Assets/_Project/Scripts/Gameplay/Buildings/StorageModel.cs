using System;
using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Pure C# Model cho Rương đồ 20 ô (FS-12 / FS-34).
    /// Quy ước chỉ số toàn cục để Kéo-Thả 2 chiều với InventoryModel:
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

        /// <summary>
        /// Xử lý kéo-thả 2 chiều: Rương <-> Rương, Túi/Hotbar -> Rương, hoặc Rương -> Túi/Hotbar.
        /// </summary>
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

            bool canMerge = !target.IsEmpty
                && source.item == target.item
                && !(source.item is EquipmentDataSO)
                && !source.HasCustomBuildingState
                && !target.HasCustomBuildingState
                && source.item.maxStack > 1;

            if (canMerge)
            {
                int space = target.item.maxStack - target.quantity;
                if (space > 0)
                {
                    int moved = Mathf.Min(space, source.quantity);
                    target.quantity += moved;
                    source.quantity -= moved;
                    if (source.quantity <= 0) source.Clear();

                    OnStorageChanged?.Invoke();
                    inv.NotifyInventoryChanged();
                    return true;
                }
            }

            InventorySlot temp = new InventorySlot();
            temp.CopyFrom(source);
            source.CopyFrom(target);
            target.CopyFrom(temp);

            OnStorageChanged?.Invoke();
            inv.NotifyInventoryChanged();
            return true;
        }

        /// <summary>
        /// Chuyển nhanh 1 ô từ Túi/Hotbar vào Rương (ưu tiên cộng dồn, sau đó tìm ô trống).
        /// </summary>
        public bool TryQuickStoreFromInventory(InventoryModel inv, int invIndex)
        {
            if (inv == null || invIndex < 0 || invIndex >= inv.Capacity) return false;

            InventorySlot source = inv.GetSlot(invIndex);
            if (source == null || source.IsEmpty) return false;

            int leftover = AddItemInternal(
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

        /// <summary>
        /// Chuyển nhanh 1 ô từ Rương về Túi đồ cá nhân.
        /// </summary>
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
            InventorySlot target = GetSlot(localIndex);
            if (target == null || item == null || quantity <= 0) return;

            float normalizedHp = buildingHpRatio > 0.001f ? Mathf.Clamp(buildingHpRatio, 0.01f, 1f) : 1f;
            bool hasCustomBuildingState = campfireUnlit || normalizedHp < 0.999f;

            target.item = item;
            target.quantity = (item is EquipmentDataSO || hasCustomBuildingState) ? 1 : quantity;
            target.currentDurability = (item is EquipmentDataSO) ? durability : 0;
            target.savedBuildingHpRatio = hasCustomBuildingState ? normalizedHp : 1f;
            target.savedCampfireUnlit = campfireUnlit;
        }

        public void ClearAll(bool broadcast = false)
        {
            for (int i = 0; i < _slots.Length; i++)
                _slots[i].Clear();

            if (broadcast)
                OnStorageChanged?.Invoke();
        }

        public void NotifyChanged()
        {
            OnStorageChanged?.Invoke();
        }

        /// <summary>
        /// Rút toàn bộ vật phẩm đang chứa ra danh sách để rơi vung xuống đất khi Rương bị tháo hoặc phá vỡ (FS-34).
        /// </summary>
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

        private int AddItemInternal(ItemDataSO item, int amount, int durability, float buildingHpRatio, bool campfireUnlit)
        {
            if (item == null || amount <= 0) return amount;

            float normalizedHp = Mathf.Clamp(buildingHpRatio, 0.01f, 1f);
            bool isEquipment = item is EquipmentDataSO;
            bool hasCustomBuildingState = campfireUnlit || normalizedHp < 0.999f;
            bool canStack = !isEquipment && !hasCustomBuildingState && item.maxStack > 1;

            int remaining = amount;

            if (canStack)
            {
                for (int i = 0; i < _slots.Length && remaining > 0; i++)
                {
                    if (_slots[i].item == item && !_slots[i].HasCustomBuildingState && _slots[i].quantity < item.maxStack)
                    {
                        int space = item.maxStack - _slots[i].quantity;
                        int toAdd = Mathf.Min(space, remaining);
                        _slots[i].quantity += toAdd;
                        remaining -= toAdd;
                    }
                }
            }

            for (int i = 0; i < _slots.Length && remaining > 0; i++)
            {
                if (_slots[i].IsEmpty)
                {
                    int toAdd = (isEquipment || hasCustomBuildingState) ? 1 : Mathf.Min(item.maxStack, remaining);
                    _slots[i].item = item;
                    _slots[i].quantity = toAdd;
                    _slots[i].currentDurability = isEquipment
                        ? (durability >= 0 ? durability : ((EquipmentDataSO)item).maxDurability)
                        : 0;
                    _slots[i].savedBuildingHpRatio = hasCustomBuildingState ? normalizedHp : 1f;
                    _slots[i].savedCampfireUnlit = campfireUnlit;
                    remaining -= toAdd;
                }
            }

            return remaining;
        }
    }
}