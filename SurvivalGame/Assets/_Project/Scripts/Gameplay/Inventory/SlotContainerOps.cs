using UnityEngine;
using SurvivalGame.Data;

namespace SurvivalGame.Gameplay.Inventory
{
    /// <summary>
    /// Bộ thao tác Pure C# dùng chung trên mảng InventorySlot[] cho cả Túi đồ (InventoryModel) và Rương (StorageModel):
    /// Cộng dồn stack, hoán đổi/gộp 2 ô, ghi trực tiếp dữ liệu Save và xóa sạch mảng ô.
    /// </summary>
    public static class SlotContainerOps
    {
        public static bool CanMergeStacks(InventorySlot source, InventorySlot target)
        {
            return source != null && target != null
                && !source.IsEmpty && !target.IsEmpty
                && source.item == target.item
                && !(source.item is EquipmentDataSO)
                && !source.HasCustomBuildingState
                && !target.HasCustomBuildingState
                && source.item.maxStack > 1;
        }

        public static int AddItemToSlots(
            InventorySlot[] slots,
            ItemDataSO item,
            int amount,
            int customDurability = -1,
            float buildingHpRatio = 1f,
            bool campfireUnlit = false)
        {
            if (slots == null || item == null || amount <= 0) return amount;

            float normalizedHp = Mathf.Clamp(buildingHpRatio, 0.01f, 1f);
            bool isEquipment = item is EquipmentDataSO;
            bool hasCustomBuildingState = campfireUnlit || normalizedHp < 0.999f;
            bool canStack = !isEquipment && !hasCustomBuildingState && item.maxStack > 1;

            int remaining = amount;

            if (canStack)
            {
                for (int i = 0; i < slots.Length && remaining > 0; i++)
                {
                    if (slots[i].item == item && !slots[i].HasCustomBuildingState && slots[i].quantity < item.maxStack)
                    {
                        int space = item.maxStack - slots[i].quantity;
                        int toAdd = Mathf.Min(space, remaining);
                        slots[i].quantity += toAdd;
                        remaining -= toAdd;
                    }
                }
            }

            for (int i = 0; i < slots.Length && remaining > 0; i++)
            {
                if (slots[i].IsEmpty)
                {
                    int toAdd = (isEquipment || hasCustomBuildingState) ? 1 : Mathf.Min(item.maxStack, remaining);
                    slots[i].item = item;
                    slots[i].quantity = toAdd;
                    slots[i].currentDurability = isEquipment
                        ? (customDurability >= 0 ? customDurability : ((EquipmentDataSO)item).maxDurability)
                        : 0;
                    slots[i].savedBuildingHpRatio = hasCustomBuildingState ? normalizedHp : 1f;
                    slots[i].savedCampfireUnlit = campfireUnlit;
                    remaining -= toAdd;
                }
            }

            return remaining;
        }

        public static bool MergeOrSwap(InventorySlot source, InventorySlot target, bool allowStackMerge = true)
        {
            if (source == null || target == null) return false;
            if (source.IsEmpty && target.IsEmpty) return false;

            if (allowStackMerge && CanMergeStacks(source, target))
            {
                int space = target.item.maxStack - target.quantity;
                if (space > 0)
                {
                    int moved = Mathf.Min(space, source.quantity);
                    target.quantity += moved;
                    source.quantity -= moved;
                    if (source.quantity <= 0) source.Clear();
                    return true;
                }
            }

            InventorySlot temp = new InventorySlot();
            temp.CopyFrom(source);
            source.CopyFrom(target);
            target.CopyFrom(temp);
            return true;
        }

        public static void SetSlotValueDirect(
            InventorySlot target,
            ItemDataSO item,
            int quantity,
            int durability,
            float buildingHpRatio = 1f,
            bool campfireUnlit = false)
        {
            if (target == null || item == null || quantity <= 0) return;

            float normalizedHp = buildingHpRatio > 0.001f ? Mathf.Clamp(buildingHpRatio, 0.01f, 1f) : 1f;
            bool hasCustomBuildingState = campfireUnlit || normalizedHp < 0.999f;

            target.item = item;
            target.quantity = (item is EquipmentDataSO || hasCustomBuildingState) ? 1 : quantity;
            target.currentDurability = (item is EquipmentDataSO) ? durability : 0;
            target.savedBuildingHpRatio = hasCustomBuildingState ? normalizedHp : 1f;
            target.savedCampfireUnlit = campfireUnlit;
        }

        public static void ClearSlots(InventorySlot[] slots)
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
                slots[i]?.Clear();
        }
    }
}

