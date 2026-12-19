using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;

namespace SurvivalGame.Gameplay.Survival
{
    public class SurvivalStatsModel
    {
        private readonly WorldConfigSO _config;
        private float _dotTimer;

        public float MaxStat => _config != null ? _config.maxSurvivalStat : 150f;

        public float CurrentHP { get; private set; }
        public float CurrentHunger { get; private set; }
        public float CurrentThirst { get; private set; }
        public float CurrentTemperature { get; private set; }
        public float CurrentHygiene { get; private set; } // Thang 0 -> 150 (0 = sạch, 150 = chạm ngưỡng nguy hiểm)
        public bool IsDead => CurrentHP <= 0f;

        public SurvivalStatsModel(WorldConfigSO config)
        {
            _config = config;
            ResetToFull();
        }

        public void ResetToFull()
        {
            CurrentHP = MaxStat;
            CurrentHunger = MaxStat;
            CurrentThirst = MaxStat;
            CurrentTemperature = MaxStat;
            CurrentHygiene = 0f; // Khởi tạo 0/150 theo thiết kế (FS-07)
            _dotTimer = 0f;
            BroadcastAll();
        }

        public void Tick(
            float deltaTime,
            float hungerDrainPerSec,
            float thirstDrainPerSec,
            float hygieneIncreasePerSec,
            bool isNearHeatSource,
            bool isColdNight,
            float tempChangePerSec)
        {
            if (IsDead) return;

            ModifyHunger(-hungerDrainPerSec * deltaTime);
            ModifyThirst(-thirstDrainPerSec * deltaTime);
            ModifyHygiene(hygieneIncreasePerSec * deltaTime); // Tăng dần từ 0 -> 150

            // Ràng buộc loại trừ Hồi nhiệt vs Tụt nhiệt (D-17)
            if (isNearHeatSource)
            {
                ModifyTemperature(tempChangePerSec * deltaTime);
            }
            else if (isColdNight)
            {
                ModifyTemperature(-tempChangePerSec * deltaTime);
            }

            // Đếm số thanh chạm ngưỡng nguy hiểm để cộng dồn DoT (5% MaxHP / 2s mỗi thanh)
            int criticalCount = 0;
            if (CurrentHunger <= 0f) criticalCount++;
            if (CurrentThirst <= 0f) criticalCount++;
            if (CurrentTemperature <= 0f) criticalCount++;
            if (CurrentHygiene >= MaxStat) criticalCount++;

            if (criticalCount > 0)
            {
                _dotTimer += deltaTime;
                if (_dotTimer >= 2f)
                {
                    _dotTimer -= 2f;
                    float dotPercent = _config != null ? _config.starvationDotPercentPerSec : 0.05f;
                    TakeDamage(MaxStat * dotPercent * criticalCount);
                }
            }
            else
            {
                _dotTimer = 0f;
            }
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f) return;

            CurrentHP = Mathf.Clamp(CurrentHP - amount, 0f, MaxStat);
            GameEvents.RaiseHealthChanged(CurrentHP, MaxStat);

            if (IsDead)
            {
                GameEvents.RaisePlayerDied();
            }
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;

            CurrentHP = Mathf.Clamp(CurrentHP + amount, 0f, MaxStat);
            GameEvents.RaiseHealthChanged(CurrentHP, MaxStat);
        }

        public void ModifyHunger(float delta)
        {
            CurrentHunger = Mathf.Clamp(CurrentHunger + delta, 0f, MaxStat);
            GameEvents.RaiseHungerChanged(CurrentHunger, MaxStat);
        }

        public void ModifyThirst(float delta)
        {
            CurrentThirst = Mathf.Clamp(CurrentThirst + delta, 0f, MaxStat);
            GameEvents.RaiseThirstChanged(CurrentThirst, MaxStat);
        }

        public void ModifyTemperature(float delta)
        {
            CurrentTemperature = Mathf.Clamp(CurrentTemperature + delta, 0f, MaxStat);
            GameEvents.RaiseTemperatureChanged(CurrentTemperature, MaxStat);
        }

        public void ModifyHygiene(float delta)
        {
            CurrentHygiene = Mathf.Clamp(CurrentHygiene + delta, 0f, MaxStat);
            GameEvents.RaiseHygieneChanged(CurrentHygiene, MaxStat);
        }

        public void ResetHygiene()
        {
            CurrentHygiene = 0f;
            GameEvents.RaiseHygieneChanged(CurrentHygiene, MaxStat);
        }

        public void BroadcastAll()
        {
            GameEvents.RaiseHealthChanged(CurrentHP, MaxStat);
            GameEvents.RaiseHungerChanged(CurrentHunger, MaxStat);
            GameEvents.RaiseThirstChanged(CurrentThirst, MaxStat);
            GameEvents.RaiseTemperatureChanged(CurrentTemperature, MaxStat);
            GameEvents.RaiseHygieneChanged(CurrentHygiene, MaxStat);
        }
        public void RestoreState(float hp, float hunger, float thirst, float temperature, float hygiene)
        {
            CurrentHP = Mathf.Clamp(hp, 1f, MaxStat);
            CurrentHunger = Mathf.Clamp(hunger, 0f, MaxStat);
            CurrentThirst = Mathf.Clamp(thirst, 0f, MaxStat);
            CurrentTemperature = Mathf.Clamp(temperature, 0f, MaxStat);
            CurrentHygiene = Mathf.Clamp(hygiene, 0f, MaxStat);
            _dotTimer = 0f;
            BroadcastAll();
        }
    }
}
