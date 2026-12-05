namespace SurvivalGame.Core
{
    public interface IDamageable
    {
        float CurrentHP { get; }
        float MaxHP { get; }
        void TakeDamage(DamageInfo info);
    }
}