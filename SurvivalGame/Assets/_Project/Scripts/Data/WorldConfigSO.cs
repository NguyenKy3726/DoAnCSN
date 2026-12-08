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
        public float starvationDotPercentPerSec = 0.05f; // Đói = 0 trừ 5% Max HP/2s

        [Header("Chu kỳ Ngày/Đêm & Thời tiết")]
        public float timeScale = 120f;       // 12 phút thực = 24h game
        public int dawnHour = 5;             // 05:00
        public int dayHour = 7;              // 07:00
        public float duskHour = 17.5f;       // 17:30
        public int nightHour = 20;           // 20:00
        public float rainDurationSeconds = 60f;

        [Header("Căn cứ, Tháo dỡ & Sửa chữa")]
        public int baseDefenseCap = 120;
        public int powerTowerBonusCap = 120;
        public float maxBuildRange = 5f;             // [MỚI] Tầm tay tối đa để đặt công trình (5m)
        public float upgradeInteractionRange = 2.5f; // [MỚI] Tầm đứng gần để nâng cấp công trình (2.5m)
        public float dismantleThreshold = 100f;      // [MỚI] Tổng điểm cần tích để tháo dỡ bằng tay/công cụ thường
        public float dismantlePointsPerHit = 40f;
        public float dismantleResetSeconds = 5f;
        public float wrenchRepairPercent = 0.15f;
        public float mechanicPetRepairPercent = 0.05f;
    }
}