using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Systems.Defense;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Gameplay.Towers
{
    /// <summary>
    /// Tháp Hào quang (Speed Down / Power Down / Healing Tower) kế thừa BaseBuilding.
    /// Đọc 100% loại hào quang, bán kính, chu kỳ và độ mạnh hiệu ứng từ BuildingDataSO.
    /// </summary>
    public class AuraTower : BaseBuilding
    {
        [Header("Bộ lọc quét Hào quang")]
        [SerializeField] private LayerMask _enemyLayerMask;       // Tích 'Enemy' (dùng cho SpeedDown & PowerDown)
        [SerializeField] private LayerMask _allyLayerMask = ~0;   // Mặc định quét các công trình xung quanh (dùng cho Healing)
        [SerializeField] private bool _canHealSelf = false;       // Healing Tower không tự hồi máu cho chính nó

        [Header("Debug Gizmos")]
        [SerializeField] private bool _drawAuraGizmo = true;

        private float _pulseTimer;
        private bool _isCapRegistered;

        public AuraType CurrentAuraType => _data != null ? _data.auraType : AuraType.None;
        public float AuraRadius => _data != null ? _data.attackRange : 0f;
        public float PulseInterval => (_data != null && _data.attackInterval > 0f) ? _data.attackInterval : 1f;
        public float EffectValue => _data != null ? _data.auraEffectValue : 0f;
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

            foreach (Collider2D col in hits)
            {
                IAuraDebuffable debuffable = col.GetComponent<IAuraDebuffable>()
                                          ?? col.GetComponentInParent<IAuraDebuffable>()
                                          ?? col.GetComponentInChildren<IAuraDebuffable>();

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
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, AuraRadius, _allyLayerMask);
            HashSet<IRepairable> healedSet = new HashSet<IRepairable>();

            foreach (Collider2D col in hits)
            {
                IRepairable repairable = col.GetComponent<IRepairable>()
                                      ?? col.GetComponentInParent<IRepairable>()
                                      ?? col.GetComponentInChildren<IRepairable>();

                if (repairable == null || healedSet.Contains(repairable)) continue;
                if (!_canHealSelf && ReferenceEquals(repairable, this)) continue;

                if (repairable.NeedsRepair())
                {
                    healedSet.Add(repairable);
                    repairable.RepairByPercent(EffectValue);
                }
            }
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