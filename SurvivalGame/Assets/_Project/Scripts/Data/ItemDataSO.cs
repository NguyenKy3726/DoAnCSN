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
        public float hungerRestore;
        public float thirstRestore;
        public float hygieneChange;
        public bool causesRawFoodPenalty; // -5% Max HP + choáng (đồ sống/nước bẩn)

        [Header("Công trình gắn kèm (Nếu Category là BuildingKit)")]
        public BuildingDataSO buildingToPlace; // [MỚI 11.5] Nối tới BuildingDataSO để đặt từ Hotbar
    }
}