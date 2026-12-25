using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Survival;
using SurvivalGame.Systems.Defense;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Gameplay.Towers
{
    /// <summary>
    /// Tháp Hào quang (Speed Down / Power Down / Healing Tower) kế thừa BaseBuilding (FS-33 / D-18 / AC-084).
    /// - SpeedDown (R=7m): -35% tốc chạy & tốc đánh Zombie (không cộng dồn cùng loại).
    /// - PowerDown (R=7m): -30% sát thương Zombie (không cộng dồn cùng loại).
    /// - Healing (R=6m): +3 HP/s cho Player & +15 HP/s cho Công trình đồng minh (CỘNG DỒN cùng loại).
    /// Đọc 100% thông số từ BuildingDataSO (Zero-Hardcode).
    /// </summary>
    public class AuraTower : BaseBuilding
    {
        [Header("Bộ lọc quét Hào quang")]
        [SerializeField] private LayerMask _enemyLayerMask;       // Tích 'Enemy' (dùng cho SpeedDown & PowerDown)
        [SerializeField] private LayerMask _allyLayerMask = ~0;   // Quét các công trình xung quanh (dùng cho Healing)
        [SerializeField] private bool _canHealSelf = false;       // Healing Tower không tự hồi máu cho chính nó

        [Header("Debug Gizmos")]
        [SerializeField] private bool _drawAuraGizmo = true;

        private float _pulseTimer;
        private bool _isCapRegistered;
        private PlayerSurvivalController _cachedPlayerSurvival;

        public AuraType CurrentAuraType => _data != null ? _data.auraType : AuraType.None;
        public float AuraRadius => _data != null ? _data.attackRange : 0f;
        public float PulseInterval => (_data != null && _data.attackInterval > 0f) ? _data.attackInterval : 1f;
        public float EffectValue => _data != null ? _data.auraEffectValue : 0f;
        public float PlayerHealPerPulse => _data != null ? _data.auraPlayerHealPerPulse : 0f;
        public float BuildingFlatHealPerPulse => _data != null ? _data.auraBuildingFlatHealPerPulse : 0f;
        public int DefenseCapCost => _data != null ? _data.defenseCapCost : 0;

        public override void Initialize(
            BuildingDataSO data,
            Vector2Int cellPos,
            GridSystem gridSystem,
            WorldConfigSO worldConfig,
            float hpRatio = 1f)
        {
            base.Initialize(data, cellPos, gridSystem, worldConfig, hpRatio);
            RegisterDefenseCap();
        }

        protected override void Start()
        {
            base.Start();
            RegisterDefenseCap();
            _cachedPlayerSurvival = FindFirstObjectByType<PlayerSurvivalController>();
        }

        protected override void Update()
        {
            base.Update();

            if (_data == null || CurrentAuraType == AuraType.None || AuraRadius <= 0f) return;

            _pulseTimer -= Time.deltaTime;
            if (_pulseTimer <= 0f)
            {
                EmitAuraPulse();
                _pulseTimer = PulseInterval;
            }
        }

        /// <summary>
        /// Phát 1 nhịp hào quang tùy theo AuraType cấu hình trong BuildingDataSO.
        /// </summary>
        private void EmitAuraPulse()
        {
            switch (CurrentAuraType)
            {
                case AuraType.SpeedDown:
                    ApplyDebuffPulse(isSpeedDown: true);
                    break;

                case AuraType.PowerDown:
                    ApplyDebuffPulse(isSpeedDown: false);
                    break;

                case AuraType.Healing:
                    ApplyHealingPulse();
                    break;
            }
        }

        private void ApplyDebuffPulse(bool isSpeedDown)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, AuraRadius, _enemyLayerMask);
            HashSet<IAuraDebuffable> affectedSet = new HashSet<IAuraDebuffable>();

            // Thời gian duy trì dài hơn nhịp quét 0.25s để hiệu ứng không bị nhấp nháy giữa các nhịp
            float duration = PulseInterval + 0.25f;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null) continue;

                IAuraDebuffable debuffable = ResolveDebuffable(col);
                if (debuffable == null || affectedSet.Contains(debuffable)) continue;

                affectedSet.Add(debuffable);

                if (isSpeedDown)
                    debuffable.ApplySpeedDebuff(EffectValue, duration);
                else
                    debuffable.ApplyPowerDebuff(EffectValue, duration);
            }
        }

        private void ApplyHealingPulse()
        {
            // 1. Hồi máu cho Player (+3 HP/s — cộng dồn khi có nhiều Tháp Đá Vàng cùng phủ tới)
            if (PlayerHealPerPulse > 0f)
            {
                if (_cachedPlayerSurvival == null)
                    _cachedPlayerSurvival = FindFirstObjectByType<PlayerSurvivalController>();

                if (_cachedPlayerSurvival != null &&
                    _cachedPlayerSurvival.Model != null &&
                    !_cachedPlayerSurvival.Model.IsDead &&
                    _cachedPlayerSurvival.CurrentHP < _cachedPlayerSurvival.MaxHP)
                {
                    float distToPlayer = Vector2.Distance(transform.position, _cachedPlayerSurvival.transform.position);
                    if (distToPlayer <= AuraRadius)
                    {
                        _cachedPlayerSurvival.Model.Heal(PlayerHealPerPulse);
                    }
                }
            }

            // 2. Sửa chữa Công trình đồng minh (+15 HP/s — cộng dồn khi có nhiều Tháp Đá Vàng cùng phủ tới)
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, AuraRadius, _allyLayerMask);
            HashSet<IRepairable> healedSet = new HashSet<IRepairable>();
            float flatHeal = BuildingFlatHealPerPulse;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null) continue;

                IRepairable repairable = ResolveRepairable(col);
                if (repairable == null || healedSet.Contains(repairable)) continue;
                if (!_canHealSelf && ReferenceEquals(repairable, this)) continue;

                if (repairable.NeedsRepair())
                {
                    healedSet.Add(repairable);
                    if (flatHeal > 0f)
                        repairable.RepairFlat(flatHeal);
                    else if (EffectValue > 0f)
                        repairable.RepairByPercent(EffectValue);
                }
            }
        }

        private static IAuraDebuffable ResolveDebuffable(Collider2D col)
        {
            if (col.TryGetComponent(out IAuraDebuffable direct)) return direct;
            IAuraDebuffable inParent = col.GetComponentInParent<IAuraDebuffable>();
            if (inParent != null) return inParent;
            return col.GetComponentInChildren<IAuraDebuffable>();
        }

        private static IRepairable ResolveRepairable(Collider2D col)
        {
            if (col.TryGetComponent(out IRepairable direct)) return direct;
            IRepairable inParent = col.GetComponentInParent<IRepairable>();
            if (inParent != null) return inParent;
            return col.GetComponentInChildren<IRepairable>();
        }

        // ==================== TÍCH HỢP ĐIỂM TRẦN (NẾU SO CÓ ĐẶT COST > 0) ====================

        private void OnDestroy()
        {
            UnregisterDefenseCap();
        }

        private void RegisterDefenseCap()
        {
            if (_isCapRegistered || DefenseCapManager.Instance == null || DefenseCapCost <= 0) return;

            DefenseCapManager.Instance.Model.RegisterUsedSource(GetInstanceID(), DefenseCapCost);
            _isCapRegistered = true;
        }

        private void UnregisterDefenseCap()
        {
            if (!_isCapRegistered || DefenseCapManager.Instance == null) return;

            DefenseCapManager.Instance.Model.UnregisterUsedSource(GetInstanceID());
            _isCapRegistered = false;
        }

        private void OnDrawGizmosSelected()
        {
            if (!_drawAuraGizmo || AuraRadius <= 0f) return;

            Gizmos.color = CurrentAuraType switch
            {
                AuraType.SpeedDown => Color.cyan,
                AuraType.PowerDown => new Color(0.75f, 0.25f, 1f),
                AuraType.Healing => Color.green,
                _ => Color.white
            };

            Gizmos.DrawWireSphere(transform.position, AuraRadius);
        }
    }
}