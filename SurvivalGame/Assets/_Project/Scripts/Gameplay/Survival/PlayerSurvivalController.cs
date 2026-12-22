using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;

namespace SurvivalGame.Gameplay.Survival
{
    public class PlayerSurvivalController : MonoBehaviour, IDamageable
    {
        [Header("Cấu hình dữ liệu (Flyweight SO)")]
        [SerializeField] private WorldConfigSO _worldConfig;

        [Header("Trạng thái môi trường (Nối với Time/Weather & Campfire)")]
        [SerializeField] private bool _isNearHeatSource;
        [SerializeField] private bool _isColdNight;

        [Header("Theo dõi trực tiếp khi Play (Chỉ đọc)")]
        [SerializeField] private float _debugHP;
        [SerializeField] private float _debugMaxHP;
        [SerializeField] private float _debugHunger;
        [SerializeField] private float _debugThirst;
        [SerializeField] private float _debugTemp;
        [SerializeField] private float _debugHygiene;

        private readonly HashSet<object> _activeHeatSources = new HashSet<object>();
        private PlayerInventoryController _playerInventory;
        private PlayerController _playerController;

        public SurvivalStatsModel Model { get; private set; }
        public float CurrentHP => Model != null ? Model.CurrentHP : 0f;
        public float MaxHP => Model != null ? Model.MaxHP : 150f;

        private void Awake()
        {
            _playerInventory = GetComponent<PlayerInventoryController>();
            _playerController = GetComponent<PlayerController>();
            Model = new SurvivalStatsModel(_worldConfig);
            SyncDebugFields();
        }

        private void OnEnable()
        {
            GameEvents.OnTimePhaseChanged += HandleTimePhaseChanged;
            GameEvents.OnEquipmentChanged += SyncEquipmentBonuses;
        }

        private void OnDisable()
        {
            GameEvents.OnTimePhaseChanged -= HandleTimePhaseChanged;
            GameEvents.OnEquipmentChanged -= SyncEquipmentBonuses;
        }

        private void Start()
        {
            SyncEquipmentBonuses();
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
                float penaltyDmg = Model.MaxHP * penaltyRatio;

                Model.TakeDamage(penaltyDmg);
                AudioEvents.RaiseSfx(SfxType.PlayerHurt);

                PlayerController ctrl = playerController != null ? playerController : _playerController;
                ctrl?.ApplyStun(stunDuration);

                Debug.Log($"[Survival] Dùng {item.displayName} (Đồ sống/Bẩn) -> -{penaltyDmg:F1} HP & Choáng {stunDuration:F1}s!");
            }
            else
            {
                AudioEvents.RaiseSfx(SfxType.UiClick, 0.9f);
                Debug.Log($"[Survival] Dùng {item.displayName} an toàn -> HP:{Model.CurrentHP:F0}/{Model.MaxHP:F0} Đói:{Model.CurrentHunger:F0} Khát:{Model.CurrentThirst:F0}");
            }

            SyncDebugFields();
            return true;
        }

        public void SyncEquipmentBonuses()
        {
            if (_playerInventory == null || _playerInventory.Model == null) return;

            float hpBonus = _playerInventory.Model.GetArmorMaxHpBonus();
            float speedBonus = _playerInventory.Model.GetShoesMoveSpeedBonus();

            Model?.SetBonusMaxHP(hpBonus);
            _playerController?.SetBonusMoveSpeed(speedBonus);
            SyncDebugFields();
        }

        public void TakeDamage(DamageInfo info)
        {
            Model?.TakeDamage(info.Amount);
            if (info.Amount > 0f)
            {
                _playerInventory?.Model?.DamageEquippedArmor(1);
                if (CurrentHP > 0f)
                    AudioEvents.RaiseSfx(SfxType.PlayerHurt);
            }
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

        public void RestoreSurvivalStats(float hp, float hunger, float thirst, float temperature, float hygiene)
        {
            if (Model == null) return;
            SyncEquipmentBonuses();
            Model.RestoreState(hp, hunger, thirst, temperature, hygiene);
            SyncDebugFields();
        }

        private void SyncDebugFields()
        {
            if (Model == null) return;
            _debugHP = Model.CurrentHP;
            _debugMaxHP = Model.MaxHP;
            _debugHunger = Model.CurrentHunger;
            _debugThirst = Model.CurrentThirst;
            _debugTemp = Model.CurrentTemperature;
            _debugHygiene = Model.CurrentHygiene;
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
            Debug.Log($"[Survival] Đói: {_debugHunger:F1} | HP: {_debugHP:F1}/{_debugMaxHP:F1}");
        }
    }
}