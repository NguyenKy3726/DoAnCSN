using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Survival;

namespace SurvivalGame.Gameplay.Pets
{
    /// <summary>
    /// Thực thể Pet đồng hành chạy FSM 3 trạng thái (Follow / Action / Return).
    /// Thực thi kỹ năng đặc thù cho 4 loại Pet: Mechanic, Combat, Collector, Support.
    /// </summary>
    public class BasePet : MonoBehaviour
    {
        [Header("Dữ liệu Flyweight (ScriptableObjects)")]
        [SerializeField] private PetDataSO _data;
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private LayerMask _enemyLayerMask;

        [Header("Theo dõi Runtime (Chỉ đọc)")]
        [SerializeField] private string _debugState;

        private PlayerSurvivalController _ownerSurvival;
        private BaseBuilding _targetBuilding;
        private Transform _targetEnemyTransform;
        private IDamageable _targetEnemyDamageable;
        private ItemDropPickup _targetPickup;

        private float _skillCooldownTimer;
        private bool _registeredHeatSource;
        private Vector3 _baseScale;

        public PetDataSO Data => _data;
        public Transform Owner { get; private set; }
        public StateMachine FSM { get; private set; }

        public PetFollowState FollowState { get; private set; }
        public PetActionState ActionState { get; private set; }
        public PetReturnState ReturnState { get; private set; }

        private void Awake()
        {
            _baseScale = transform.localScale;
            FSM = new StateMachine();
            FollowState = new PetFollowState(this);
            ActionState = new PetActionState(this);
            ReturnState = new PetReturnState(this);
        }

        public void Initialize(PetDataSO data, Transform owner, WorldConfigSO worldConfig, LayerMask enemyLayerMask)
        {
            _data = data;
            Owner = owner;
            if (worldConfig != null) _worldConfig = worldConfig;
            if (enemyLayerMask.value != 0) _enemyLayerMask = enemyLayerMask;

            _ownerSurvival = owner != null ? owner.GetComponent<PlayerSurvivalController>() : null;
            _skillCooldownTimer = 0f;

            Vector3 pos = transform.position;
            pos.z = 0f;
            transform.position = pos;

            UpdateSupportWarmthStatus();
            FSM.Initialize(FollowState);
        }

        private void Start()
        {
            // Hỗ trợ kéo thả trực tiếp Prefab ra Scene test
            if (Owner == null)
            {
                PlayerSurvivalController player = FindFirstObjectByType<PlayerSurvivalController>();
                if (player != null)
                    Initialize(_data, player.transform, _worldConfig, _enemyLayerMask);
            }
        }

        private void Update()
        {
            if (_data == null || Owner == null) return;

            if (_skillCooldownTimer > 0f)
                _skillCooldownTimer -= Time.deltaTime;

            UpdateSupportWarmthStatus();
            FSM.Tick(Time.deltaTime);
            AnimateBobbing();

            _debugState = FSM.CurrentState != null ? FSM.CurrentState.GetType().Name : "None";
        }

        private void FixedUpdate()
        {
            if (_data != null && Owner != null)
                FSM.FixedTick(Time.fixedDeltaTime);
        }

        private void OnDisable()
        {
            UnregisterHeatIfNeeded();
        }

        private void OnDestroy()
        {
            UnregisterHeatIfNeeded();
        }

        // ==================== DI CHUYỂN & ĐIỂM BÁM THEO ====================

        public Vector3 GetFollowAnchorPosition()
        {
            if (Owner == null || _data == null) return transform.position;

            float angle = Time.time * 1.4f;
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * _data.followDistance;
            Vector3 anchor = Owner.position + (Vector3)offset;
            anchor.z = 0f;
            return anchor;
        }

        public void MoveTowardsPoint(Vector3 destination, float speed, float deltaTime)
        {
            destination.z = 0f;
            Vector3 current = transform.position;
            Vector3 next = Vector3.MoveTowards(current, destination, speed * deltaTime);
            next.z = 0f;
            transform.position = next;

            float dx = destination.x - current.x;
            if (Mathf.Abs(dx) > 0.03f)
            {
                Vector3 s = _baseScale;
                s.x = Mathf.Abs(_baseScale.x) * (dx >= 0f ? 1f : -1f);
                transform.localScale = s;
            }
        }

