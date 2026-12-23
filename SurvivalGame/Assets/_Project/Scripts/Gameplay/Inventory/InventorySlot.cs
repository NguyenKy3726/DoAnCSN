using System;
using UnityEngine;
using SurvivalGame.Data;

namespace SurvivalGame.Gameplay.Inventory
{
    [Serializable]
    public class InventorySlot
    {
        public ItemDataSO item;
        public int quantity;
        public int currentDurability;

        // Trạng thái bảo toàn sau khi tháo dỡ công trình (FS-34 / D-14)
        public float savedBuildingHpRatio = 1f;
        public bool savedCampfireUnlit;

        public bool IsEmpty => item == null || quantity <= 0;

        /// <summary>
        /// True nếu đây là BuildingKit đang giữ trạng thái riêng (bị mất HP hoặc Campfire ở trạng thái Tắt lửa)
        /// -> không cộng dồn chung với BuildingKit mới nguyên 100% HP để chống lợi dụng hồi máu/lửa miễn phí.
        /// </summary>
        public bool HasCustomBuildingState => !IsEmpty && (savedCampfireUnlit || savedBuildingHpRatio < 0.999f);

        public void CopyFrom(InventorySlot other)
        {
            if (other == null || other.IsEmpty)
            {
                Clear();
                return;
            }

            item = other.item;
            quantity = other.quantity;
            currentDurability = other.currentDurability;
            savedBuildingHpRatio = Mathf.Clamp(other.savedBuildingHpRatio, 0.01f, 1f);
            savedCampfireUnlit = other.savedCampfireUnlit;
        }

        public void Clear()
        {
            item = null;
            quantity = 0;
            currentDurability = 0;
            savedBuildingHpRatio = 1f;
            savedCampfireUnlit = false;
        }
    }
}