using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Resources;
using SurvivalGame.Gameplay.Survival;

namespace SurvivalGame.Gameplay.Pets
{
    /// <summary>
    /// Thực thể Pet đồng hành bất tử chạy FSM 3 trạng thái (Follow / Action / Return):
    /// 1) Miner (Thú Khai Thác): Bắt chước đào cùng ResourceNode chủ đang đập (20 DMG / 0.5s), đào nốt tới khi vỡ.
    /// 2) Lucky (Thú May Mắn): Định kỳ làm rơi gói vật phẩm ngẫu nhiên ra mặt đất để chủ nhặt.
    /// 3) Mechanic (Thú Thợ Máy): Tự quét công trình hỏng trong 6m và sửa +5% MaxHP / 1.5s.
    /// 4) Combat (Thú Vệ Sĩ): Tấn công Zombie trong tầm bảo vệ 6m (25 DMG / 1.0s).
    /// </summary>
    public class BasePet : MonoBehaviour
    {
        [Header("Dữ liệu Flyweight (ScriptableObjects)")]
        [SerializeField] private PetDataSO _data;
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private LayerMask _enemyLayerMask;

        [Header("Theo dõi Runtime & Xoay Top-Down 360° (+Y)")]
        [SerializeField] private float _turnSpeedDegPerSec = 600f;
        [SerializeField] private string _debugState;

        private PlayerSurvivalController _ownerSurvival;
        private ResourceNode _targetResource;
        private BaseBuilding _targetBuilding;
        private Transform _targetEnemyTransform;
        private IDamageable _targetEnemyDamageable;

        private float _skillCooldownTimer;
        private float _luckyDropTimer;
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
            Vector3 rawScale = transform.localScale;
            if (Mathf.Abs(rawScale.x) < 0.001f || Mathf.Abs(rawScale.y) < 0.001f)
                _baseScale = new Vector3(0.72f, 0.72f, 1f);
            else
                _baseScale = new Vector3(Mathf.Abs(rawScale.x), Mathf.Abs(rawScale.y), 1f);
            transform.localScale = _baseScale;

            FSM = new StateMachine();
            FollowState = new PetFollowState(this);
            ActionState = new PetActionState(this);
            ReturnState = new PetReturnState(this);
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerMinedResource += HandlePlayerMinedResource;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerMinedResource -= HandlePlayerMinedResource;
            UnregisterHeatIfNeeded();
        }

        private void OnDestroy()
        {
            UnregisterHeatIfNeeded();
        }

        public void Initialize(PetDataSO data, Transform owner, WorldConfigSO worldConfig, LayerMask enemyLayerMask)
        {
            _data = data;
            Owner = owner;
            if (worldConfig != null) _worldConfig = worldConfig;
            if (enemyLayerMask.value != 0) _enemyLayerMask = enemyLayerMask;

            _ownerSurvival = owner != null ? owner.GetComponent<PlayerSurvivalController>() : null;
            _skillCooldownTimer = 0f;
            _luckyDropTimer = _data != null ? _data.skillCooldown : 90f;

            Vector3 pos = transform.position;
            pos.z = 0f;
            transform.position = pos;

            UpdateSupportWarmthStatus();
            FSM.Initialize(FollowState);
        }

