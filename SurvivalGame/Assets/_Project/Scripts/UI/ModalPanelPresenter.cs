using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Gameplay.Buildings;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Lớp cha dùng chung cho 5 Presenter bảng phụ trong Gameplay (Backpack, Crafting, Storage, WaterPurifier, BuildingUpgrade):
    /// - Quản lý an toàn bộ đếm Modal trên InteractionUIEvents (không bao giờ kẹt cờ IsAnyModalOpen kể cả khi OnDisable).
    /// - Tự động đóng bảng khác khi mở bảng mới (OnCloseOtherPanelsRequested).
    /// - Dùng chung kiểm tra phím Esc, Chuột phải ngoài vùng UI và khoảng cách rời xa công trình tương tác.
    /// </summary>
    public abstract class ModalPanelPresenter : MonoBehaviour
    {
        private bool _countedAsModal;

        protected int OpenedFrame { get; private set; } = -1;
        protected int ClosedFrame { get; private set; } = -1;

        protected abstract bool IsModalActive { get; }

        public abstract void ClosePanel();

        protected virtual void OnEnable()
        {
            InteractionUIEvents.OnCloseOtherPanelsRequested += HandleCloseOtherPanels;
        }

        protected virtual void OnDisable()
        {
            InteractionUIEvents.OnCloseOtherPanelsRequested -= HandleCloseOtherPanels;
            ReleaseModalCountIfHeld();
        }

        protected void BeginModalSession()
        {
            InteractionUIEvents.RaiseCloseOtherPanels(this);
            OpenedFrame = Time.frameCount;

            if (!_countedAsModal)
            {
                _countedAsModal = true;
                InteractionUIEvents.NotifyModalOpened();
            }
        }

        protected void EndModalSession()
        {
            ClosedFrame = Time.frameCount;
            ReleaseModalCountIfHeld();
        }

        protected void ReleaseModalCountIfHeld()
        {
            if (!_countedAsModal) return;
            _countedAsModal = false;
            InteractionUIEvents.NotifyModalClosed(Time.frameCount);
        }

        protected bool PollEscapeOrOutsideRightClickToClose()
        {
            if (!IsModalActive || UnityEngine.Time.timeScale <= 0f)
                return false;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                ClosePanel();
                return true;
            }

            if (Time.frameCount == OpenedFrame)
                return false;

            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.wasPressedThisFrame)
            {
                if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                {
                    ClosePanel();
                    return true;
                }
            }

            return false;
        }

        protected static bool IsOutOfStationRange(
            Component playerRef,
            BaseBuilding stationBuilding,
            Collider2D stationCollider,
            float tolerance = 0.15f)
        {
            if (stationBuilding == null || !stationBuilding.gameObject.activeInHierarchy)
                return true;

            if (playerRef == null || stationBuilding.WorldConfig == null)
                return false;

            float maxRange = stationBuilding.WorldConfig.interactionRange + Mathf.Max(0f, tolerance);
            Vector2 playerPos = playerRef.transform.position;
            float dist = stationCollider != null
                ? Vector2.Distance(playerPos, stationCollider.ClosestPoint(playerPos))
                : Vector2.Distance(playerPos, stationBuilding.transform.position);

            return dist > maxRange;
        }

        private void HandleCloseOtherPanels(object requester)
        {
            if (requester == (object)this) return;
            if (IsModalActive)
                ClosePanel();
        }
    }
}

