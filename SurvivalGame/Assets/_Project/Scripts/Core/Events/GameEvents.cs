using System;
using UnityEngine;

namespace SurvivalGame.Core
{
    public static class GameEvents
    {
        // --- Thời gian & Thời tiết ---
        public static event Action<int, int, int> OnTimeChanged;       // day, hour, minute
        public static event Action<TimePhase> OnTimePhaseChanged;
        public static event Action<int> OnDuskStageChanged;            // 0 = không phải Hoàng hôn, 1/2/3 = bậc Hoàng hôn
        public static event Action<int> OnDawnReached;                 // Mốc 05:00: Auto-save + đốt Zombie + tăng ngày
        public static event Action<WeatherState> OnWeatherChanged;
        public static event Action OnRainEnded;                        // Hết mưa 60s: hồi hồ nước & mọc tài nguyên

        // --- Chỉ số sinh tồn & Nhân vật (MVP) ---
        public static event Action<float, float> OnHealthChanged;      // current, max
        public static event Action<float, float> OnHungerChanged;
        public static event Action<float, float> OnThirstChanged;
        public static event Action<float, float> OnTemperatureChanged;
        public static event Action<bool> OnColdExposureChanged;        // true khi ngoài vùng lửa vào ban đêm (viền sương giá HUD)
        public static event Action<float, float> OnHygieneChanged;
        public static event Action OnPlayerDied;

        // --- Chiến đấu & Khai thác ---
        public static event Action<int> OnEnemyKilled;                 // spReward (đọc từ EntityStatsSO)
        public static event Action<MonoBehaviour> OnPlayerMinedResource; // Báo cho Thú Khai Thác đào cùng mục tiêu

        // --- Túi đồ, Trang bị & Căn cứ ---
        public static event Action OnInventoryChanged;
        public static event Action<int> OnHotbarSelectionChanged;
        public static event Action OnEquipmentChanged;
        public static event Action<int, int> OnDefenseCapChanged;      // used, maxCap
        public static event Action<MonoBehaviour, float> OnBuildingDismantled; // building, savedHpRatio

        // --- Phản hồi HUD trực quan (Strict MVP — Bước 12.5b) ---
        public static event Action<string, int, Vector3> OnItemPickedUp; // itemDisplayName, amount, worldPos
        public static event Action<string, bool> OnHudToastRequested;    // message, isWarning
        public static event Action<float> OnPlayerStunned;               // durationSeconds
        public static event Action OnHomeFootArrowRequested;             // Nhấn nút La bàn -> bật mũi tên dưới chân 5s
        public static event Action<float, Vector3, bool> OnPlayerDamaged; // damageAmount, sourceWorldPos, isCombatHit

        // --- Hàm phát sự kiện (Raise) ---
        public static void RaiseTimeChanged(int day, int hour, int minute) => OnTimeChanged?.Invoke(day, hour, minute);
        public static void RaiseTimePhaseChanged(TimePhase phase) => OnTimePhaseChanged?.Invoke(phase);
        public static void RaiseDuskStageChanged(int stage) => OnDuskStageChanged?.Invoke(stage);
        public static void RaiseDawnReached(int newDay) => OnDawnReached?.Invoke(newDay);
        public static void RaiseWeatherChanged(WeatherState weather) => OnWeatherChanged?.Invoke(weather);
        public static void RaiseRainEnded() => OnRainEnded?.Invoke();

        public static void RaiseHealthChanged(float current, float max) => OnHealthChanged?.Invoke(current, max);
        public static void RaiseHungerChanged(float current, float max) => OnHungerChanged?.Invoke(current, max);
        public static void RaiseThirstChanged(float current, float max) => OnThirstChanged?.Invoke(current, max);
        public static void RaiseTemperatureChanged(float current, float max) => OnTemperatureChanged?.Invoke(current, max);
        public static void RaiseColdExposureChanged(bool isNightChilled) => OnColdExposureChanged?.Invoke(isNightChilled);
        public static void RaiseHygieneChanged(float current, float max) => OnHygieneChanged?.Invoke(current, max);
        public static void RaisePlayerDied() => OnPlayerDied?.Invoke();

        public static void RaiseEnemyKilled(int spReward) => OnEnemyKilled?.Invoke(spReward);
        public static void RaisePlayerMinedResource(MonoBehaviour node) => OnPlayerMinedResource?.Invoke(node);

        public static void RaiseInventoryChanged() => OnInventoryChanged?.Invoke();
        public static void RaiseHotbarSelectionChanged(int slotIndex) => OnHotbarSelectionChanged?.Invoke(slotIndex);
        public static void RaiseEquipmentChanged() => OnEquipmentChanged?.Invoke();
        public static void RaiseDefenseCapChanged(int used, int maxCap) => OnDefenseCapChanged?.Invoke(used, maxCap);
        public static void RaiseBuildingDismantled(MonoBehaviour building, float savedHpRatio) => OnBuildingDismantled?.Invoke(building, savedHpRatio);

        public static void RaiseItemPickedUp(string itemName, int amount, Vector3 worldPos) => OnItemPickedUp?.Invoke(itemName, amount, worldPos);
        public static void RaiseHudToast(string message, bool isWarning = true) => OnHudToastRequested?.Invoke(message, isWarning);
        public static void RaisePlayerStunned(float durationSeconds) => OnPlayerStunned?.Invoke(durationSeconds);
        public static void RaiseHomeFootArrowRequested() => OnHomeFootArrowRequested?.Invoke();
        public static void RaisePlayerDamaged(float damageAmount, Vector3 sourceWorldPos, bool isCombatHit)
            => OnPlayerDamaged?.Invoke(damageAmount, sourceWorldPos, isCombatHit);

        // Gọi khi chuyển Scene để tránh rò rỉ bộ nhớ từ các listener cũ
        public static void ClearAll()
        {
            OnTimeChanged = null;
            OnTimePhaseChanged = null;
            OnDuskStageChanged = null;
            OnDawnReached = null;
            OnWeatherChanged = null;
            OnRainEnded = null;
            OnHealthChanged = null;
            OnHungerChanged = null;
            OnThirstChanged = null;
            OnTemperatureChanged = null;
            OnColdExposureChanged = null;
            OnHygieneChanged = null;
            OnPlayerDied = null;
            OnEnemyKilled = null;
            OnPlayerMinedResource = null;
            OnInventoryChanged = null;
            OnHotbarSelectionChanged = null;
            OnEquipmentChanged = null;
            OnDefenseCapChanged = null;
            OnBuildingDismantled = null;
            OnItemPickedUp = null;
            OnHudToastRequested = null;
            OnPlayerStunned = null;
            OnHomeFootArrowRequested = null;
            OnPlayerDamaged = null;
        }
    }
}