        private void Start()
        {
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

            if (_data.petType == PetType.Lucky)
            {
                TickLuckyDrop(Time.deltaTime);
            }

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

        // ==================== DI CHUYỂN & ĐIỂM BÁM CHỦ (1.5m - 3m) ====================

        public Vector3 GetFollowAnchorPosition()
        {
            if (Owner == null || _data == null) return transform.position;

            float radius = Mathf.Clamp((_data.followMinDistance + _data.followMaxDistance) * 0.5f, 1.5f, 3.0f);
            float angle = Time.time * 1.35f;
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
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

            Vector2 moveDelta = (Vector2)(destination - current);
            if (moveDelta.sqrMagnitude > 0.0004f)
            {
                RotateTowardsDirection(moveDelta, deltaTime);
            }
        }

        public void FaceWorldPoint(Vector3 worldPos, float deltaTime)
        {
            RotateTowardsDirection((Vector2)worldPos - (Vector2)transform.position, deltaTime);
        }

        private void RotateTowardsDirection(Vector2 dir, float deltaTime)
        {
            if (dir.sqrMagnitude < 0.0004f) return;
            float targetAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            float nextAngle = Mathf.MoveTowardsAngle(transform.eulerAngles.z, targetAngle, _turnSpeedDegPerSec * deltaTime);
            transform.rotation = Quaternion.Euler(0f, 0f, nextAngle);
        }

        private void AnimateBobbing()
        {
            float bob = 1f + Mathf.Sin(Time.time * 7f) * 0.04f;
            transform.localScale = new Vector3(Mathf.Abs(_baseScale.x), Mathf.Abs(_baseScale.y) * bob, 1f);
        }

        // ==================== NHẬN LỆNH KHAI THÁC TỪ CHỦ (PET MINER) ====================

        private void HandlePlayerMinedResource(MonoBehaviour nodeBehaviour)
        {
            if (_data == null || _data.petType != PetType.Miner || Owner == null) return;
            if (!(nodeBehaviour is ResourceNode node)) return;
            if (node.CurrentHP <= 0f || !node.gameObject.activeInHierarchy) return;

            // Chỉ nhận mục tiêu nếu chủ đang đứng trong phạm vi dây dắt (10m)
            if (Vector2.Distance(Owner.position, transform.position) > _data.maxLeashDistance)
                return;

            _targetResource = node;
            if (FSM.CurrentState != ActionState)
            {
                FSM.ChangeState(ActionState);
            }
        }

        // ==================== QUÉT MỤC TIÊU & THI TRIỂN KỸ NĂNG ====================

        public void ClearTarget()
        {
            _targetResource = null;
            _targetBuilding = null;
            _targetEnemyTransform = null;
            _targetEnemyDamageable = null;
        }

        public bool TryAcquireTarget()
        {
            if (_data == null || Owner == null) return false;

            switch (_data.petType)
            {
                case PetType.Miner:
                    // Thú Khai Thác KHÔNG tự ý đi đào khi chủ rảnh; chỉ tiếp tục nếu đang có mục tiêu chủ giao
                    return ValidateCurrentTarget();

                case PetType.Lucky:
                    // Thú May Mắn luôn bám chủ, tự thả quà định kỳ không rời vị trí
                    return false;

                case PetType.Mechanic:
                    ClearTarget();
                    return FindDamagedBuilding();

                case PetType.Combat:
                    ClearTarget();
                    return FindNearestEnemy();

                default:
                    ClearTarget();
                    return false;
            }
        }

        public bool ValidateCurrentTarget()
        {
            if (_data == null || Owner == null) return false;

            switch (_data.petType)
            {
                case PetType.Miner:
                    return _targetResource != null
                        && _targetResource.gameObject.activeInHierarchy
                        && _targetResource.CurrentHP > 0f;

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

                default:
                    return false;
            }
        }

        public Vector3 GetCurrentTargetPosition()
        {
            switch (_data.petType)
            {
                case PetType.Miner:
                    return _targetResource != null ? _targetResource.transform.position : Owner.position;

                case PetType.Mechanic:
                    return _targetBuilding != null ? _targetBuilding.transform.position : Owner.position;

                case PetType.Combat:
                    return _targetEnemyTransform != null ? _targetEnemyTransform.position : Owner.position;

                default:
                    return GetFollowAnchorPosition();
            }
        }

        public void TickSkillExecution(float deltaTime)
        {
            FaceWorldPoint(GetCurrentTargetPosition(), deltaTime);
            if (_skillCooldownTimer > 0f) return;

            switch (_data.petType)
            {
                case PetType.Miner:
                    ExecuteMinerSwing();
                    break;

                case PetType.Mechanic:
                    ExecuteMechanicRepair();
                    break;

                case PetType.Combat:
                    ExecuteCombatAttack();
                    break;
            }

            _skillCooldownTimer = _data.skillCooldown;
        }

        private void ExecuteMinerSwing()
        {
            if (_targetResource == null || _targetResource.CurrentHP <= 0f || !_targetResource.gameObject.activeInHierarchy)
            {
                _targetResource = null;
                return;
            }

            // IsPlayerAttack = false để không phát lại vòng lặp event; Attacker = Owner để item rơi hút về Player
            _targetResource.TakeDamage(new DamageInfo(
                amount: _data.skillPower,
                toolUsed: ToolType.Unarmed,
                attacker: Owner != null ? Owner.gameObject : gameObject,
                isPlayerAttack: false,
                hitPoint: _targetResource.transform.position));
        }

        private void TickLuckyDrop(float deltaTime)
        {
            _luckyDropTimer -= deltaTime;
            if (_luckyDropTimer > 0f) return;

            _luckyDropTimer = Mathf.Max(5f, _data.skillCooldown);
            SpawnLuckyDropItem();
        }

        public void SpawnLuckyDropItem()
        {
            if (_data == null || _data.luckyDropPool == null || _data.luckyDropPool.Count == 0) return;
            if (_data.luckyDropItemPrefab == null || ObjectPoolManager.Instance == null) return;

            ItemDataSO chosen = _data.luckyDropPool[Random.Range(0, _data.luckyDropPool.Count)];
            if (chosen == null) return;

            Vector3 spawnPos = transform.position;
            spawnPos.z = 0f;

            GameObject dropObj = ObjectPoolManager.Instance.Spawn(
                ItemDropPickup.PoolKey,
                _data.luckyDropItemPrefab,
                spawnPos,
                Quaternion.identity);

            if (dropObj != null && dropObj.TryGetComponent(out ItemDropPickup pickup))
            {
                pickup.Initialize(chosen, 1, Owner);
            }

            VfxEvents.Raise(VfxType.ElectricSpark, spawnPos, 0.6f);
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.7f);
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

        private void ExecuteMechanicRepair()
        {
            if (_targetBuilding == null || !_targetBuilding.NeedsRepair()) return;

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
    }
}