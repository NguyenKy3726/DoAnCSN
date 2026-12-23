using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;

namespace SurvivalGame.Gameplay.Survival
{
    public class SurvivalStatsModel
    {
        private readonly WorldConfigSO _config;
        private float _dotTimer;
        private float _bonusMaxHP;

        public float MaxStat => _config != null ? _config.maxSurvivalStat : 150f;
        public float MaxHP => MaxStat + _bonusMaxHP;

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
            _bonusMaxHP = 0f;
            CurrentHP = MaxHP;
            CurrentHunger = MaxStat;
            CurrentThirst = MaxStat;
            CurrentTemperature = MaxStat;
            CurrentHygiene = 0f;
            _dotTimer = 0f;
            BroadcastAll();
        }

        /// <summary>
        /// Cập nhật thưởng Max HP từ Áo giáp đang mặc (FS-07 / FS-29).
        /// </summary>
        public void SetBonusMaxHP(float bonusMaxHP)
        {
            float clampedBonus = Mathf.Max(0f, bonusMaxHP);
            if (Mathf.Approximately(_bonusMaxHP, clampedBonus)) return;

            float prevMax = MaxHP;
            _bonusMaxHP = clampedBonus;
            float newMax = MaxHP;

            if (newMax > prevMax && !IsDead)
                CurrentHP = Mathf.Min(newMax, CurrentHP + (newMax - prevMax));
            else
                CurrentHP = Mathf.Clamp(CurrentHP, 0f, newMax);

            GameEvents.RaiseHealthChanged(CurrentHP, MaxHP);
        }

        /// <summary>
        /// Cập nhật chỉ số sinh tồn mỗi khung hình.
        /// Ràng buộc loại trừ cứng D-17: Trong vùng lửa -> TẮT tụt nhiệt hoàn toàn (kể cả khi đã 150/150) & chỉ hồi nhiệt.
        /// </summary>
        public void Tick(
            float deltaTime,
            float hungerDrainPerSec,
            float thirstDrainPerSec,
            float hygieneIncreasePerSec,
            bool isNearHeatSource,
            bool isColdNight,
            float tempDayDrainPerSec,
            float tempNightDrainPerSec,
            float tempHeatRegenPerSec)
        {
            if (IsDead) return;

            ModifyHunger(-hungerDrainPerSec * deltaTime);
            ModifyThirst(-thirstDrainPerSec * deltaTime);
            ModifyHygiene(hygieneIncreasePerSec * deltaTime);

            // Ràng buộc loại trừ cứng (D-17 / AC-099)
            if (isNearHeatSource)
            {
                if (CurrentTemperature < MaxStat)
                    ModifyTemperature(tempHeatRegenPerSec * deltaTime);
            }
            else if (isColdNight)
            {
                ModifyTemperature(-tempNightDrainPerSec * deltaTime);
            }
            else
            {
                ModifyTemperature(-tempDayDrainPerSec * deltaTime);
            }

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
                    TakeDamage(MaxHP * dotPercent * criticalCount);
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

            CurrentHP = Mathf.Clamp(CurrentHP - amount, 0f, MaxHP);
            GameEvents.RaiseHealthChanged(CurrentHP, MaxHP);

            if (IsDead)
                GameEvents.RaisePlayerDied();
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;

            CurrentHP = Mathf.Clamp(CurrentHP + amount, 0f, MaxHP);
            GameEvents.RaiseHealthChanged(CurrentHP, MaxHP);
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
            GameEvents.RaiseHealthChanged(CurrentHP, MaxHP);
            GameEvents.RaiseHungerChanged(CurrentHunger, MaxStat);
            GameEvents.RaiseThirstChanged(CurrentThirst, MaxStat);
            GameEvents.RaiseTemperatureChanged(CurrentTemperature, MaxStat);
            GameEvents.RaiseHygieneChanged(CurrentHygiene, MaxStat);
        }

        public void RestoreState(float hp, float hunger, float thirst, float temperature, float hygiene)
        {
            CurrentHP = Mathf.Clamp(hp, 1f, MaxHP);
            CurrentHunger = Mathf.Clamp(hunger, 0f, MaxStat);
            CurrentThirst = Mathf.Clamp(thirst, 0f, MaxStat);
            CurrentTemperature = Mathf.Clamp(temperature, 0f, MaxStat);
            CurrentHygiene = Mathf.Clamp(hygiene, 0f, MaxStat);
            _dotTimer = 0f;
            BroadcastAll();
        }
    }
}