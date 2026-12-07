using System;
using SurvivalGame.Data;

namespace SurvivalGame.Gameplay.Inventory
{
    [Serializable]
    public class InventorySlot
    {
        public ItemDataSO item;
        public int quantity;
        public int currentDurability;

        public bool IsEmpty => item == null || quantity <= 0;

        public void Clear()
        {
            item = null;
            quantity = 0;
            currentDurability = 0;
        }
    }
}