using System;
using UnityEngine;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Pure C# Model quản lý Máy lọc nước chuẩn D-19 (Strict MVP):
    /// - Kho nước thô đầu vào VÔ HẠN; đổ Chai/Xô nước bẩn trả ngay vỏ rỗng về túi.
    /// - Lọc tốc độ 2 đv/s thành mẻ tối đa 10 đv nước sạch rồi tạm dừng;
    ///   CHỈ lọc tiếp mẻ kế tiếp khi ngăn nước sạch rút cạn về 0.
    /// - Lấy nước sạch có 2 tùy chọn: Chai (1 đv) hoặc Xô (2 đv), đổi vỏ rỗng -> đầy nước sạch.
    /// </summary>
    public class WaterPurifierModel
    {
        public ItemDataSO BottleEmptyItem { get; }
        public ItemDataSO BottleDirtyItem { get; }
        public ItemDataSO BottleCleanItem { get; }
        public ItemDataSO BucketEmptyItem { get; }
        public ItemDataSO BucketDirtyItem { get; }
        public ItemDataSO BucketCleanItem { get; }

        public int BatchSize { get; }
        public float UnitsPerSecond { get; }

        public int RawWaterUnits { get; private set; }
        public int CleanWaterUnits { get; private set; }
        public float CurrentTimer { get; private set; }
        public bool IsWaitingForDrain { get; private set; }

        public int BottleUnitCost => BottleDirtyItem != null && BottleDirtyItem.waterUnits > 0 ? BottleDirtyItem.waterUnits : 1;
        public int BucketUnitCost => BucketDirtyItem != null && BucketDirtyItem.waterUnits > 0 ? BucketDirtyItem.waterUnits : 2;

        public bool IsFiltering => !IsWaitingForDrain && RawWaterUnits > 0 && CleanWaterUnits < BatchSize;
        public float CleanFillRatio => BatchSize > 0 ? Mathf.Clamp01(CleanWaterUnits / (float)BatchSize) : 0f;
        public float CurrentUnitProgress => IsFiltering ? Mathf.Clamp01(CurrentTimer) : 0f;

        public event Action OnStateChanged;

        public WaterPurifierModel(
            ItemDataSO bottleEmpty,
            ItemDataSO bottleDirty,
            ItemDataSO bottleClean,
            ItemDataSO bucketEmpty,
            ItemDataSO bucketDirty,
            ItemDataSO bucketClean,
            int batchSize,
            float unitsPerSecond)
        {
            BottleEmptyItem = bottleEmpty;
            BottleDirtyItem = bottleDirty;
            BottleCleanItem = bottleClean;
            BucketEmptyItem = bucketEmpty;
            BucketDirtyItem = bucketDirty;
            BucketCleanItem = bucketClean;
            BatchSize = Mathf.Max(1, batchSize);
            UnitsPerSecond = Mathf.Max(0.1f, unitsPerSecond);
        }

        public void Tick(float deltaTime)
        {
            if (IsWaitingForDrain)
            {
                CurrentTimer = 0f;
                return;
            }

            if (CleanWaterUnits >= BatchSize)
            {
                IsWaitingForDrain = true;
                CurrentTimer = 0f;
                OnStateChanged?.Invoke();
                return;
            }

            if (RawWaterUnits <= 0)
            {
                CurrentTimer = 0f;
                return;
            }

            CurrentTimer += deltaTime * UnitsPerSecond;
            bool changed = false;

            while (CurrentTimer >= 1f && RawWaterUnits > 0 && CleanWaterUnits < BatchSize)
            {
                CurrentTimer -= 1f;
                RawWaterUnits--;
                CleanWaterUnits++;
                changed = true;

                if (CleanWaterUnits >= BatchSize)
                {
                    IsWaitingForDrain = true;
                    CurrentTimer = 0f;
                    break;
                }
            }

            if (changed)
                OnStateChanged?.Invoke();
        }

        /// <summary>
        /// Đổ 1 Chai nước bẩn (+1 đv) hoặc 1 Xô nước bẩn (+2 đv) từ ô chỉ định vào kho thô VÔ HẠN,
        /// và lập tức trả lại vỏ rỗng tương ứng về túi đồ.
        /// </summary>
        public bool TryPourFromSlot(InventoryModel inv, int slotIndex)
        {
            if (inv == null) return false;

            InventorySlot slot = inv.GetSlot(slotIndex);
            if (slot == null || slot.IsEmpty) return false;

            int addUnits;
            ItemDataSO returnEmpty;

            if (BottleDirtyItem != null && slot.item == BottleDirtyItem)
            {
                addUnits = BottleUnitCost;
                returnEmpty = BottleEmptyItem;
            }
            else if (BucketDirtyItem != null && slot.item == BucketDirtyItem)
            {
                addUnits = BucketUnitCost;
                returnEmpty = BucketEmptyItem;
            }
            else
            {
                return false;
            }

            if (!inv.ConsumeFromSlot(slotIndex, 1)) return false;

            RawWaterUnits += addUnits;
            if (returnEmpty != null)
                inv.AddItem(returnEmpty, 1);

            OnStateChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Hỗ trợ click trực tiếp vào bình "Drag Here" để đổ nhanh 1 Chai hoặc Xô nước bẩn đầu tiên trong túi.
        /// </summary>
        public bool TryPourFirstDirtyFromInventory(InventoryModel inv)
        {
            if (inv == null) return false;

            for (int i = 0; i < inv.Capacity; i++)
            {
                InventorySlot s = inv.GetSlot(i);
                if (s == null || s.IsEmpty) continue;

                if ((BottleDirtyItem != null && s.item == BottleDirtyItem) ||
                    (BucketDirtyItem != null && s.item == BucketDirtyItem))
                {
                    return TryPourFromSlot(inv, i);
                }
            }

            return false;
        }

        public bool CanTakeWater(InventoryModel inv, bool useBucket)
        {
            if (inv == null) return false;

            int cost = useBucket ? BucketUnitCost : BottleUnitCost;
            ItemDataSO emptyItem = useBucket ? BucketEmptyItem : BottleEmptyItem;
            ItemDataSO cleanItem = useBucket ? BucketCleanItem : BottleCleanItem;

            return emptyItem != null && cleanItem != null
                && CleanWaterUnits >= cost
                && inv.HasEnough(emptyItem, 1);
        }

        /// <summary>
        /// Lấy nước sạch bằng Chai (1 đv) hoặc Xô (2 đv): đổi 1 vỏ rỗng -> 1 vật chứa đầy nước sạch.
        /// Nếu rút sạch về 0/10, mở khóa lọc tự động mẻ tiếp theo ngay lập tức.
        /// </summary>
        public bool TryTakeWater(InventoryModel inv, bool useBucket)
        {
            if (!CanTakeWater(inv, useBucket)) return false;

            int cost = useBucket ? BucketUnitCost : BottleUnitCost;
            ItemDataSO emptyItem = useBucket ? BucketEmptyItem : BottleEmptyItem;
            ItemDataSO cleanItem = useBucket ? BucketCleanItem : BottleCleanItem;

            if (!inv.RemoveItem(emptyItem, 1)) return false;

            int leftover = inv.AddItem(cleanItem, 1);
            if (leftover > 0)
            {
                // Túi đầy không thể chứa nước sạch -> hoàn lại vỏ rỗng
                inv.AddItem(emptyItem, 1);
                return false;
            }

            CleanWaterUnits = Mathf.Max(0, CleanWaterUnits - cost);
            if (CleanWaterUnits == 0)
            {
                IsWaitingForDrain = false;
            }

            OnStateChanged?.Invoke();
            return true;
        }

        public void RestoreState(int rawWaterUnits, int cleanWaterUnits, float currentTimer, bool waitingForDrain)
        {
            RawWaterUnits = Mathf.Max(0, rawWaterUnits);
            CleanWaterUnits = Mathf.Clamp(cleanWaterUnits, 0, BatchSize);
            CurrentTimer = Mathf.Clamp01(currentTimer);
            IsWaitingForDrain = waitingForDrain || (CleanWaterUnits >= BatchSize);
            OnStateChanged?.Invoke();
        }
    }
}