using System;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Survival;

namespace SurvivalGame.Gameplay.Enemies
{
    /// <summary>
    /// Lớp nền tảng cho mọi Zombie: cài đặt IDamageable, IAuraDebuffable, FSM và Object Pooling.
    /// Mọi thông số gameplay đọc 100% từ EntityStatsSO.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public class BaseZombie : MonoBehaviour, IDamageable, IAuraDebuffable
    {
        [Header("Dữ liệu Flyweight (Bắt buộc)")]
        [SerializeField] private EntityStatsSO _stats;
        [SerializeField] private WorldConfigSO _worldConfig;

        [Header("Cấu hình Pool & Vật phẩm rơi")]
        [SerializeField] private string _poolKey = "Zombie_Normal";
        [SerializeField] private GameObject _itemDropPrefab;

        [Header("Cấu hình Dò công trình cản đường")]
        [SerializeField] private LayerMask _buildingLayerMask;
        [SerializeField] private LayerMask _obstacleLayerMask;

        [Header("Phản hồi thị giác")]
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Color _hitFlashColor = Color.red;
        [SerializeField] private float _hitFlashDuration = 0.12f;

        [Header("Trạng thái Runtime (Chỉ đọc trong Inspector)")]
        [SerializeField] private float _currentHp;
        [SerializeField] private float _speedMultiplier = 1f;
        [SerializeField] private float _powerMultiplier = 1f;
        [SerializeField] private string _debugCurrentState;

        private Rigidbody2D _rb;
        private StateMachine _stateMachine;
        private int _preferredAvoidSide = 1; // +1: lách trái, -1: lách phải
        private float _avoidLockTimer;
        private Color _originalColor = Color.white;
        private float _flashTimer;
        private float _speedDebuffTimer;
        private float _powerDebuffTimer;
        private bool _isDead;
        private bool _killedBySunlight;
        private float _nextHitVfxTime;

        public EntityStatsSO Stats => _stats;
        public string PoolKey => _poolKey;
        public GameObject ItemDropPrefab => _itemDropPrefab;
        public Rigidbody2D Rb => _rb;
        public StateMachine FSM => _stateMachine;

        public Transform PlayerTarget { get; private set; }
        public IDamageable PlayerDamageable { get; private set; }
        public BaseBuilding CurrentBuildingTarget { get; private set; }

        // 5 State của FSM
        public ZombieIdleState IdleState { get; private set; }
        public ZombieChaseState ChaseState { get; private set; }
        public ZombieAttackBuildingState AttackBuildingState { get; private set; }
        public ZombieAttackPlayerState AttackPlayerState { get; private set; }
        public ZombieDeadState DeadState { get; private set; }

        public float CurrentHP => _currentHp;
        public float MaxHP => _stats != null ? _stats.maxHP : 0f;
        public bool IsDead => _isDead;
        public bool KilledBySunlight => _killedBySunlight; // Cho phép ZombieDeadState chặn rơi vật phẩm khi chết nắng

        public float EffectiveMoveSpeed => _stats != null ? _stats.moveSpeed * _speedMultiplier : 0f;
        public float EffectiveAttackDamage => _stats != null ? _stats.attackDamage * _powerMultiplier : 0f;
        public float EffectiveAttackCooldown => _stats != null ? _stats.attackCooldown / Mathf.Max(0.2f, _speedMultiplier) : 1f;
        public float BuildingSwitchDistRatio => _worldConfig != null ? _worldConfig.zombieBuildingSwitchDistRatio : 0.5f;
        public float NearbyBuildingScanRadius => _worldConfig != null ? _worldConfig.zombieNearbyBuildingScanRadius : 8f;
        public float SpeedMultiplier => _speedMultiplier;
        public float PowerMultiplier => _powerMultiplier;

        public event Action<BaseZombie> OnZombieDied;

        protected virtual void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            ConfigureRigidbody();

            if (_spriteRenderer == null)
                _spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            if (_spriteRenderer != null)
                _originalColor = _spriteRenderer.color;

            _stateMachine = new StateMachine();
            IdleState = new ZombieIdleState(this);
            ChaseState = new ZombieChaseState(this);
            AttackBuildingState = new ZombieAttackBuildingState(this);
            AttackPlayerState = new ZombieAttackPlayerState(this);
            DeadState = new ZombieDeadState(this);
        }

