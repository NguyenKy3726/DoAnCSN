using System;
using System.Collections;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Gameplay.Survival;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Công trình Nhà vệ sinh (FS-10 / AC-022):
    /// Ẩn nhân vật & chuyển Camera sang Nhà vệ sinh trong 1s, xả Vệ sinh về 0/150
    /// và thưởng vật phẩm Phân bón (Item_Poo) đọc 100% từ BuildingDataSO.
    /// </summary>
    public class ToiletBuilding : BaseBuilding
    {
        [Header("Prefab rơi dự phòng khi túi đồ đầy 32 ô")]
        [SerializeField] private GameObject _itemDropPrefab;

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

            string rewardText = (_data != null && _data.toiletRewardItem != null && _data.toiletRewardAmount > 0)
                ? $" & +{_data.toiletRewardAmount} {_data.toiletRewardItem.displayName}"
                : string.Empty;

            return $"Chuột phải: Sử dụng {display} (Xả Vệ sinh về 0{rewardText})";
        }

        public override void Interact(GameObject interactor)
        {
            if (interactor == null || _isInUse) return;

            if (Time.time < _nextAvailableTime)
            {
                Debug.Log($"[Toilet] Đang hồi chiêu, vui lòng chờ {_nextAvailableTime - Time.time:F1}s.");
                return;
            }

            if (!interactor.TryGetComponent(out PlayerSurvivalController survival))
                survival = interactor.GetComponentInParent<PlayerSurvivalController>();

            if (survival == null || survival.Model == null) return;

            if (survival.Model.CurrentHygiene <= 0.01f)
            {
                Debug.Log("[Toilet] Nhu cầu Vệ sinh đang ở mức 0/150, chưa cần sử dụng.");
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

            // 4. Xả Vệ sinh về 0/150 & trao thưởng +1 Item_Poo (đọc từ BuildingDataSO)
            if (survival != null && survival.Model != null)
            {
                survival.Model.ModifyHygiene(-RestoreAmount);
                GrantToiletReward(userObj);
                Debug.Log($"[Toilet] Đã đi vệ sinh xong -> Nhu cầu Vệ sinh: {survival.Model.CurrentHygiene:F0}/{survival.Model.MaxStat:F0}");
            }

            RestoreUserAndCamera();
            _nextAvailableTime = Time.time + CooldownSeconds;
            _isInUse = false;
            OnUsed?.Invoke(this);
        }

        private void GrantToiletReward(GameObject userObj)
        {
            if (_data == null || _data.toiletRewardItem == null || _data.toiletRewardAmount <= 0)
                return;

            ItemDataSO rewardItem = _data.toiletRewardItem;
            int amount = _data.toiletRewardAmount;
            int leftover = amount;

            if (userObj != null)
            {
                if (!userObj.TryGetComponent(out PlayerInventoryController inv))
                    inv = userObj.GetComponentInParent<PlayerInventoryController>();

                if (inv != null && inv.Model != null)
                {
                    leftover = inv.Model.AddItem(rewardItem, amount);
                    int received = amount - leftover;
                    if (received > 0)
                    {
                        AudioEvents.RaiseSfx(SfxType.CraftSuccess, 0.75f);
                        Debug.Log($"[Toilet] Nhận thưởng +{received} {rewardItem.displayName} vào túi đồ!");
                    }
                }
            }

            // Nếu túi 32 ô đã đầy -> thả phần dư ra mặt đất dạng ItemDropPickup để không bị mất vật phẩm
            if (leftover > 0 && _itemDropPrefab != null)
            {
                Vector3 dropPos = transform.position + (Vector3)(UnityEngine.Random.insideUnitCircle * 0.35f);
                dropPos.z = 0f;

                GameObject dropObj = ObjectPoolManager.Instance != null
                    ? ObjectPoolManager.Instance.Spawn(ItemDropPickup.PoolKey, _itemDropPrefab, dropPos, Quaternion.identity)
                    : Instantiate(_itemDropPrefab, dropPos, Quaternion.identity);

                if (dropObj != null && dropObj.TryGetComponent(out ItemDropPickup pickup))
                {
                    Transform collector = userObj != null ? userObj.transform : null;
                    pickup.Initialize(rewardItem, leftover, collector);
                }

                Debug.Log($"[Toilet] Túi đồ đã đầy -> rơi {leftover} {rewardItem.displayName} xuống đất.");
            }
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

            if (userObj.TryGetComponent(out PlayerController controller))
                controller.SetMovementLocked(!visible);

            if (userObj.TryGetComponent(out PlayerTargetSelector selector))
                selector.SetSelectionEnabled(visible);
        }
    }
}