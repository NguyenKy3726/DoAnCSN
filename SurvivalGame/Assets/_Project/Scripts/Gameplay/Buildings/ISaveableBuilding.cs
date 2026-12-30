using SurvivalGame.Data;
using SurvivalGame.Systems.Save;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Hợp đồng tự lưu & tự khôi phục trạng thái riêng của từng loại công trình (Open/Closed Principle).
    /// Giúp GameSaveManager không cần biết chi tiết bên trong Campfire, WaterPurifier, Sapling, Tent hay Storage.
    /// </summary>
    public interface ISaveableBuilding
    {
        void CaptureSaveState(BuildingSaveData data);
        void RestoreSaveState(BuildingSaveData data, SaveCatalogSO catalog);
    }
}

