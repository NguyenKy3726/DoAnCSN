using System;
using UnityEngine;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Survival;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Pure C# Model quản lý hàng đợi lọc Nước bẩn -> Nước sạch (chuẩn kiến trúc MVP).
    /// </summary>
    public class WaterPurifierModel
    {
        public ItemDataSO InputItem { get; }
        public ItemDataSO OutputItem { get; }
        public int MaxQueue { get; }
        public float PurifyDuration { get; }
        public float DirectThirstRestore { get; }

        public int PendingInputCount { get; private set; }
        public int CompletedOutputCount { get; private set; }
        public float CurrentTimer { get; private set; }

        public int TotalUsedSlots => PendingInputCount + CompletedOutputCount;
        public bool IsProcessing => PendingInputCount > 0 && CompletedOutputCount < MaxQueue;
        public float NormalizedProgress => IsProcessing && PurifyDuration > 0f
            ? Mathf.Clamp01(CurrentTimer / PurifyDuration)
            : 0f;

        public event Action OnStateChanged;

        public WaterPurifierModel(
            ItemDataSO inputItem,
            ItemDataSO outputItem,
            int maxQueue,
            float purifyDuration,
            float directThirstRestore)
        {
            InputItem = inputItem;
            OutputItem = outputItem;
            MaxQueue = Mathf.Max(1, maxQueue);
            PurifyDuration = Mathf.Max(0.2f, purifyDuration);
            DirectThirstRestore = Mathf.Max(0f, directThirstRestore);
        }

        public void Tick(float deltaTime)
        {
            if (!IsProcessing)
            {
                CurrentTimer = 0f;
                return;
            }

            CurrentTimer += deltaTime;
            if (CurrentTimer >= PurifyDuration)
            {
                CurrentTimer -= PurifyDuration;
                PendingInputCount--;
                CompletedOutputCount++;

                if (!IsProcessing)
                    CurrentTimer = 0f;

                OnStateChanged?.Invoke();
            }
        }

        public bool CanEnqueue(InventoryModel inventory)
        {
            if (TotalUsedSlots >= MaxQueue) return false;
            if (InputItem == null) return true;
            return inventory != null && inventory.HasEnough(InputItem, 1);
        }

        public bool TryEnqueue(InventoryModel inventory)
        {
            if (!CanEnqueue(inventory)) return false;

            if (InputItem != null && !inventory.RemoveItem(InputItem, 1))
                return false;

            PendingInputCount++;
            OnStateChanged?.Invoke();
            return true;
        }

        public bool CanCollect() => CompletedOutputCount > 0 && OutputItem != null;

        public int TryCollectAll(InventoryModel inventory)
        {
            if (!CanCollect() || inventory == null) return 0;

            int before = CompletedOutputCount;
            int remaining = inventory.AddItem(OutputItem, CompletedOutputCount);
            CompletedOutputCount = remaining;

            int collected = before - remaining;
            if (collected > 0)
                OnStateChanged?.Invoke();

            return collected;
        }

        public bool CanDrinkDirect() => CompletedOutputCount > 0;

        public bool TryDrinkDirect(SurvivalStatsModel survival)
        {
            if (!CanDrinkDirect() || survival == null) return false;

            CompletedOutputCount--;
            survival.ModifyThirst(DirectThirstRestore);
            OnStateChanged?.Invoke();
            return true;
        }
        public void RestoreState(int pendingInput, int completedOutput, float currentTimer)
        {
            PendingInputCount = Mathf.Max(0, pendingInput);
            CompletedOutputCount = Mathf.Clamp(completedOutput, 0, MaxQueue);
            CurrentTimer = Mathf.Clamp(currentTimer, 0f, PurifyDuration);
            OnStateChanged?.Invoke();
        }
    }
}