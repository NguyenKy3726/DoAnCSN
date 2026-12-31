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

        public int globalSP;
        public List<string> unlockedPetIds = new List<string>();
        public string selectedPetId = string.Empty;
        public List<string> unlockedCharacterIds = new List<string>();
        public string selectedCharacterId = string.Empty;

        public bool hasActiveMatch;
        public MatchSaveData activeMatch = new MatchSaveData();
    }

    [Serializable]
    public class MatchSaveData
    {
        public string matchCharacterId = string.Empty;
        public string matchPetId = string.Empty;
        public bool hasMatchPetSelection;

        public int currentDay = 1;
        public float timeInHours = 5f;
        public WeatherState weatherState = WeatherState.Clear;
        public int daysUntilNextRain = 4;
        public float remainingRainSeconds;

        public float playerX;
        public float playerY;
        public float currentHP = 150f;
        public float currentHunger = 150f;
        public float currentThirst = 150f;
        public float currentTemperature = 150f;
        public float currentHygiene;

        public int selectedHotbarIndex;
        public List<SlotSaveData> inventorySlots = new List<SlotSaveData>();
        public SlotSaveData equippedArmor;
        public SlotSaveData equippedShoes;

        public List<BuildingSaveData> buildings = new List<BuildingSaveData>();
        public List<LakeSaveData> lakes = new List<LakeSaveData>();

        // Trạng thái Mỏ tài nguyên (gồm cây trồng từ Sapling) & 70 Động vật trên Đảo 12x (Bước 12.5c)
        public bool hasWorldEntitiesSnapshot;
        public List<ResourceNodeSaveData> resourceNodes = new List<ResourceNodeSaveData>();
        public List<AnimalSaveData> animals = new List<AnimalSaveData>();
    }

    [Serializable]
    public class SlotSaveData
    {
        public int slotIndex;
        public string itemId;
        public int quantity;
        public int currentDurability;
        public float savedBuildingHpRatio = 1f;
        public bool savedCampfireUnlit;
    }

    [Serializable]
    public class BuildingSaveData
    {
        public string buildingId;
        public int cellX;
        public int cellY;
        public float hpRatio = 1f;

        // Trạng thái riêng cho Campfire, WaterPurifier, Sapling, Tent & Storage (20 ô)
        public bool isCampfireLit = true;
        public float campfireRemainingDays = -1f;
        public int purifierPendingInput;
        public int purifierCompletedOutput;
        public float purifierTimer;
        public bool purifierWaitingForDrain;
        public int saplingDaysGrown;
        public bool isPrimaryTent;
        public bool isTentBeaconActive = true;
        public bool isDoorOpen;
        public List<SlotSaveData> storageSlots = new List<SlotSaveData>();
    }

    [Serializable]
    public class LakeSaveData
    {
        public string lakeId;
        public int currentUnits;
    }

    [Serializable]
    public class ResourceNodeSaveData
    {
        public string nodeId;
        public int cellX;
        public int cellY;
        public bool isDepleted;
        public float hpRatio = 1f;
    }

    [Serializable]
    public class AnimalSaveData
    {
        public string animalId;
        public float posX;
        public float posY;
        public bool isDead;
        public float hpRatio = 1f;
    }
}