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
        [Range(0f, 1f)] public float hpRestoreMaxHpPercent; // Hồi động theo % MaxHP (VD: Bandage = 0.05 -> +5% MaxHP)
        public float hungerRestore;
        public float thirstRestore;
        public float hygieneChange;
        public bool causesRawFoodPenalty; // -5% Max HP + choáng (đồ sống/nước bẩn)

        [Header("Hệ Vật chứa nước (Chai / Xô — D-19 Zero-Hardcode)")]
        public ItemDataSO returnContainerOnConsume; // Uống xong Chai/Xô nước trả vỏ Chai/Xô rỗng
        public ItemDataSO filledWaterItem;          // Chai/Xô rỗng múc hồ -> Chai/Xô nước bẩn
        [Min(0)] public int waterUnits;             // Chai = 1 đv, Xô = 2 đv

        [Header("Công trình gắn kèm (Nếu Category là BuildingKit)")]
        public BuildingDataSO buildingToPlace;
    }
}