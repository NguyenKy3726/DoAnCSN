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
        [SerializeField] private bool _debugNightColdExposed;

        private readonly HashSet<object> _activeHeatSources = new HashSet<object>();
        private PlayerInventoryController _playerInventory;
        private PlayerController _playerController;
        private PlayerCharacterController _playerCharacter;
        private bool _lastNightColdExposed;

        public SurvivalStatsModel Model { get; private set; }
        public float CurrentHP => Model != null ? Model.CurrentHP : 0f;
        public float MaxHP => Model != null ? Model.MaxHP : 150f;
        public bool IsNightColdExposed => !_isNearHeatSource && _isColdNight;

        private void Awake()
        {
            _playerInventory = GetComponent<PlayerInventoryController>();
            _playerController = GetComponent<PlayerController>();
            TryGetComponent(out _playerCharacter);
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
            NotifyColdExposureIfChanged(forceBroadcast: true);
        }

        private void HandleTimePhaseChanged(TimePhase phase)
        {
            _isColdNight = (phase == TimePhase.Night);
            NotifyColdExposureIfChanged(forceBroadcast: false);
        }

        private void Update()
        {
            if (Model == null || Model.IsDead) return;

            float drainMult = _playerCharacter != null ? _playerCharacter.HungerThirstDrainMultiplier : 1f;
            float nightTempMult = _playerCharacter != null ? _playerCharacter.NightTempDrainMultiplier : 1f;

            float hungerPerSec = ((_worldConfig != null ? _worldConfig.hungerDrainPerMin : 6.25f) * drainMult) / 60f;
            float thirstPerSec = ((_worldConfig != null ? _worldConfig.thirstDrainPerMin : 6.25f) * drainMult) / 60f;
            float hygienePerSec = (_worldConfig != null ? _worldConfig.hygieneDrainPerMin : 3.125f) / 60f;

            float tempDayDrainPerSec = (_worldConfig != null ? _worldConfig.tempDayDrainPerMin : 6.25f) / 60f;
            float tempNightDrainPerSec = ((_worldConfig != null ? _worldConfig.tempNightDrainPerMin : 12.5f) * nightTempMult) / 60f;
            float tempHeatRegenPerSec = (_worldConfig != null ? _worldConfig.tempHeatRegenPerMin : 18.75f) / 60f;

            Model.Tick(
                Time.deltaTime,
                hungerPerSec,
                thirstPerSec,
                hygienePerSec,
                _isNearHeatSource,
                _isColdNight,
                tempDayDrainPerSec,
                tempNightDrainPerSec,
                tempHeatRegenPerSec);

            NotifyColdExposureIfChanged(forceBroadcast: false);
            SyncDebugFields();
        }

        public bool ConsumeItem(ItemDataSO item, PlayerController playerController = null)
        {
            if (item == null || item.category != ItemCategory.Consumable || Model == null || Model.IsDead)
                return false;

            float percentHeal = item.hpRestoreMaxHpPercent > 0f ? Model.MaxHP * item.hpRestoreMaxHpPercent : 0f;
            float totalHeal = Mathf.Max(0f, item.hpRestore) + percentHeal;

            bool isPureHealItem = totalHeal > 0f
                && Mathf.Abs(item.hungerRestore) < 0.001f
                && Mathf.Abs(item.thirstRestore) < 0.001f
                && !item.causesRawFoodPenalty;

            // Tránh tiêu hao lãng phí Băng gạc khi HP đã đầy 100%
            if (isPureHealItem && Model.CurrentHP >= Model.MaxHP - 0.001f)
            {
                GameEvents.RaiseHudToast("Máu đã đầy 100%!", isWarning: false);
                Debug.Log($"[Survival] Máu đã đầy ({Model.CurrentHP:F0}/{Model.MaxHP:F0}), không cần dùng {item.displayName}.");
                return false;
            }

            if (totalHeal > 0f) Model.Heal(totalHeal);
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

                int slowPct = Mathf.RoundToInt((_worldConfig != null ? _worldConfig.stunSlowPercent : 0.40f) * 100f);
                GameEvents.RaiseHudToast(
                    $"Thực phẩm/nước chưa chế biến gây ngộ độc! (-{penaltyDmg:F0} HP, -{slowPct}% tốc trong {stunDuration:F0}s)",
                    isWarning: true);

                Debug.Log($"[Survival] Dùng {item.displayName} (Đồ sống/Bẩn) -> -{penaltyDmg:F1} HP & Choáng {stunDuration:F1}s!");
            }
            else
            {
                AudioEvents.RaiseSfx(SfxType.UiClick, 0.9f);
                string healInfo = totalHeal > 0f ? $" (+{totalHeal:F1} HP)" : string.Empty;
                Debug.Log($"[Survival] Dùng {item.displayName}{healInfo} -> HP:{Model.CurrentHP:F1}/{Model.MaxHP:F0} Đói:{Model.CurrentHunger:F0} Khát:{Model.CurrentThirst:F0}");
            }

            SyncDebugFields();
            return true;
        }

        public void SyncEquipmentBonuses()
        {
            if (_playerCharacter == null)
                TryGetComponent(out _playerCharacter);

            float armorHpBonus = (_playerInventory != null && _playerInventory.Model != null)
                ? _playerInventory.Model.GetArmorMaxHpBonus()
                : 0f;
            float shoesSpeedBonus = (_playerInventory != null && _playerInventory.Model != null)
                ? _playerInventory.Model.GetShoesMoveSpeedBonus()
                : 0f;

            float charHpBonus = _playerCharacter != null ? _playerCharacter.BonusMaxHP : 0f;
            float charSpeedBonus = _playerCharacter != null ? _playerCharacter.BonusMoveSpeed : 0f;

            Model?.SetBonusMaxHP(armorHpBonus + charHpBonus);
            _playerController?.SetBonusMoveSpeed(shoesSpeedBonus + charSpeedBonus);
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

        public void SetNearHeatSource(bool value)
        {
            _isNearHeatSource = value;
            NotifyColdExposureIfChanged(forceBroadcast: false);
        }

        public void RegisterHeatSource(object source)
        {
            if (source == null) return;
            _activeHeatSources.Add(source);
            _isNearHeatSource = _activeHeatSources.Count > 0;
            NotifyColdExposureIfChanged(forceBroadcast: false);
        }

        public void UnregisterHeatSource(object source)
        {
            if (source == null) return;
            _activeHeatSources.Remove(source);
            _isNearHeatSource = _activeHeatSources.Count > 0;
            NotifyColdExposureIfChanged(forceBroadcast: false);
        }

        public void SetColdNight(bool value)
        {
            _isColdNight = value;
            NotifyColdExposureIfChanged(forceBroadcast: false);
        }

        public void RestoreSurvivalStats(float hp, float hunger, float thirst, float temperature, float hygiene)
        {
            if (Model == null) return;
            SyncEquipmentBonuses();
            Model.RestoreState(hp, hunger, thirst, temperature, hygiene);
            NotifyColdExposureIfChanged(forceBroadcast: true);
            SyncDebugFields();
        }

        private void NotifyColdExposureIfChanged(bool forceBroadcast)
        {
            bool exposed = IsNightColdExposed;
            if (!forceBroadcast && exposed == _lastNightColdExposed) return;

            _lastNightColdExposed = exposed;
            _debugNightColdExposed = exposed;
            GameEvents.RaiseColdExposureChanged(exposed);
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
            _debugNightColdExposed = IsNightColdExposed;
        }

        [ContextMenu("Test: Nhận 40 Sát thương")]
        private void TestTakeDamage()
        {
            TakeDamage(new DamageInfo(40f, ToolType.Unarmed, null, false));
            Debug.Log($"[Survival] HP còn lại: {CurrentHP:F1}/{MaxHP:F0}");
        }

        [ContextMenu("Test: Tăng +30 Nhu cầu Vệ sinh")]
        private void TestAddHygiene()
        {
            Model?.ModifyHygiene(30f);
            SyncDebugFields();
            Debug.Log($"[Survival] Nhu cầu Vệ sinh: {_debugHygiene:F1}/150");
        }

        [ContextMenu("Test 12.4b: Đặt Nhiệt độ xuống 20/150 (Xem viền sương giá & hồi trong lửa)")]
        private void TestLowTemperature()
        {
            if (Model == null) return;
            Model.ModifyTemperature(20f - Model.CurrentTemperature);
            SyncDebugFields();
            Debug.Log($"[Survival Test] Nhiệt độ hiện tại: {_debugTemp:F1}/150");
        }
    }
}