using UnityEngine;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tiện ích dùng chung chuyển đổi trạng thái InventorySlot sang chuỗi hiển thị trên ô UI (Hotbar, Ba lô, Rương).
    /// </summary>
    public static class SlotViewDataMapper
    {
        public static string FormatSlotBadge(InventorySlot slot)
        {
            if (slot == null || slot.IsEmpty) return string.Empty;
            if (slot.savedCampfireUnlit) return "Tắt";
            if (slot.savedBuildingHpRatio < 0.999f) return $"{Mathf.RoundToInt(slot.savedBuildingHpRatio * 100f)}%";
            if (slot.item is EquipmentDataSO eq && eq.maxDurability > 0) return slot.currentDurability.ToString();
            return slot.quantity > 1 ? slot.quantity.ToString() : string.Empty;
        }

        public static string FormatSelectedHotbarTitle(InventorySlot selectedSlot)
        {
            if (selectedSlot == null || selectedSlot.IsEmpty) return "Tay không";

            string label = selectedSlot.item.displayName;
            if (selectedSlot.savedCampfireUnlit)
                label += " (Tắt lửa)";
            else if (selectedSlot.savedBuildingHpRatio < 0.999f)
                label += $" ({Mathf.RoundToInt(selectedSlot.savedBuildingHpRatio * 100f)}% HP)";

            return label;
        }
    }
}

