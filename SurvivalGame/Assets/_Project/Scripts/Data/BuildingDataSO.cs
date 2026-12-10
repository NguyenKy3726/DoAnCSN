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
        public bool hasHealth = true;        // [MỚI] False với Campfire/Torch (không có thanh máu)
        public float maxHP = 200f;
        public int defenseCapCost;           // Tường/Cửa = 0; Tháp Điện/Pháo tính điểm theo File 2
        public int defenseCapBonus;          // [MỚI] Dành cho Power Tower (Phase 1 = 120, Phase 2 = 240...)
        public bool countsAsBoundary = true; // D-05: Tường/Cửa/Bẫy/Tháp = true; Campfire/Torch = false
        public bool zombiePassThrough;       // Campfire/Torch = true
        public bool autoOpenForPlayer;       // Dành cho Cửa
        public int hammerHitsRequired = 4;   // [MỚI] Số nhát Búa thu hồi (4 hoặc 2; Torch = 1)

        [Header("Thông số Tháp / Bẫy (Nếu có)")]
        public float attackDamage;
        public float attackRange;
        public float aoeRadius;
        public float attackInterval = 1f;
        public int maxChainTargets = 2;      // [MỚI] Tổng số mục tiêu Tháp Điện giật lan (dùng ở Bước 8.3)
        public float reflectDamage;          // WoodTrap: 15, IronTrap: 30

        [Header("Thông số Hào quang (Aura Tower)")]
        public AuraType auraType = AuraType.None;
        public float auraEffectValue;        // SpeedDown/PowerDown: 0.3 = giảm 30%; Healing: 0.05 = hồi 5% MaxHP/nhịp

        [Header("Nâng cấp tại chỗ")]
        public BuildingDataSO nextUpgrade;   // Kéo thả file SO bậc kế tiếp vào đây (VD: Wall_T1 -> Wall_T2)
        public List<RecipeIngredient> upgradeIngredients = new List<RecipeIngredient>(); // Nguyên liệu cần để nâng lên nextUpgrade
    }
}