        protected virtual void OnEnable()
        {
            if (_stats != null && _currentHp <= 0f && !_isDead)
            {
                ResetState(_stats, _poolKey, PlayerTarget);
            }
        }

        /// <summary>
        /// Khôi phục toàn bộ trạng thái khi lấy Zombie ra từ ObjectPoolManager.
        /// </summary>
        public virtual void ResetState(EntityStatsSO statsOverride = null, string poolKeyOverride = null, Transform playerTarget = null)
        {
            if (statsOverride != null)
                _stats = statsOverride;

            if (!string.IsNullOrEmpty(poolKeyOverride))
                _poolKey = poolKeyOverride;

            if (playerTarget != null)
            {
                SetPlayerTarget(playerTarget);
            }
            else if (PlayerTarget == null)
            {
                PlayerSurvivalController player = FindFirstObjectByType<PlayerSurvivalController>();
                if (player != null)
                    SetPlayerTarget(player.transform);
            }

            if (_stats == null)
            {
                Debug.LogError($"[BaseZombie] {name} chưa được gán EntityStatsSO!");
                return;
            }

            Vector3 pos = transform.position;
            pos.z = 0f;
            transform.position = pos;

            _currentHp = _stats.maxHP;
            _isDead = false;
            _killedBySunlight = false;
            _speedMultiplier = 1f;
            _powerMultiplier = 1f;
            _speedDebuffTimer = 0f;
            _powerDebuffTimer = 0f;
            _flashTimer = 0f;
            _avoidLockTimer = 0f;
            _nextHitVfxTime = 0f;
            CurrentBuildingTarget = null;
            WorldHealthBar2D.HideIfPresent(transform);

            if (_spriteRenderer != null)
                _spriteRenderer.color = _originalColor;

            StopMovement();
            InitializeStartingState();
        }

        public Vector2 GetSteeredDirection(Vector2 desiredDir, float deltaTime)
        {
            if (desiredDir.sqrMagnitude < 0.001f || _stats == null || _obstacleLayerMask.value == 0)
                return desiredDir.normalized;

            desiredDir.Normalize();

            if (_avoidLockTimer > 0f)
                _avoidLockTimer -= deltaTime;

            if (!IsBlockedByNonBuildingObstacle(desiredDir))
                return desiredDir;

            float[] testAngles = { 30f, 60f, 90f, 120f };
            int firstSide = _preferredAvoidSide;
            int secondSide = -_preferredAvoidSide;

            foreach (float angle in testAngles)
            {
                Vector2 dir1 = RotateVector2(desiredDir, angle * firstSide);
                if (!IsBlockedByNonBuildingObstacle(dir1))
                {
                    _avoidLockTimer = _stats.avoidDirectionLockSeconds;
                    return dir1;
                }

                if (_avoidLockTimer <= 0f || angle >= 90f)
                {
                    Vector2 dir2 = RotateVector2(desiredDir, angle * secondSide);
                    if (!IsBlockedByNonBuildingObstacle(dir2))
                    {
                        _preferredAvoidSide = secondSide;
                        _avoidLockTimer = _stats.avoidDirectionLockSeconds;
                        return dir2;
                    }
                }
            }

            return RotateVector2(desiredDir, 90f * _preferredAvoidSide);
        }

        private bool IsBlockedByNonBuildingObstacle(Vector2 dir)
        {
            RaycastHit2D[] hits = Physics2D.CircleCastAll(
                transform.position,
                _stats.obstacleCheckRadius,
                dir,
                _stats.obstacleCheckDistance,
                _obstacleLayerMask);

            foreach (RaycastHit2D hit in hits)
            {
                if (hit.collider == null || hit.collider.isTrigger) continue;
                if (hit.collider.gameObject == gameObject) continue;
                if (PlayerTarget != null && hit.collider.transform.IsChildOf(PlayerTarget)) continue;

                BaseBuilding building = hit.collider.GetComponent<BaseBuilding>()
                                     ?? hit.collider.GetComponentInParent<BaseBuilding>();
                if (building != null && building.HasHealth && (building.Data == null || !building.Data.zombiePassThrough))
                    continue;

                return true;
            }

            return false;
        }

