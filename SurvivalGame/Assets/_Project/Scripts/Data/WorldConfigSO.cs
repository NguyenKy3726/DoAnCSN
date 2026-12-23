using UnityEngine;

namespace SurvivalGame.Data
{
    [CreateAssetMenu(fileName = "WorldConfig", menuName = "SurvivalGame/Data/World Config")]
    public class WorldConfigSO : ScriptableObject
    {
        [Header("Chỉ số Sinh tồn (Thang 150)")]
        public float maxSurvivalStat = 150f;
        public float playerBaseStrength = 20f;
        public float swingCooldown = 0.5f;
        public float starvationDotPercentPerSec = 0.05f;
        public float hungerDrainPerMin = 6.25f;
        public float thirstDrainPerMin = 6.25f;
        public float hygieneDrainPerMin = 3.125f;
        public float tempChangePerMin = 10f;

        [Header("Phạt đồ sống / nước bẩn & Múc nước hồ")]
        [Range(0f, 0.5f)] public float rawFoodHpPenaltyPercent = 0.05f;
        [Min(0f)] public float rawFoodStunSeconds = 5f;
        [Min(0.5f)] public float waterScoopRange = 1.6f;
        [Min(0.1f)] public float waterScoopCooldown = 0.5f;
        public ItemDataSO dirtyWaterItem;

        [Header("Chu kỳ Ngày/Đêm & Thời tiết")]
        public float timeScale = 120f;
        public int dawnHour = 5;
        public int dayHour = 7;
        public float duskHour = 17.5f;
        public int nightHour = 20;
        public float rainDurationSeconds = 60f;
        public int minDaysBetweenRain = 4;
        public int maxDaysBetweenRain = 5;

        [Header("Thưởng Sinh tồn (Game Over)")]
        [Min(0)] public int survivalSpRewardPerDay = 10;

        [Header("Căn cứ, Tương tác, Tháo dỡ & Sửa chữa")]
        public int baseDefenseCap = 120;
        public int powerTowerBonusCap = 120;
        public float maxBuildRange = 1f;
        public float interactionRange = 1f;
        [Range(30f, 180f)]
        public float interactionConeAngle = 100f;
        public float upgradeInteractionRange = 1f;
        public float dismantleThreshold = 100f;
        public float dismantlePointsPerHit = 40f;
        public float dismantleResetSeconds = 5f;
        public float wrenchRepairPercent = 0.15f;
        public float mechanicPetRepairPercent = 0.05f;

        [Header("Đẩy người chơi khi đặt công trình cứng trúng vị trí đứng")]
        [Min(0.15f)] public float playerPushClearanceRadius = 0.35f;
        [Range(1, 4)] public int playerPushSearchRings = 2;

        [Header("Tái tạo Tài nguyên ngẫu nhiên sau mưa (FS-36 - Zero-Hardcode)")]
        [Min(1f)] public float resourceRespawnMinPlayerDistance = 3.5f; // Không mọc sát ngay mặt Player
        [Min(5)] public int resourceRespawnMaxAttempts = 50;            // Số lần thử tìm ô hợp lệ mỗi mỏ
        public bool resourceRespawnRespectBiomeZones = true;            // Tôn trọng vòng sinh thái từ WorldMapPopulationConfigSO
    }
}