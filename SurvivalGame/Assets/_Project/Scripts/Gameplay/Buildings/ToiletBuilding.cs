using System;
using System.Collections;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Gameplay.Survival;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Công trình Nhà vệ sinh: khi sử dụng, ẩn nhân vật & chuyển Camera sang Nhà vệ sinh làm trung tâm
    /// trong 1 giây (đọc từ BuildingDataSO.toiletUseDurationSeconds), sau đó cho nhân vật xuất hiện lại.
    /// </summary>
    public class ToiletBuilding : BaseBuilding
    {
        private float _nextAvailableTime;
        private bool _isInUse;
        private GameObject _activeUser;
        private CameraFollow2D _activeCameraFollow;
        private Transform _previousCameraTarget;

        public event Action<ToiletBuilding> OnUsed;

        private float RestoreAmount => _data != null ? _data.hygieneRestoreAmount : 150f;
        private float CooldownSeconds => _data != null ? _data.utilityCooldownSeconds : 3f;
        private float UseDurationSeconds => _data != null ? Mathf.Max(0.2f, _data.toiletUseDurationSeconds) : 1f;

        public override string GetPromptText()
        {
            string display = _data != null ? _data.displayName : "Nhà vệ sinh";
            if (_isInUse)
                return $"Đang sử dụng {display}...";

            float remain = _nextAvailableTime - Time.time;
            if (remain > 0f)
                return $"{display} (Chờ {remain:F1}s)";

            return $"Chuột phải: Sử dụng {display} (+{RestoreAmount:F0} Vệ sinh)";
        }

        public override void Interact(GameObject interactor)
        {
            if (interactor == null || _isInUse) return;

            if (Time.time < _nextAvailableTime)
            {
                Debug.Log($"[Toilet] Đang hồi chiêu, vui lòng chờ {_nextAvailableTime - Time.time:F1}s.");
                return;
            }

            PlayerSurvivalController survival = interactor.GetComponent<PlayerSurvivalController>()
                                                ?? interactor.GetComponentInParent<PlayerSurvivalController>();
            if (survival == null || survival.Model == null) return;

            if (survival.Model.CurrentHygiene >= survival.Model.MaxStat - 0.01f)
            {
                Debug.Log("[Toilet] Chỉ số Vệ sinh của bạn đã đầy.");
                return;
            }

            StartCoroutine(UseToiletRoutine(survival.gameObject, survival));
        }

        private void OnDestroy()
        {
            // Bảo vệ an toàn: nếu Nhà vệ sinh bị phá giữa chừng, lập tức trả hình ảnh & Camera cho Player
            RestoreUserAndCamera();
        }

        private IEnumerator UseToiletRoutine(GameObject userObj, PlayerSurvivalController survival)
        {
            _isInUse = true;
            _activeUser = userObj;

            // 1. Ẩn hình ảnh nhân vật & khóa tạm điều khiển
            SetUserVisibleAndUnlocked(userObj, visible: false);

            // 2. Chuyển Camera sang lấy Nhà vệ sinh làm trung tâm
            _activeCameraFollow = FindFirstObjectByType<CameraFollow2D>();
            if (_activeCameraFollow != null)
            {
                _previousCameraTarget = _activeCameraFollow.Target;
                _activeCameraFollow.SetTarget(transform);
            }

            AudioEvents.RaiseSfx(SfxType.UiClick, 0.85f);

            // 3. Chờ đủ thời gian sử dụng (mặc định 1.0s từ BuildingDataSO)
            yield return new WaitForSeconds(UseDurationSeconds);

            // 4. Hồi chỉ số Vệ sinh, cho nhân vật xuất hiện lại và trả Camera về nhân vật
            if (survival != null && survival.Model != null)
            {
                survival.Model.ModifyHygiene(RestoreAmount);
                Debug.Log($"[Toilet] Đã đi vệ sinh xong (+{RestoreAmount:F0} Vệ sinh) -> Hiện tại: {survival.Model.CurrentHygiene:F1}/{survival.Model.MaxStat:F0}");
            }

            RestoreUserAndCamera();
            _nextAvailableTime = Time.time + CooldownSeconds;
            _isInUse = false;
            OnUsed?.Invoke(this);
        }

        private void RestoreUserAndCamera()
        {
            if (_activeUser != null)
            {
                SetUserVisibleAndUnlocked(_activeUser, visible: true);
                _activeUser = null;
            }

            if (_activeCameraFollow != null && _previousCameraTarget != null)
            {
                _activeCameraFollow.SetTarget(_previousCameraTarget);
                _previousCameraTarget = null;
            }
        }

        private static void SetUserVisibleAndUnlocked(GameObject userObj, bool visible)
        {
            if (userObj == null) return;

            SpriteRenderer[] renderers = userObj.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                    renderers[i].enabled = visible;
            }

            PlayerController controller = userObj.GetComponent<PlayerController>();
            if (controller != null)
                controller.SetMovementLocked(!visible);

            PlayerTargetSelector selector = userObj.GetComponent<PlayerTargetSelector>();
            if (selector != null)
                selector.SetSelectionEnabled(visible);
        }
    }
}