        private void AnimateBobbing()
        {
            float bob = 1f + Mathf.Sin(Time.time * 7f) * 0.05f;
            Vector3 s = transform.localScale;
            s.y = Mathf.Abs(_baseScale.y) * bob;
            transform.localScale = s;
        }

        // ==================== QUÉT MỤC TIÊU & THI TRIỂN 4 KỸ NĂNG ====================

        public void ClearTarget()
        {
            _targetBuilding = null;
            _targetEnemyTransform = null;
            _targetEnemyDamageable = null;
            _targetPickup = null;
        }

        public bool TryAcquireTarget()
        {
            ClearTarget();
            if (_data == null || Owner == null) return false;

            switch (_data.petType)
            {
                case PetType.Mechanic:
                    return FindDamagedBuilding();

                case PetType.Combat:
                    return FindNearestEnemy();

                case PetType.Collector:
                    return FindNearestItemDrop();

                case PetType.Support:
                    return _ownerSurvival != null && _ownerSurvival.CurrentHP < _ownerSurvival.MaxHP - 0.1f;

                default:
                    return false;
            }
        }

        public bool ValidateCurrentTarget()
        {
            if (_data == null || Owner == null) return false;

            switch (_data.petType)
            {
                case PetType.Mechanic:
                    return _targetBuilding != null
                        && _targetBuilding.gameObject.activeInHierarchy
                        && _targetBuilding.HasHealth
                        && _targetBuilding.CurrentHP > 0f
                        && _targetBuilding.NeedsRepair()
                        && Vector2.Distance(Owner.position, _targetBuilding.transform.position) <= _data.scanRadius + 1.5f;

                case PetType.Combat:
                    return _targetEnemyTransform != null
                        && _targetEnemyTransform.gameObject.activeInHierarchy
                        && _targetEnemyDamageable != null
                        && _targetEnemyDamageable.CurrentHP > 0f
                        && Vector2.Distance(Owner.position, _targetEnemyTransform.position) <= _data.scanRadius + 1.5f;

                case PetType.Collector:
                    return _targetPickup != null
                        && _targetPickup.gameObject.activeInHierarchy
                        && Vector2.Distance(Owner.position, _targetPickup.transform.position) <= _data.scanRadius + 1.5f;

                case PetType.Support:
                    return _ownerSurvival != null && _ownerSurvival.CurrentHP < _ownerSurvival.MaxHP - 0.1f;

                default:
                    return false;
            }
        }

        public Vector3 GetCurrentTargetPosition()
        {
            switch (_data.petType)
            {
                case PetType.Mechanic:
                    return _targetBuilding != null ? _targetBuilding.transform.position : Owner.position;

                case PetType.Combat:
                    return _targetEnemyTransform != null ? _targetEnemyTransform.position : Owner.position;

                case PetType.Collector:
                    return _targetPickup != null ? _targetPickup.transform.position : Owner.position;

                case PetType.Support:
                default:
                    return GetFollowAnchorPosition();
            }
        }

        public void TickSkillExecution(float deltaTime)
        {
            if (_skillCooldownTimer > 0f) return;

            switch (_data.petType)
            {
                case PetType.Mechanic:
                    ExecuteMechanicRepair();
                    break;

                case PetType.Combat:
                    ExecuteCombatAttack();
                    break;

                case PetType.Collector:
                    ExecuteCollectorPull();
                    break;

                case PetType.Support:
                    ExecuteSupportHeal();
                    break;
            }

            _skillCooldownTimer = _data.skillCooldown;
        }

        private bool FindDamagedBuilding()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(Owner.position, _data.scanRadius);
            BaseBuilding best = null;
            float lowestHpRatio = 1f;

            for (int i = 0; i < hits.Length; i++)
            {
                BaseBuilding b = hits[i].GetComponent<BaseBuilding>() ?? hits[i].GetComponentInParent<BaseBuilding>();
                if (b == null || !b.HasHealth || b.CurrentHP <= 0f || !b.NeedsRepair()) continue;

                float ratio = b.GetHpRatio();
                if (ratio < lowestHpRatio)
                {
                    lowestHpRatio = ratio;
                    best = b;
                }
            }

            _targetBuilding = best;
            return _targetBuilding != null;
        }

