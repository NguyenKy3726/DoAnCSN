using UnityEngine;
using SurvivalGame.Core;

namespace SurvivalGame.Data
{
    [CreateAssetMenu(fileName = "NewResourceNode", menuName = "SurvivalGame/Data/Resource Node Data")]
    public class ResourceNodeDataSO : ScriptableObject
    {
        [Header("Thông tin Mỏ tài nguyên / Hồ nước")]
        public string nodeId;
        public string displayName;
        public ResourceType resourceType;
        public float maxHP = 100f; // Hoặc dung lượng nước (8 / 16 / 32)
        public ToolType preferredTool = ToolType.Axe;
        public bool isWaterPool;
        public bool respawnAfterRain = true;

        [Header("Vật phẩm rơi ra")]
        public ItemDataSO primaryDropItem;
        public int primaryDropAmount = 3;
        public ItemDataSO bonusDropItem;
        [Range(0f, 1f)] public float bonusDropChance;
    }
}