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
        public float maxHP = 200f;
        public int defenseCapCost;          // Tường/Cửa = 0; Tháp Điện/Pháo tính điểm theo File 2
        public bool countsAsBoundary = true; // D-05: Tường/Cửa/Bẫy = true; Campfire/Torch = false
        public bool zombiePassThrough;       // Campfire/Torch = true
        public bool autoOpenForPlayer;       // Dành cho Cửa

        [Header("Thông số Tháp / Bẫy (Nếu có)")]
        public float attackDamage;
        public float attackRange;
        public float aoeRadius;
        public float attackInterval = 1f;
        public float reflectDamage;          // WoodTrap: 15, IronTrap: 30

        [Header("Nâng cấp tại chỗ")]
        public BuildingDataSO nextUpgrade;
    }
}