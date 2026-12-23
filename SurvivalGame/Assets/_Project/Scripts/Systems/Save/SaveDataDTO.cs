using System;
using System.Collections.Generic;
using SurvivalGame.Core;

namespace SurvivalGame.Systems.Save
{
    [Serializable]
    public class GameSaveData
    {
        public int saveVersion = 1;
        public string savedAtUtc;

        // --- Dữ liệu Meta dùng chung (bảo toàn kể cả khi Game Over) ---
        public int globalSP;
        public List<string> unlockedPetIds = new List<string>();
        public string selectedPetId = string.Empty;

        // --- Trạng thái ván đang sống ---
        public bool hasActiveMatch;
        public MatchSaveData activeMatch = new MatchSaveData();
    }

    [Serializable]
    public class MatchSaveData
    {
        // Ngày, Giờ & Thời tiết
        public int currentDay = 1;
        public float timeInHours = 5f;
        public WeatherState weatherState = WeatherState.Clear;
        public int daysUntilNextRain = 4;
        public float remainingRainSeconds;

        // Vị trí & 5 chỉ số sinh tồn của Player
        public float playerX;
        public float playerY;
        public float currentHP = 150f;
        public float currentHunger = 150f;
        public float currentThirst = 150f;
        public float currentTemperature = 150f;
        public float currentHygiene;

        // Túi đồ 32 ô + Hotbar + 2 ô Trang bị (Giáp & Giày)
        public int selectedHotbarIndex;
        public List<SlotSaveData> inventorySlots = new List<SlotSaveData>();
        public SlotSaveData equippedArmor;
        public SlotSaveData equippedShoes;

        // Toàn bộ công trình đã xây trên lưới 1x1
        public List<BuildingSaveData> buildings = new List<BuildingSaveData>();

        // Dung lượng nước còn lại của từng hồ đang vơi/cạn
        public List<LakeSaveData> lakes = new List<LakeSaveData>();
    }

    [Serializable]
    public class SlotSaveData
    {
        public int slotIndex;
        public string itemId;
        public int quantity;
        public int currentDurability;
    }

    [Serializable]
    public class BuildingSaveData
    {
        public string buildingId;
        public int cellX;
        public int cellY;
        public float hpRatio = 1f;

        // Trạng thái riêng cho Campfire, WaterPurifier & Sapling
        public bool isCampfireLit = true;
        public float campfireRemainingDays = -1f;
        public int purifierPendingInput;
        public int purifierCompletedOutput;
        public float purifierTimer;
        public bool purifierWaitingForDrain;
        public int saplingDaysGrown;
    }

    [Serializable]
    public class LakeSaveData
    {
        public string lakeId;
        public int currentUnits;
    }
}