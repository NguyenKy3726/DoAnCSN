using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using System.Collections.Generic;
using SurvivalGame.Gameplay.Player;

namespace SurvivalGame.Gameplay.Survival
{
    public class PlayerSurvivalController : MonoBehaviour, IDamageable
    {
        /// <summary>
        /// Tiêu thụ vật phẩm Consumable (đồ ăn/uống): hồi các chỉ số theo ItemDataSO
        /// và áp dụng phạt đồ sống/nước bẩn (trừ % MaxHP + Choáng đọc từ WorldConfigSO).
        /// </summary>
        public bool ConsumeItem(ItemDataSO item, PlayerController playerController = null)
        {
            if (item == null || item.category != ItemCategory.Consumable || Model == null || Model.IsDead)
                return false;

            if (item.hpRestore > 0f) Model.Heal(item.hpRestore);
            if (Mathf.Abs(item.hungerRestore) > 0.001f) Model.ModifyHunger(item.hungerRestore);
            if (Mathf.Abs(item.thirstRestore) > 0.001f) Model.ModifyThirst(item.thirstRestore);
            if (Mathf.Abs(item.hygieneChange) > 0.001f) Model.ModifyHygiene(item.hygieneChange);

            if (item.causesRawFoodPenalty)
            {
                float penaltyRatio = _worldConfig != null ? _worldConfig.rawFoodHpPenaltyPercent : 0.05f;
                float stunDuration = _worldConfig != null ? _worldConfig.rawFoodStunSeconds : 5f;
                float penaltyDmg = Model.MaxStat * penaltyRatio;

                Model.TakeDamage(penaltyDmg);
                AudioEvents.RaiseSfx(SfxType.PlayerHurt);

                PlayerController ctrl = playerController != null ? playerController : GetComponent<PlayerController>();
                ctrl?.ApplyStun(stunDuration);

                Debug.Log($"[Survival] Dùng {item.displayName} (Đồ sống/Bẩn) -> -{penaltyDmg:F1} HP & Choáng {stunDuration:F1}s!");
            }
            else
            {
                AudioEvents.RaiseSfx(SfxType.UiClick, 0.9f);
                Debug.Log($"[Survival] Dùng {item.displayName} an toàn -> HP:{Model.CurrentHP:F0} Đói:{Model.CurrentHunger:F0} Khát:{Model.CurrentThirst:F0}");
            }

            SyncDebugFields();
            return true;
        }
        [Header("Cấu hình dữ liệu (Flyweight SO)")]
        [SerializeField] private WorldConfigSO _worldConfig;

        [Header("Trạng thái môi trường (Nối với Time/Weather & Campfire)")]
        [SerializeField] private bool _isNearHeatSource;
        [SerializeField] private bool _isColdNight;

        [Header("Theo dõi trực tiếp khi Play (Chỉ đọc)")]
        [SerializeField] private float _debugHP;
        [SerializeField] private float _debugHunger;
        [SerializeField] private float _debugThirst;
        [SerializeField] private float _debugTemp;
        [SerializeField] private float _debugHygiene;

        private readonly HashSet<object> _activeHeatSources = new HashSet<object>();
        public SurvivalStatsModel Model { get; private set; }
        public float CurrentHP => Model != null ? Model.CurrentHP : 0f;
        public float MaxHP => Model != null ? Model.MaxStat : 150f;

        private void Awake()
        {
            Model = new SurvivalStatsModel(_worldConfig);
            SyncDebugFields();
        }
        private void OnEnable()
        {
            GameEvents.OnTimePhaseChanged += HandleTimePhaseChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnTimePhaseChanged -= HandleTimePhaseChanged;
        }

        private void HandleTimePhaseChanged(TimePhase phase)
        {
            _isColdNight = (phase == TimePhase.Night);
        }
        private void Update()
        {
            if (Model == null || Model.IsDead) return;

            float hungerPerSec = (_worldConfig != null ? _worldConfig.hungerDrainPerMin : 6.25f) / 60f;
            float thirstPerSec = (_worldConfig != null ? _worldConfig.thirstDrainPerMin : 6.25f) / 60f;
            float hygienePerSec = (_worldConfig != null ? _worldConfig.hygieneDrainPerMin : 3.125f) / 60f;
            float tempPerSec = (_worldConfig != null ? _worldConfig.tempChangePerMin : 10f) / 60f;

            Model.Tick(
                Time.deltaTime,
                hungerPerSec,
                thirstPerSec,
                hygienePerSec,
                _isNearHeatSource,
                _isColdNight,
                tempPerSec);

            SyncDebugFields();
        }

        public void TakeDamage(DamageInfo info)
        {
            Model?.TakeDamage(info.Amount);
            if (info.Amount > 0f && CurrentHP > 0f)
                AudioEvents.RaiseSfx(SfxType.PlayerHurt);
            SyncDebugFields();
            Debug.Log($"[PlayerSurvival] Player nhận {info.Amount:F1} sát thương -> HP còn: {CurrentHP:F1}/{MaxHP:F1}");
        }

        public void SetNearHeatSource(bool value) => _isNearHeatSource = value;
        public void RegisterHeatSource(object source)
        {
            if (source == null) return;
            _activeHeatSources.Add(source);
            _isNearHeatSource = _activeHeatSources.Count > 0;
        }

        public void UnregisterHeatSource(object source)
        {
            if (source == null) return;
            _activeHeatSources.Remove(source);
            _isNearHeatSource = _activeHeatSources.Count > 0;
        }
        public void SetColdNight(bool value) => _isColdNight = value;

        private void SyncDebugFields()
        {
            if (Model == null) return;
            _debugHP = Model.CurrentHP;
            _debugHunger = Model.CurrentHunger;
            _debugThirst = Model.CurrentThirst;
            _debugTemp = Model.CurrentTemperature;
            _debugHygiene = Model.CurrentHygiene;
        }
        public void RestoreSurvivalStats(float hp, float hunger, float thirst, float temperature, float hygiene)
        {
            if (Model == null) return;
            Model.RestoreState(hp, hunger, thirst, temperature, hygiene);
            SyncDebugFields();
        }
        [ContextMenu("Test: Nhận 20 Sát thương")]
        private void TestTakeDamage()
        {
            TakeDamage(new DamageInfo(20f, ToolType.Unarmed, null, false));
            Debug.Log($"[Survival] HP còn lại: {CurrentHP}/{MaxHP}");
        }

        [ContextMenu("Test: Ăn thịt (+30 Đói, +15 HP)")]
        private void TestEatFood()
        {
            Model?.ModifyHunger(30f);
            Model?.Heal(15f);
            SyncDebugFields();
            Debug.Log($"[Survival] Đói: {_debugHunger:F1} | HP: {_debugHP:F1}");
        }
    }
}