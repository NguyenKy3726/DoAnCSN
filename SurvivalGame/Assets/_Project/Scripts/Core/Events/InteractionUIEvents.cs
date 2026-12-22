using System;
using UnityEngine;
using SurvivalGame.Gameplay.Buildings;

namespace SurvivalGame.Core
{
    /// <summary>
    /// Kênh sự kiện Observer tách biệt hoàn toàn Gameplay/Systems khỏi UI.
    /// Đồng bộ trạng thái mở/đóng bảng phụ để Chuột phải khoảng trống không xung đột.
    /// </summary>
    public static class InteractionUIEvents
    {
        public static event Action<BaseBuilding, GameObject> OnUpgradePanelRequested;
        public static event Action<string, object, GameObject> OnStationPanelRequested;
        public static event Action<object> OnCloseOtherPanelsRequested;

        private static int _openModalCount;
        public static bool IsAnyModalOpen => _openModalCount > 0;
        public static int LastModalClosedFrame { get; private set; } = -1;

        public static void NotifyModalOpened() => _openModalCount++;

        public static void NotifyModalClosed(int frameCount)
        {
            _openModalCount = Mathf.Max(0, _openModalCount - 1);
            LastModalClosedFrame = frameCount;
        }

        public static void RaiseCloseOtherPanels(object requester)
        {
            OnCloseOtherPanelsRequested?.Invoke(requester);
        }

        public static void RaiseUpgradePanelRequested(BaseBuilding building, GameObject interactor)
        {
            OnUpgradePanelRequested?.Invoke(building, interactor);
        }

        public static void RaiseStationPanelRequested(string stationKey, object stationData, GameObject interactor)
        {
            OnStationPanelRequested?.Invoke(stationKey, stationData, interactor);
        }

        public static void ClearAll()
        {
            OnUpgradePanelRequested = null;
            OnStationPanelRequested = null;
            OnCloseOtherPanelsRequested = null;
            _openModalCount = 0;
            LastModalClosedFrame = -1;
        }
    }
}