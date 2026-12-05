using UnityEngine;
using SurvivalGame.Core;

namespace SurvivalGame.Data
{
    public enum EquipmentSlotType
    {
        HandTool,
        Armor,
        Shoes
    }

    [CreateAssetMenu(fileName = "NewEquipment", menuName = "SurvivalGame/Data/Equipment Data")]
    public class EquipmentDataSO : ItemDataSO
    {
        [Header("Thuộc tính Trang bị / Công cụ")]
        public EquipmentSlotType slotType;
        public ToolType toolType = ToolType.Unarmed;
        public int tier = 1;
        public float powerOrDefense;   // Sức mạnh công cụ/vũ khí hoặc điểm phòng thủ giáp
        public float moveSpeedBonus;   // Dùng cho Giày
        public int maxDurability = 100;
        public float cooldown = 0.5f;
        public bool canRepairAtAnvil = true; // Cờ lê, Búa, Khoan 3* = false (File 2 D-19)

        [Header("Hình ảnh xếp lớp lên Nhân vật")]
        public Sprite equippedVisualSprite; // Viền giáp, giày hoặc vũ khí gắn lên VisualRoot
    }
}