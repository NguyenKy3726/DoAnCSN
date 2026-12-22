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
        public bool hasHealth = true;        // False với Campfire/Torch/Sapling (không có thanh máu)
        public float maxHP = 200f;
        public int defenseCapCost;           // Tường/Cửa = 0; Tháp Điện/Pháo tính điểm theo File 2
        public int defenseCapBonus;          // Dành cho Power Tower (Phase 1 = 120, Phase 2 = 240...)
        public bool countsAsBoundary = true; // D-05: Tường/Cửa/Bẫy/Tháp = true; Campfire/Torch/Sapling = false
        public bool zombiePassThrough;       // Campfire/Torch/Sapling = true
        public bool autoOpenForPlayer;       // Dành cho Cửa
        [Min(0.5f)] public float doorOpenRadius = 1.6f; // Bán kính tự mở cửa khi Player lại gần
        public int hammerHitsRequired = 4;   // Số nhát Búa thu hồi (4 hoặc 2; Torch/Sapling = 1)

        [Header("Thông số Tháp / Bẫy (Nếu có)")]
        public float attackDamage;
        public float attackRange;
        public float aoeRadius;
        public float attackInterval = 1f;
        public int maxChainTargets = 2;      // Tổng số mục tiêu Tháp Điện giật lan
        public float reflectDamage;          // WoodTrap: 15, IronTrap: 30

        [Header("Thông số Hào quang (Aura Tower)")]
        public AuraType auraType = AuraType.None;
        public float auraEffectValue;        // SpeedDown/PowerDown: 0.3 = giảm 30%; Healing: 0.05 = hồi 5% MaxHP/nhịp

        [Header("Nâng cấp tại chỗ")]
        public BuildingDataSO nextUpgrade;
        public List<RecipeIngredient> upgradeIngredients = new List<RecipeIngredient>();

        [Header("Thông số Tiện ích (Campfire / Toilet / Water Purifier)")]
        [Min(0f)] public float heatRadius = 3.5f;
        [Min(0f)] public float hygieneRestoreAmount = 150f;
        [Min(0f)] public float utilityCooldownSeconds = 3f;
        public ItemDataSO purifierInputItem;
        public ItemDataSO purifierOutputItem;
        [Min(1)] public int purifierMaxQueue = 5;
        [Min(0.5f)] public float purifierDurationSeconds = 4f;
        [Min(0f)] public float purifierDirectThirstRestore = 45f;
        [Min(0.2f)] public float toiletUseDurationSeconds = 1f;    // Toilet: thời gian nhân vật vào nhà vệ sinh (1s)

        [Header("Thông số Mầm cây (Sapling - FS-11)")]
        [Min(1)] public int saplingGrowDays = 2;           // Số ngày qua bình minh để tự lớn thành Cây Gỗ
        [Min(1)] public int saplingHitsToReclaim = 2;      // Số nhát gõ tay để thu hồi 1 Mầm cây
        public ItemDataSO saplingFertilizerItem;           // Phân bón (Item_Poo) giúp lớn ngay lập tức
        public GameObject saplingGrownTreePrefab;          // Prefab Resource_Tree sinh ra khi lớn

        [Header("Vật phẩm hoàn trả khi tháo dỡ (Zero-Hardcode)")]
        public ItemDataSO returnItemOnDismantle; // VD: Building_Campfire -> Kit_Campfire
    }
}