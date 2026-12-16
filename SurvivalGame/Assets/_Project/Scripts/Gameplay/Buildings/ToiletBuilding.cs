using System;
using UnityEngine;
using SurvivalGame.Gameplay.Survival;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Công trình Nhà vệ sinh: tương tác Chuột phải trong tầm 1m để hồi chỉ số Vệ sinh.
    /// </summary>
    public class ToiletBuilding : BaseBuilding
    {
        private float _nextAvailableTime;

        public event Action<ToiletBuilding> OnUsed;

        private float RestoreAmount => _data != null ? _data.hygieneRestoreAmount : 150f;
        private float CooldownSeconds => _data != null ? _data.utilityCooldownSeconds : 3f;

        public override string GetPromptText()
        {
            string display = _data != null ? _data.displayName : "Nhà vệ sinh";
            float remain = _nextAvailableTime - Time.time;

            if (remain > 0f)
                return $"{display} (Chờ {remain:F1}s)";

            return $"Chuột phải: Sử dụng {display} (+{RestoreAmount:F0} Vệ sinh)";
        }

        public override void Interact(GameObject interactor)
        {
            if (interactor == null) return;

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

            survival.Model.ModifyHygiene(RestoreAmount);
            _nextAvailableTime = Time.time + CooldownSeconds;
            OnUsed?.Invoke(this);

            Debug.Log($"[Toilet] Đã hồi +{RestoreAmount:F0} Vệ sinh -> Hiện tại: {survival.Model.CurrentHygiene:F1}/{survival.Model.MaxStat:F0}");
        }
    }
}