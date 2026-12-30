using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;

namespace SurvivalGame.Gameplay.Inventory
{
    public class InventoryModel
    {
        public const int DefaultCapacity = 32;
        public const int HotbarSize = 8;
        public const int ArmorSlotIndex = 32;
        public const int ShoesSlotIndex = 33;

        private readonly InventorySlot[] _slots;
        private readonly InventorySlot _armorSlot = new InventorySlot();
        private readonly InventorySlot _shoesSlot = new InventorySlot();

        public int Capacity => _slots.Length;
        public int SelectedHotbarIndex { get; private set; }
        public InventorySlot SelectedSlot => _slots[SelectedHotbarIndex];
        public InventorySlot ArmorSlot => _armorSlot;
        public InventorySlot ShoesSlot => _shoesSlot;

        public InventoryModel(int capacity = DefaultCapacity)
        {
            _slots = new InventorySlot[capacity];
            for (int i = 0; i < capacity; i++)
                _slots[i] = new InventorySlot();
        }

        public static bool IsEquipmentSlotIndex(int index)
        {
            return index == ArmorSlotIndex || index == ShoesSlotIndex;
        }

        public InventorySlot GetSlot(int index)
        {
            if (index == ArmorSlotIndex) return _armorSlot;
            if (index == ShoesSlotIndex) return _shoesSlot;
            if (index < 0 || index >= _slots.Length) return null;
            return _slots[index];
        }

        public void NotifyInventoryChanged()
        {
            GameEvents.RaiseInventoryChanged();
        }

        public float GetArmorMaxHpBonus()
        {
            if (_armorSlot.IsEmpty) return 0f;
            return _armorSlot.item is EquipmentDataSO eq && eq.slotType == EquipmentSlotType.Armor
                ? Mathf.Max(0f, eq.powerOrDefense)
                : 0f;
        }

        public float GetShoesMoveSpeedBonus()
        {
            if (_shoesSlot.IsEmpty) return 0f;
            return _shoesSlot.item is EquipmentDataSO eq && eq.slotType == EquipmentSlotType.Shoes
                ? Mathf.Max(0f, eq.moveSpeedBonus)
                : 0f;
        }