        private bool FindNearestEnemy()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(Owner.position, _data.scanRadius, _enemyLayerMask);
            Transform bestTransform = null;
            IDamageable bestDamageable = null;
            float bestSqrDist = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                IDamageable dmg = hits[i].GetComponent<IDamageable>() ?? hits[i].GetComponentInParent<IDamageable>();
                if (dmg == null || dmg.CurrentHP <= 0f) continue;

                float sqr = (hits[i].transform.position - Owner.position).sqrMagnitude;
                if (sqr < bestSqrDist)
                {
                    bestSqrDist = sqr;
                    bestTransform = hits[i].transform;
                    bestDamageable = dmg;
                }
            }

            _targetEnemyTransform = bestTransform;
            _targetEnemyDamageable = bestDamageable;
            return _targetEnemyTransform != null;
        }

        private bool FindNearestItemDrop()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(Owner.position, _data.scanRadius);
            ItemDropPickup best = null;
            float bestSqrDist = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                ItemDropPickup pickup = hits[i].GetComponent<ItemDropPickup>() ?? hits[i].GetComponentInParent<ItemDropPickup>();
                if (pickup == null || !pickup.gameObject.activeInHierarchy) continue;

                float sqr = (pickup.transform.position - transform.position).sqrMagnitude;
                if (sqr < bestSqrDist)
                {
                    bestSqrDist = sqr;
                    best = pickup;
                }
            }

            _targetPickup = best;
            return _targetPickup != null;
        }

        private void ExecuteMechanicRepair()
        {
            if (_targetBuilding == null || !_targetBuilding.NeedsRepair()) return;

            // Ưu tiên đọc tỷ lệ sửa từ WorldConfigSO.mechanicPetRepairPercent (5%), dự phòng từ PetDataSO
            float repairPercent = (_worldConfig != null && _worldConfig.mechanicPetRepairPercent > 0f)
                ? _worldConfig.mechanicPetRepairPercent
                : _data.skillPower;

            _targetBuilding.RepairByPercent(repairPercent);
            VfxEvents.Raise(VfxType.ResourceHit, _targetBuilding.transform.position, 0.7f);
            AudioEvents.RaiseSfx(SfxType.BuildPlace, 0.75f);
        }

        private void ExecuteCombatAttack()
        {
            if (_targetEnemyDamageable == null || _targetEnemyDamageable.CurrentHP <= 0f) return;

            _targetEnemyDamageable.TakeDamage(new DamageInfo
            {
                Amount = _data.skillPower,
                ToolUsed = ToolType.Unarmed,
                Attacker = gameObject,
                IsPlayerAttack = false
            });

            if (_targetEnemyTransform != null)
                VfxEvents.Raise(VfxType.ZombieHit, _targetEnemyTransform.position, 0.85f);
        }

        private void ExecuteCollectorPull()
        {
            if (_targetPickup == null || Owner == null) return;

            _targetPickup.AttractTo(Owner);
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.6f);
            _targetPickup = null; // Chuyển sang nhặt món tiếp theo ngay
        }

        private void ExecuteSupportHeal()
        {
            if (_ownerSurvival == null || _ownerSurvival.Model == null) return;
            if (_ownerSurvival.CurrentHP >= _ownerSurvival.MaxHP - 0.1f) return;

            _ownerSurvival.Model.Heal(_data.skillPower);
            VfxEvents.Raise(VfxType.ElectricSpark, Owner.position, 0.65f);
            Debug.Log($"[Pet Hỗ trợ] Đã hồi +{_data.skillPower:F0} HP cho Player!");
        }

        private void UpdateSupportWarmthStatus()
        {
            if (_data == null || !_data.providesNightWarmth || _ownerSurvival == null || Owner == null)
                return;

            float dist = Vector2.Distance(transform.position, Owner.position);
            bool inWarmRange = dist <= _data.scanRadius;

            if (inWarmRange && !_registeredHeatSource)
            {
                _registeredHeatSource = true;
                _ownerSurvival.RegisterHeatSource(this);
            }
            else if (!inWarmRange && _registeredHeatSource)
            {
                _registeredHeatSource = false;
                _ownerSurvival.UnregisterHeatSource(this);
            }
        }

        private void UnregisterHeatIfNeeded()
        {
            if (_registeredHeatSource && _ownerSurvival != null)
                _ownerSurvival.UnregisterHeatSource(this);

            _registeredHeatSource = false;
        }

        private void OnDrawGizmosSelected()
        {
            if (_data == null) return;
            Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, _data.scanRadius);
        }
    }
}