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

        [Header("Nhiệt độ chuẩn D-17 (Loại trừ cứng hồi vs tụt)")]
        public float tempChangePerMin = 6.25f;
        public float tempDayDrainPerMin = 6.25f;
        public float tempNightDrainPerMin = 12.5f;
        public float tempHeatRegenPerMin = 18.75f;

        [Header("Phạt đồ sống / nước bẩn, Choáng làm chậm 40%, Giữ chuột liên tục & Hồ nước theo vòng")]
        [Range(0f, 0.5f)] public float rawFoodHpPenaltyPercent = 0.05f;
        [Min(0f)] public float rawFoodStunSeconds = 5f;
        [Range(0.05f, 0.85f)] public float stunSlowPercent = 0.40f; // Giảm 40% tốc chạy, tốc đánh, tốc tương tác & tốc xây khi Choáng
        [Min(0.5f)] public float waterScoopRange = 1.6f;
        [Min(0.1f)] public float waterScoopCooldown = 0.35f;        // Nhịp múc nước khi giữ chuột phải
        [Min(0.1f)] public float consumeRepeatInterval = 0.35f;     // Nhịp ăn đồ ăn / uống nước / băng gạc khi giữ chuột phải hoặc phím F
        [Min(0.1f)] public float holdInteractRepeatInterval = 0.35f;// Nhịp giữ chuột phải nướng thịt liên tục tại Lửa trại
        [Min(1)] public int waterUnitsPerTile = 2;                  // 1 ô Tile nước = 2 đv (1 Xô = 2 đv, 1 Chai = 1 đv)
        public ItemDataSO dirtyWaterItem;

        [Header("Chu kỳ Ngày/Đêm chuẩn D-15 (12 phút thực = 24h game)")]
        public float timeScale = 120f;
        public int dawnHour = 5;
        public int dayHour = 6;
        public float duskHour = 17.5f;
        public float duskStage2Hour = 18.5f;
        public float duskStage3Hour = 20f;
        public int nightHour = 22;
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
        [Range(0.1f, 1f)] public float zombieBuildingSwitchDistRatio = 0.5f;
        [Min(1f)] public float zombieNearbyBuildingScanRadius = 8f;
        [Min(2f)] public float buildHandWaveFrequency = 14f;
        [Min(0.02f)] public float buildHandWaveAmplitude = 0.14f;
        [Min(0.5f)] public float entityHpBarVisibleSeconds = 4f; // Thanh HP trên đầu Công trình / Thú / Zombie hiện 4s sau khi bị đánh

        [Header("Đẩy người chơi khi đặt công trình cứng trúng vị trí đứng")]
        [Min(0.15f)] public float playerPushClearanceRadius = 0.35f;
        [Range(1, 4)] public int playerPushSearchRings = 2;

        [Header("Tái tạo Tài nguyên & Động vật ngẫu nhiên sau mưa (FS-36 - Zero-Hardcode)")]
        [Min(1f)] public float resourceRespawnMinPlayerDistance = 3.5f;
        [Min(5)] public int resourceRespawnMaxAttempts = 50;
        public bool resourceRespawnRespectBiomeZones = true;
        [Min(3f)] public float animalRespawnMinPlayerDistance = 7.5f; // Xa hơn tầm phát hiện 5.5m của Sói/Gấu
        [Min(5)] public int animalRespawnMaxAttempts = 50;

        [Header("Phản hồi HUD, Chữ nổi & La bàn Lều (Zero-Hardcode - Bước 12.5b)")]
        [Min(0.5f)] public float hudToastDurationSeconds = 2.2f;
        [Min(1f)] public float dawnDayBannerDurationSeconds = 2.6f;
        [Min(0.4f)] public float floatingPickupDurationSeconds = 1.1f;
        [Min(0.4f)] public float homeFootArrowRadius = 1.0f;          // Khoảng cách mũi tên dưới chân tới nhân vật (1m)
        [Min(1f)] public float homeFootArrowDurationSeconds = 5.0f;   // Thời gian mũi tên dưới chân tự tắt (5s)

        [Header("Máy quay Gacha Sảnh chờ (Zero-Hardcode - Bước 12.5d)")]
        [Min(0)] public int characterGachaSpCost = 1000;
        [Min(0)] public int petGachaSpCost = 1000;
    }
}