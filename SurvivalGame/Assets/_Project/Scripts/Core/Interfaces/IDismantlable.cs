namespace SurvivalGame.Core
{
    public interface IDismantlable
    {
        // Tay/Rìu/Cuốc/Khoan: 40 đ/nhát (0 trừ HP, 0 độ bền, reset sau 5s); Búa: 4 hoặc 2 nhát
        void ApplyDismantleHit(float progressOrHits, bool isHammer);
        float GetHpRatio();
    }
}