using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;

namespace SurvivalGame.Gameplay.Inventory
{
    public class InventoryModel
    {
        public const int DefaultCapacity = 32;
        public const int HotbarSize = 8;

        private readonly InventorySlot[] _slots;

        public int Capacity => _slots.Length;
        public int SelectedHotbarIndex { get; private set; }
        public InventorySlot SelectedSlot => _slots[SelectedHotbarIndex];

        public InventoryModel(int capacity = DefaultCapacity)
        {
            _slots = new InventorySlot[capacity];
            for (int i = 0; i < capacity; i++)
            {
                _slots[i] = new InventorySlot();
            }
        }

        public InventorySlot GetSlot(int index)
        {
            if (index < 0 || index >= _slots.Length) return null;
            return _slots[index];
        }

        // Trả về số lượng còn dư nếu túi đầy (0 = nhặt hết thành công)
        public int AddItem(ItemDataSO item, int amount, int customDurability = -1)
        {
            if (item == null || amount <= 0) return amount;

            int remaining = amount;
            bool isEquipment = item is EquipmentDataSO;

            // 1. Cộng dồn vào ô đã có cùng vật phẩm (nếu không phải trang bị có độ bền riêng)
            if (!isEquipment && item.maxStack > 1)
            {
                for (int i = 0; i < _slots.Length && remaining > 0; i++)
                {
                    if (_slots[i].item == item && _slots[i].quantity < item.maxStack)
                    {
                        int space = item.maxStack - _slots[i].quantity;
                        int toAdd = Mathf.Min(space, remaining);
                        _slots[i].quantity += toAdd;
                        remaining -= toAdd;
                    }
                }
            }

            // 2. Xếp phần còn lại vào các ô trống
            for (int i = 0; i < _slots.Length && remaining > 0; i++)
            {
                if (_slots[i].IsEmpty)
                {
                    int toAdd = isEquipment ? 1 : Mathf.Min(item.maxStack, remaining);
                    _slots[i].item = item;
                    _slots[i].quantity = toAdd;
                    _slots[i].currentDurability = isEquipment
                        ? (customDurability >= 0 ? customDurability : ((EquipmentDataSO)item).maxDurability)
                        : 0;
                    remaining -= toAdd;
                }
            }

            if (remaining != amount)
            {
                GameEvents.RaiseInventoryChanged();
            }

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
        /// <summary>
        /// Tiêu hao đúng số lượng từ 1 ô chỉ định (dùng cho Hotbar ăn/uống hoặc đặt BuildingKit).
        /// </summary>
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
                slot.Clear();
            }
            GameEvents.RaiseInventoryChanged();
        }
        /// <summary>
        /// Đổi chỗ hoặc cộng dồn 2 ô bất kỳ trong túi 32 ô (dùng cho bảng Ba lô & Hotbar).
        /// </summary>
        public bool SwapOrMergeSlots(int indexA, int indexB)
        {
            if (indexA == indexB || indexA < 0 || indexB < 0 || indexA >= _slots.Length || indexB >= _slots.Length)
                return false;

            InventorySlot a = _slots[indexA];
            InventorySlot b = _slots[indexB];
            if (a.IsEmpty && b.IsEmpty) return false;

            // Gộp stack nếu cùng loại và không phải trang bị có độ bền riêng
            if (!a.IsEmpty && !b.IsEmpty && a.item == b.item && !(a.item is EquipmentDataSO) && a.item.maxStack > 1)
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

            // Đổi chỗ 2 ô
            ItemDataSO tmpItem = a.item;
            int tmpQty = a.quantity;
            int tmpDur = a.currentDurability;

            a.item = b.item;
            a.quantity = b.quantity;
            a.currentDurability = b.currentDurability;

            b.item = tmpItem;
            b.quantity = tmpQty;
            b.currentDurability = tmpDur;

            GameEvents.RaiseInventoryChanged();
            return true;
        }

        /// <summary>
        /// Nút "1/2": chia đôi số lượng ở ô đang chọn sang ô trống đầu tiên trong túi 32 ô.
        /// </summary>
        public bool SplitHalfSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _slots.Length) return false;

            InventorySlot source = _slots[slotIndex];
            if (source.IsEmpty || source.quantity < 2 || source.item is EquipmentDataSO)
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

            GameEvents.RaiseInventoryChanged();
            return true;
        }

        /// <summary>
        /// Nút Thùng rác: xóa sạch vật phẩm trong ô đang chọn.
        /// </summary>
        public bool DeleteSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _slots.Length) return false;
            if (_slots[slotIndex].IsEmpty) return false;

            _slots[slotIndex].Clear();
            GameEvents.RaiseInventoryChanged();
            return true;
        }
        public void ClearAll(bool broadcast = false)
        {
            for (int i = 0; i < _slots.Length; i++)
                _slots[i].Clear();

            if (broadcast) GameEvents.RaiseInventoryChanged();
        }

        public void SetSlotDirect(int index, ItemDataSO item, int quantity, int durability)
        {
            if (index < 0 || index >= _slots.Length || item == null || quantity <= 0) return;

            _slots[index].item = item;
            _slots[index].quantity = quantity;
            _slots[index].currentDurability = (item is EquipmentDataSO) ? durability : 0;
        }

        public void RestoreSelectedHotbar(int index)
        {
            SelectedHotbarIndex = Mathf.Clamp(index, 0, HotbarSize - 1);
            GameEvents.RaiseInventoryChanged();
            GameEvents.RaiseHotbarSelectionChanged(SelectedHotbarIndex);
        }
    }
}