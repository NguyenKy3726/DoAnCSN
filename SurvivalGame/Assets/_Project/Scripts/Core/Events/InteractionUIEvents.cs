using System;
using UnityEngine;
using SurvivalGame.Gameplay.Buildings;

namespace SurvivalGame.Core
{
    /// <summary>
    /// Kênh sự kiện trung gian (Observer Pattern) giúp công trình phát yêu cầu mở bảng phụ
    /// mà không cần tham chiếu trực tiếp tới bất kỳ thành phần UI nào.
    /// </summary>
    public static class InteractionUIEvents
    {
        // Mở bảng phụ nâng cấp công trình (Tường, Tháp, Bẫy...)
        public static event Action<BaseBuilding, GameObject> OnUpgradePanelRequested;

        // Mở bảng phụ của các trạm đặc biệt (WaterPurifier, Worktable, Factory, Laboratory, Anvil...)
        public static event Action<string, object, GameObject> OnStationPanelRequested;

        public static void RaiseUpgradePanelRequested(BaseBuilding building, GameObject interactor)
        {
            OnUpgradePanelRequested?.Invoke(building, interactor);
        }

        public static void RaiseStationPanelRequested(string stationKey, object stationData, GameObject interactor)
        {
            OnStationPanelRequested?.Invoke(stationKey, stationData, interactor);
        }

        /// <summary>
        /// Dọn sạch listener khi chuyển Scene để tránh rò rỉ bộ nhớ / NullReferenceException.
        /// </summary>
        public static void ClearAll()
        {
            OnUpgradePanelRequested = null;
            OnStationPanelRequested = null;
        }
    }
}
