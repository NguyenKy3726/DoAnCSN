using UnityEngine;

namespace SurvivalGame.Data
{
    public enum ItemCategory
    {
        Resource,
        Consumable,
        Tool,
        Weapon,
        Armor,
        Shoes,
        BuildingKit,
        Special
    }

    [CreateAssetMenu(fileName = "NewItem", menuName = "SurvivalGame/Data/Item Data")]
    public class ItemDataSO : ScriptableObject
    {
        [Header("Định danh & Hiển thị")]
        public string itemId;
        public string displayName;
        public ItemCategory category;
        public Sprite icon;
        [Min(1)] public int maxStack = 99;
        [TextArea(2, 4)] public string description;

        [Header("Chỉ số hồi phục (Nếu là đồ ăn/uống/thuốc)")]
        public float hpRestore;
        [Range(0f, 1f)] public float hpRestoreMaxHpPercent;
        public float hungerRestore;
        public float thirstRestore;
        public float hygieneChange;
        public bool causesRawFoodPenalty;

        [Header("Hệ Vật chứa nước (Chai / Xô — D-19 Zero-Hardcode)")]
        public ItemDataSO returnContainerOnConsume;
        public ItemDataSO filledWaterItem;
        [Min(0)] public int waterUnits;

        [Header("Vật phẩm Dịch chuyển về Lều (Hearthstone — FS-30)")]
        public bool teleportsToTent;

        [Header("Công trình gắn kèm (Nếu Category là BuildingKit)")]
        public BuildingDataSO buildingToPlace;
    }
}