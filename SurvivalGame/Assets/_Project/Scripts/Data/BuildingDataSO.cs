using System.Collections.Generic;
using UnityEngine;

namespace SurvivalGame.Data
{
    public enum BuildingCategory
    {
        Utility,
        CraftingStation,
        Wall,
        Door,
        Trap,
        PowerTower,
        AttackTower,
        CannonTower,
        TeslaTower,
        AuraTower
    }

    public enum AuraType
    {
        None,
        SpeedDown,
        PowerDown,
        Healing
    }

    [CreateAssetMenu(fileName = "NewBuilding", menuName = "SurvivalGame/Data/Building Data")]
    public class BuildingDataSO : ScriptableObject
    {
        [Header("Thông tin Công trình")]
        public string buildingId;
        public string displayName;
        public BuildingCategory category;
        public int tier = 1;
        public Sprite icon;
        public GameObject prefab;
        public Vector2Int gridSize = Vector2Int.one;

        [Header("Phòng thủ & Lãnh thổ")]
        public bool hasHealth = true;
        public float maxHP = 200f;
        public int defenseCapCost;
        public int defenseCapBonus;
        public bool countsAsBoundary = true;
        public bool zombiePassThrough;
        public bool autoOpenForPlayer;
        [Min(0.5f)] public float doorOpenRadius = 1.6f;
        public int hammerHitsRequired = 4;

        [Header("Thông số Tháp / Bẫy (Nếu có)")]
        public float attackDamage;
        public float attackRange;
        public float aoeRadius;
        public float attackInterval = 1f;
        public int maxChainTargets = 2;
        public float reflectDamage;

        [Header("Thông số Hào quang (Aura Tower)")]
        public AuraType auraType = AuraType.None;
        public float auraEffectValue;

        [Header("Nâng cấp tại chỗ")]
        public BuildingDataSO nextUpgrade;
        public List<RecipeIngredient> upgradeIngredients = new List<RecipeIngredient>();

        [Header("Thông số Tiện ích (Campfire / Torch / Toilet / Water Purifier)")]
        [Min(0f)] public float heatRadius = 5f;
        public bool isPermanentLight;                   // True cho Đuốc (Torch): cháy vĩnh viễn, không tốn nhiên liệu, không nướng thịt
        [Min(0f)] public float campfireMaxBurnDays = 7f; // Chu kỳ cháy tối đa của Lửa trại (7 ngày game)
        public ItemDataSO campfireFuelItem;             // Nhiên liệu nạp Lửa trại (Item_Wood)
        [Min(1)] public int campfireFuelCost = 1;       // Số lượng Gỗ mỗi lần nạp/mồi lại đủ 7 ngày
        public ItemDataSO campfireRawFoodItem;          // Thực phẩm sống đưa vào nướng (Item_RawMeat)
        public ItemDataSO campfireCookedFoodItem;       // Thành phẩm nướng chín 0s (Item_CookedMeat)
        [Min(0f)] public float campfireCookDropScatter = 0.35f;

        [Min(0f)] public float hygieneRestoreAmount = 150f;
        [Min(0f)] public float utilityCooldownSeconds = 3f;
        [Min(0.2f)] public float toiletUseDurationSeconds = 1f;
        public ItemDataSO toiletRewardItem;             // Thưởng sau khi đi vệ sinh (Item_Poo)
        [Min(0)] public int toiletRewardAmount = 1;

        public ItemDataSO purifierInputItem;
        public ItemDataSO purifierOutputItem;
        [Min(1)] public int purifierMaxQueue = 5;
        [Min(0.5f)] public float purifierDurationSeconds = 4f;
        [Min(0f)] public float purifierDirectThirstRestore = 45f;

        [Header("Máy lọc nước chuẩn D-19 (Chai 1 đv / Xô 2 đv / Mẻ 10 đv)")]
        public ItemDataSO purifierBottleEmptyItem;
        public ItemDataSO purifierBottleDirtyItem;
        public ItemDataSO purifierBottleCleanItem;
        public ItemDataSO purifierBucketEmptyItem;
        public ItemDataSO purifierBucketDirtyItem;
        public ItemDataSO purifierBucketCleanItem;
        [Min(1)] public int purifierBatchSize = 10;
        [Min(0.1f)] public float purifierUnitsPerSecond = 2f;

        [Header("Thông số Mầm cây (Sapling - FS-11)")]
        [Min(1)] public int saplingGrowDays = 2;
        [Min(1)] public int saplingHitsToReclaim = 2;
        public ItemDataSO saplingFertilizerItem;
        public GameObject saplingGrownTreePrefab;

        [Header("Vật phẩm hoàn trả khi tháo dỡ (Zero-Hardcode)")]
        public ItemDataSO returnItemOnDismantle;
    }
}