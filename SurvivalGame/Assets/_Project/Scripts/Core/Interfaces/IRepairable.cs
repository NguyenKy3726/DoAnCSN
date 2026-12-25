namespace SurvivalGame.Core
{
    public interface IRepairable
    {
        bool NeedsRepair();
        void RepairByPercent(float percent); // Cờ lê: 0.15f; Thú Thợ máy: 0.05f
        void RepairFlat(float flatAmount);   // Tháp Đá Vàng (Healing Tower): +15 HP/s
    }
}