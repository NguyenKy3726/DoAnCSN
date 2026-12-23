using UnityEngine;

namespace SurvivalGame.Data
{
    /// <summary>
    /// Hồ sơ Flyweight cấu hình Sương mù Ban đêm che tuyệt đối công trình/tài nguyên ngoài tầm nhìn.
    /// </summary>
    [CreateAssetMenu(fileName = "NightFogConfig_Default", menuName = "SurvivalGame/Data/Night Fog Config")]
    public class NightFogConfigSO : ScriptableObject
    {
        [Header("Màu & Độ đục Sương mù (1.0 = che tuyệt đối 100%)")]
        public Color fogBaseColor = new Color(0.14f, 0.19f, 0.27f, 1f);
        public Color fogMistAccentColor = new Color(0.24f, 0.31f, 0.41f, 1f);
        [Range(0f, 1f)] public float dawnFogOpacity = 0f;
        [Range(0f, 1f)] public float dayFogOpacity = 0f;
        [Range(0f, 1f)] public float duskFogOpacity = 0.22f;       // Hoàng hôn bậc 1 (17:30 - 18:30)
        [Range(0f, 1f)] public float duskStage2FogOpacity = 0.42f; // Hoàng hôn bậc 2 (18:30 - 20:00)
        [Range(0f, 1f)] public float duskStage3FogOpacity = 0.68f; // Hoàng hôn bậc 3 (20:00 - 22:00)
        [Range(0f, 1f)] public float nightFogOpacity = 1f;         // Ban đêm tối hẳn (22:00 - 05:00)
        [Min(0.1f)] public float transitionSpeed = 1.6f;

        [Header("Tầm nhìn quanh Nhân vật (Đơn vị: mét / ô lưới)")]
        [Min(0.2f)] public float playerClearRadius = 1.1f;
        [Min(0.5f)] public float playerFadeRadius = 2.4f;

        [Header("Tầm xua sương của Lửa trại & Đuốc (Tỷ lệ theo HeatRadius)")]
        [Range(0.2f, 0.95f)] public float lightSourceInnerRatio = 0.65f;
        [Min(0.5f)] public float lightSourceOuterMultiplier = 1.0f;

        [Header("Hiệu ứng vân Sương mù chuyển động")]
        [Min(0.05f)] public float mistNoiseScale = 0.48f;
        [Min(0f)] public float mistDriftSpeed = 0.35f;
        [Range(0f, 1f)] public float mistContrast = 0.85f;
    }
}