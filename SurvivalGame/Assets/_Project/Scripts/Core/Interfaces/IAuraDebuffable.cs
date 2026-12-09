namespace SurvivalGame.Core
{
    /// <summary>
    /// Cổng giao tiếp cho kẻ địch có thể nhận hiệu ứng bất lợi từ Speed Down / Power Down Tower.
    /// </summary>
    public interface IAuraDebuffable
    {
        void ApplySpeedDebuff(float slowPercent, float duration);
        void ApplyPowerDebuff(float weakenPercent, float duration);
    }
}