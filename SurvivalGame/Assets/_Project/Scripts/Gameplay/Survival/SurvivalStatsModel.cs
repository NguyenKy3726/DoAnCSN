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
        public float CurrentHygiene { get; private set; }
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
            CurrentHygiene = MaxStat;
            _dotTimer = 0f;
            BroadcastAll();
        }

        public void Tick(
            float deltaTime,
            float hungerDrainPerSec,
            float thirstDrainPerSec,
            float hygieneDrainPerSec,
            bool isNearHeatSource,
            bool isColdNight,
            float tempChangePerSec)
        {
            if (IsDead) return;

            ModifyHunger(-hungerDrainPerSec * deltaTime);
            ModifyThirst(-thirstDrainPerSec * deltaTime);
            ModifyHygiene(-hygieneDrainPerSec * deltaTime);

            // Ràng buộc loại trừ Hồi nhiệt vs Tụt nhiệt (File 3 Mục 3.2)
            if (isNearHeatSource)
            {
                ModifyTemperature(tempChangePerSec * deltaTime);
            }
            else if (isColdNight)
            {
                ModifyTemperature(-tempChangePerSec * deltaTime);
            }

            // Đói, Khát hoặc Nhiệt độ chạm 0 -> rút 5% MaxHP mỗi 2 giây
            if (CurrentHunger <= 0f || CurrentThirst <= 0f || CurrentTemperature <= 0f)
            {
                _dotTimer += deltaTime;
                if (_dotTimer >= 2f)
                {
                    _dotTimer -= 2f;
                    float dotPercent = _config != null ? _config.starvationDotPercentPerSec : 0.05f;
                    TakeDamage(MaxStat * dotPercent);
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

        public void BroadcastAll()
        {
            GameEvents.RaiseHealthChanged(CurrentHP, MaxStat);
            GameEvents.RaiseHungerChanged(CurrentHunger, MaxStat);
            GameEvents.RaiseThirstChanged(CurrentThirst, MaxStat);
            GameEvents.RaiseTemperatureChanged(CurrentTemperature, MaxStat);
            GameEvents.RaiseHygieneChanged(CurrentHygiene, MaxStat);
        }
    }
}