        public int AddItem(
            ItemDataSO item,
            int amount,
            int customDurability = -1,
            float buildingHpRatio = 1f,
            bool campfireUnlit = false)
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
                        ? (customDurability >= 0 ? customDurability : ((EquipmentDataSO)item).maxDurability)
                        : 0;
                    _slots[i].savedBuildingHpRatio = hasCustomBuildingState ? normalizedHp : 1f;
                    _slots[i].savedCampfireUnlit = campfireUnlit;
                    remaining -= toAdd;
                }
            }

            if (remaining != amount)
                GameEvents.RaiseInventoryChanged();

            return remaining;
        }

        public int GetItemCount(ItemDataSO item)
        {
            if (item == null) return 0;
            int total = 0;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].item == item) total += _slots[i].quantity;
            }
            return total;
        }

        public bool HasEnough(ItemDataSO item, int amount) => GetItemCount(item) >= amount;

        public bool RemoveItem(ItemDataSO item, int amount)
        {
            if (item == null || amount <= 0) return true;
            if (!HasEnough(item, amount)) return false;

            int remaining = amount;
            for (int i = _slots.Length - 1; i >= 0 && remaining > 0; i--)
            {
                if (_slots[i].item == item)
                {
                    int take = Mathf.Min(_slots[i].quantity, remaining);
                    _slots[i].quantity -= take;
                    remaining -= take;
                    if (_slots[i].quantity <= 0) _slots[i].Clear();
                }
            }

            GameEvents.RaiseInventoryChanged();
            return true;
        }

        public bool ConsumeFromSlot(int slotIndex, int amount = 1)
        {
            if (slotIndex < 0 || slotIndex >= _slots.Length || amount <= 0) return false;

            InventorySlot slot = _slots[slotIndex];
            if (slot.IsEmpty || slot.quantity < amount) return false;

            slot.quantity -= amount;
            if (slot.quantity <= 0) slot.Clear();

            GameEvents.RaiseInventoryChanged();
            return true;
        }

        public void SelectHotbarSlot(int index)
        {
            int clamped = Mathf.Clamp(index, 0, HotbarSize - 1);
            if (clamped == SelectedHotbarIndex) return;

            SelectedHotbarIndex = clamped;
            GameEvents.RaiseHotbarSelectionChanged(SelectedHotbarIndex);
        }

        public void DamageSelectedTool(int amount = 1)
        {
            InventorySlot slot = SelectedSlot;
            if (slot == null || slot.IsEmpty || !(slot.item is EquipmentDataSO)) return;

            slot.currentDurability -= amount;
            if (slot.currentDurability <= 0)
            {
                string brokenName = !string.IsNullOrEmpty(slot.item.displayName) ? slot.item.displayName : "Công cụ";
                slot.Clear();
                GameEvents.RaiseHudToast($"{brokenName} đã bị hỏng!", isWarning: true);
                AudioEvents.RaiseSfx(SfxType.ResourceDepleted, 0.75f);
            }

            GameEvents.RaiseInventoryChanged();
        }

        public void DamageEquippedArmor(int amount = 1)
        {
            if (amount <= 0 || _armorSlot.IsEmpty || !(_armorSlot.item is EquipmentDataSO eq) || eq.maxDurability <= 0)
                return;

            _armorSlot.currentDurability -= amount;
            if (_armorSlot.currentDurability <= 0)
            {
                string brokenName = !string.IsNullOrEmpty(eq.displayName) ? eq.displayName : "Áo giáp";
                _armorSlot.Clear();
                GameEvents.RaiseHudToast($"{brokenName} đã bị vỡ!", isWarning: true);
                AudioEvents.RaiseSfx(SfxType.ResourceDepleted, 0.85f);
            }

            GameEvents.RaiseEquipmentChanged();
            GameEvents.RaiseInventoryChanged();
        }

        public bool CanRepairSlot(int slotIndex)
        {
            InventorySlot slot = GetSlot(slotIndex);
            if (slot == null || slot.IsEmpty) return false;
            if (!(slot.item is EquipmentDataSO eq)) return false;
            if (!eq.canRepairAtAnvil || eq.maxDurability <= 0 || slot.currentDurability >= eq.maxDurability)
                return false;

            if (eq.repairIngredients != null)
            {
                for (int i = 0; i < eq.repairIngredients.Count; i++)
                {
                    RecipeIngredient ing = eq.repairIngredients[i];
                    if (ing.item != null && ing.amount > 0 && !HasEnough(ing.item, ing.amount))
                        return false;
                }
            }

            return true;
        }

        public bool TryRepairSlot(int slotIndex)
        {
            if (!CanRepairSlot(slotIndex)) return false;

            InventorySlot slot = GetSlot(slotIndex);
            EquipmentDataSO eq = (EquipmentDataSO)slot.item;

            if (eq.repairIngredients != null)
            {
                for (int i = 0; i < eq.repairIngredients.Count; i++)
                {
                    RecipeIngredient ing = eq.repairIngredients[i];
                    if (ing.item != null && ing.amount > 0)
                        RemoveItem(ing.item, ing.amount);
                }
            }

            slot.currentDurability = eq.maxDurability;
            GameEvents.RaiseInventoryChanged();
            if (IsEquipmentSlotIndex(slotIndex))
                GameEvents.RaiseEquipmentChanged();

            return true;
        }

        public bool TryEquipFromInventory(int inventoryIndex)
        {
            if (inventoryIndex < 0 || inventoryIndex >= _slots.Length) return false;

            InventorySlot source = _slots[inventoryIndex];
            if (source.IsEmpty || !(source.item is EquipmentDataSO eq)) return false;

            int targetEquipIndex = eq.slotType == EquipmentSlotType.Armor ? ArmorSlotIndex
                                 : eq.slotType == EquipmentSlotType.Shoes ? ShoesSlotIndex
                                 : -1;

            if (targetEquipIndex < 0) return false;
            return SwapOrMergeSlots(inventoryIndex, targetEquipIndex);
        }

        public bool TryUnequipToInventory(int equipSlotIndex)
        {
            if (!IsEquipmentSlotIndex(equipSlotIndex)) return false;

            InventorySlot equipSlot = GetSlot(equipSlotIndex);
            if (equipSlot == null || equipSlot.IsEmpty) return false;

            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].IsEmpty)
                    return SwapOrMergeSlots(equipSlotIndex, i);
            }

            return false;
        }

        public bool SwapOrMergeSlots(int indexA, int indexB)
        {
            if (indexA == indexB) return false;

            InventorySlot a = GetSlot(indexA);
            InventorySlot b = GetSlot(indexB);
            if (a == null || b == null) return false;
            if (a.IsEmpty && b.IsEmpty) return false;

            bool involvesEquipment = IsEquipmentSlotIndex(indexA) || IsEquipmentSlotIndex(indexB);

            if (involvesEquipment)
            {
                if (!CanSlotAcceptItem(indexA, b.item) || !CanSlotAcceptItem(indexB, a.item))
                    return false;
            }

            bool canMerge = !involvesEquipment
                && !a.IsEmpty && !b.IsEmpty
                && a.item == b.item
                && !(a.item is EquipmentDataSO)
                && !a.HasCustomBuildingState
                && !b.HasCustomBuildingState
                && a.item.maxStack > 1;

            if (canMerge)
            {
                int space = b.item.maxStack - b.quantity;
                if (space > 0)
                {
                    int moved = Mathf.Min(space, a.quantity);
                    b.quantity += moved;
                    a.quantity -= moved;
                    if (a.quantity <= 0) a.Clear();
                    GameEvents.RaiseInventoryChanged();
                    return true;
                }
            }

            InventorySlot temp = new InventorySlot();
            temp.CopyFrom(a);
            a.CopyFrom(b);
            b.CopyFrom(temp);

            GameEvents.RaiseInventoryChanged();
            if (involvesEquipment)
                GameEvents.RaiseEquipmentChanged();

            return true;
        }

        public bool SplitHalfSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _slots.Length) return false;

            InventorySlot source = _slots[slotIndex];
            if (source.IsEmpty || source.quantity < 2 || source.item is EquipmentDataSO || source.HasCustomBuildingState)
                return false;

            int emptyIndex = -1;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].IsEmpty)
                {
                    emptyIndex = i;
                    break;
                }
            }

            if (emptyIndex < 0) return false;

            int splitAmount = source.quantity / 2;
            source.quantity -= splitAmount;

            _slots[emptyIndex].item = source.item;
            _slots[emptyIndex].quantity = splitAmount;
            _slots[emptyIndex].currentDurability = 0;
            _slots[emptyIndex].savedBuildingHpRatio = 1f;
            _slots[emptyIndex].savedCampfireUnlit = false;

            GameEvents.RaiseInventoryChanged();
            return true;
        }

        public bool DeleteSlot(int slotIndex)
        {
            InventorySlot slot = GetSlot(slotIndex);
            if (slot == null || slot.IsEmpty) return false;

            slot.Clear();
            GameEvents.RaiseInventoryChanged();
            if (IsEquipmentSlotIndex(slotIndex))
                GameEvents.RaiseEquipmentChanged();

            return true;
        }

        public void ClearAll(bool broadcast = false)
        {
            for (int i = 0; i < _slots.Length; i++)
                _slots[i].Clear();

            _armorSlot.Clear();
            _shoesSlot.Clear();

            if (broadcast)
            {
                GameEvents.RaiseInventoryChanged();
                GameEvents.RaiseEquipmentChanged();
            }
        }

        public void SetSlotDirect(
            int index,
            ItemDataSO item,
            int quantity,
            int durability,
            float buildingHpRatio = 1f,
            bool campfireUnlit = false)
        {
            InventorySlot target = GetSlot(index);
            if (target == null || item == null || quantity <= 0) return;

            if (IsEquipmentSlotIndex(index) && !CanSlotAcceptItem(index, item))
                return;

            float normalizedHp = buildingHpRatio > 0.001f ? Mathf.Clamp(buildingHpRatio, 0.01f, 1f) : 1f;
            bool hasCustomBuildingState = campfireUnlit || normalizedHp < 0.999f;

            target.item = item;
            target.quantity = (item is EquipmentDataSO || hasCustomBuildingState) ? 1 : quantity;
            target.currentDurability = (item is EquipmentDataSO) ? durability : 0;
            target.savedBuildingHpRatio = hasCustomBuildingState ? normalizedHp : 1f;
            target.savedCampfireUnlit = campfireUnlit;
        }

        public void RestoreSelectedHotbar(int index)
        {
            SelectedHotbarIndex = Mathf.Clamp(index, 0, HotbarSize - 1);
            GameEvents.RaiseInventoryChanged();
            GameEvents.RaiseEquipmentChanged();
            GameEvents.RaiseHotbarSelectionChanged(SelectedHotbarIndex);
        }

        private static bool CanSlotAcceptItem(int slotIndex, ItemDataSO item)
        {
            if (item == null) return true;

            if (slotIndex == ArmorSlotIndex)
                return item is EquipmentDataSO armor && armor.slotType == EquipmentSlotType.Armor;

            if (slotIndex == ShoesSlotIndex)
                return item is EquipmentDataSO shoes && shoes.slotType == EquipmentSlotType.Shoes;

            return true;
        }
    }
}