        private static Vector2 RotateVector2(Vector2 v, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos).normalized;
        }

        public void SetPlayerTarget(Transform target)
        {
            PlayerTarget = target;
            PlayerDamageable = target != null ? target.GetComponent<IDamageable>() : null;
        }

        public void SetBuildingTarget(BaseBuilding building)
        {
            CurrentBuildingTarget = building;
        }

        protected virtual void InitializeStartingState()
        {
            if (PlayerTarget != null)
                _stateMachine.Initialize(ChaseState);
            else
                _stateMachine.Initialize(IdleState);
        }

        protected virtual void Update()
        {
            UpdateVisualFlash(Time.deltaTime);
            UpdateDebuffTimers(Time.deltaTime);

            if (!_isDead)
            {
                _stateMachine.Tick(Time.deltaTime);
                _debugCurrentState = _stateMachine.CurrentState != null
                    ? _stateMachine.CurrentState.GetType().Name
                    : "None";
            }
        }

        protected virtual void FixedUpdate()
        {
            if (!_isDead)
            {
                _stateMachine.FixedTick(Time.fixedDeltaTime);
            }
        }

        public void MoveInDirection(Vector2 direction)
        {
            if (_rb == null) return;
            _rb.linearVelocity = direction.normalized * EffectiveMoveSpeed;
        }

        public void StopMovement()
        {
            if (_rb == null) return;
            _rb.linearVelocity = Vector2.zero;
        }

        public BaseBuilding FindBlockingBuilding(Vector2 moveDir, float checkDistance)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, checkDistance, _buildingLayerMask);
            BaseBuilding closest = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null) continue;

                BaseBuilding building = ResolveBuilding(col);
                if (!IsValidAttackableBuilding(building)) continue;

                Vector2 toBuilding = ((Vector2)building.transform.position - (Vector2)transform.position).normalized;
                if (Vector2.Dot(moveDir, toBuilding) < 0.2f) continue;

                float dist = GetDistanceToBuilding(building);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    closest = building;
                }
            }

            return closest;
        }

        /// <summary>
        /// Tìm công trình hợp lệ gần nhất thỏa d(công trình) <= maxAllowedDistance (FS-24 / D-06 / AC-057).
        /// Tự động bỏ qua Campfire, Torch, Sapling (zombiePassThrough / !HasHealth).
        /// </summary>
        public BaseBuilding FindNearestBuildingWithinDistance(float maxAllowedDistance)
        {
            if (maxAllowedDistance <= 0f) return null;

            float scanRadius = Mathf.Min(NearbyBuildingScanRadius, maxAllowedDistance + 0.75f);
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, scanRadius, _buildingLayerMask);
            BaseBuilding closest = null;
            float bestDist = maxAllowedDistance;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null) continue;

                BaseBuilding building = ResolveBuilding(col);
                if (!IsValidAttackableBuilding(building)) continue;

                float dist = GetDistanceToBuilding(building);
                if (dist <= bestDist)
                {
                    bestDist = dist;
                    closest = building;
                }
            }

            return closest;
        }

        private static BaseBuilding ResolveBuilding(Collider2D col)
        {
            if (col.TryGetComponent(out BaseBuilding direct)) return direct;
            return col.GetComponentInParent<BaseBuilding>();
        }

        private static bool IsValidAttackableBuilding(BaseBuilding building)
        {
            if (building == null || !building.HasHealth || building.CurrentHP <= 0f) return false;
            if (building.Data != null && building.Data.zombiePassThrough) return false;
            return true;
        }

        public float GetDistanceToBuilding(BaseBuilding building)
        {
            if (building == null) return float.MaxValue;
            Collider2D col = building.GetComponent<Collider2D>();
            if (col != null)
            {
                Vector2 closestPoint = col.ClosestPoint(transform.position);
                return Vector2.Distance(transform.position, closestPoint);
            }
            return Vector2.Distance(transform.position, building.transform.position);
        }

        /// <summary>
        /// Tiêu diệt Zombie ngay lập tức bởi ánh sáng mặt trời (Bình minh / Ban ngày):
        /// Không thưởng SP và không rơi bất kỳ vật phẩm nào.
        /// </summary>
        public void KillBySunlightImmediately()
        {
            if (_isDead) return;

            _killedBySunlight = true;
            _currentHp = 0f;
            HandleDeath();
        }

        /// <summary>
        /// Gọi riêng cho sát thương cháy nắng dần (nếu WaveConfigSO chọn chế độ BurnBySunlight).
        /// </summary>
        public void TakeSunlightDamage(float amount)
        {
            if (_isDead || _stats == null || amount <= 0f) return;

            _killedBySunlight = true;
            TakeDamage(new DamageInfo { Amount = amount, IsPlayerAttack = false });
            if (!_isDead) _killedBySunlight = false;
        }

        public void TakeDamage(DamageInfo info)
        {
            if (_isDead || _stats == null) return;
            if (_stats.isImmortal) return;

            _currentHp = Mathf.Max(0f, _currentHp - info.Amount);
            Debug.Log($"[BaseZombie] {name} nhận {info.Amount:F1} sát thương -> HP còn: {_currentHp:F1}/{MaxHP:F1}");

            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = _hitFlashColor;
                _flashTimer = _hitFlashDuration;
            }

            if (Time.time >= _nextHitVfxTime)
            {
                _nextHitVfxTime = Time.time + 0.15f;
                VfxEvents.Raise(VfxType.ZombieHit, transform.position, 1f);
            }

            if (_currentHp <= 0f)
            {
                WorldHealthBar2D.HideIfPresent(transform);
                HandleDeath();
            }
            else if (!_killedBySunlight)
            {
                WorldHealthBar2D.ShowOnHit(transform, _currentHp, MaxHP, _worldConfig, yOffset: 0.64f, barWidth: 0.70f);
            }
        }

        protected virtual void HandleDeath()
        {
            if (_isDead) return;
            _isDead = true;

            VfxEvents.Raise(VfxType.ZombieDeath, transform.position, 1.15f);

            // Chỉ thưởng SP nếu bị hạ gục trong chiến đấu (Player / Tháp / Bẫy / Pet), không thưởng khi chết nắng
            if (!_killedBySunlight && _stats != null)
            {
                GameEvents.RaiseEnemyKilled(Mathf.Max(0, _stats.spReward));
            }

            OnZombieDied?.Invoke(this);
            _stateMachine.ChangeState(DeadState);

            Debug.Log(_killedBySunlight
                ? $"[BaseZombie] {name} đã chết cháy bởi ánh sáng mặt trời (0 SP, 0 rơi đồ)!"
                : $"[BaseZombie] {name} đã bị tiêu diệt -> chuyển ZombieDeadState!");
        }

        public void ReturnToPool()
        {
            if (ObjectPoolManager.Instance != null && !string.IsNullOrEmpty(_poolKey))
            {
                ObjectPoolManager.Instance.Despawn(_poolKey, gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        public void ApplySpeedDebuff(float slowPercent, float duration)
        {
            if (_isDead) return;
            float targetMult = Mathf.Clamp01(1f - slowPercent);
            _speedMultiplier = Mathf.Min(_speedMultiplier, targetMult);
            _speedDebuffTimer = Mathf.Max(_speedDebuffTimer, duration);
        }

        public void ApplyPowerDebuff(float weakenPercent, float duration)
        {
            if (_isDead) return;
            float targetMult = Mathf.Clamp01(1f - weakenPercent);
            _powerMultiplier = Mathf.Min(_powerMultiplier, targetMult);
            _powerDebuffTimer = Mathf.Max(_powerDebuffTimer, duration);
        }

        private void ConfigureRigidbody()
        {
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
        }

        private void UpdateVisualFlash(float deltaTime)
        {
            if (_flashTimer <= 0f) return;

            _flashTimer -= deltaTime;
            if (_flashTimer <= 0f && _spriteRenderer != null)
                _spriteRenderer.color = _originalColor;
        }

        private void UpdateDebuffTimers(float deltaTime)
        {
            if (_speedDebuffTimer > 0f)
            {
                _speedDebuffTimer -= deltaTime;
                if (_speedDebuffTimer <= 0f)
                    _speedMultiplier = 1f;
            }

            if (_powerDebuffTimer > 0f)
            {
                _powerDebuffTimer -= deltaTime;
                if (_powerDebuffTimer <= 0f)
                    _powerMultiplier = 1f;
            }
        }
    }
}