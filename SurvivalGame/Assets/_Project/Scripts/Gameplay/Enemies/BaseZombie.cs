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

        [Header("Cấu hình Pool & Vật phẩm rơi")]
        [SerializeField] private string _poolKey = "Zombie_Normal";
        [SerializeField] private GameObject _itemDropPrefab;

        [Header("Cấu hình Dò công trình cản đường")]
        [SerializeField] private LayerMask _buildingLayerMask;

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

        private Color _originalColor = Color.white;
        private float _flashTimer;
        private float _speedDebuffTimer;
        private float _powerDebuffTimer;
        private bool _isDead;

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

        public float EffectiveMoveSpeed => _stats != null ? _stats.moveSpeed * _speedMultiplier : 0f;
        public float EffectiveAttackDamage => _stats != null ? _stats.attackDamage * _powerMultiplier : 0f;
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
                // Hỗ trợ test trực tiếp khi kéo Zombie vào Scene mà chưa qua Spawner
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
            _speedMultiplier = 1f;
            _powerMultiplier = 1f;
            _speedDebuffTimer = 0f;
            _powerDebuffTimer = 0f;
            _flashTimer = 0f;
            CurrentBuildingTarget = null;

            if (_spriteRenderer != null)
                _spriteRenderer.color = _originalColor;

            StopMovement();
            InitializeStartingState();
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

        /// <summary>
        /// Dò công trình có thể bị phá hủy đang cản đường phía trước trong tầm đánh.
        /// </summary>
        public BaseBuilding FindBlockingBuilding(Vector2 moveDir, float checkDistance)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, checkDistance, _buildingLayerMask);
            BaseBuilding closest = null;
            float bestDist = float.MaxValue;

            foreach (Collider2D col in hits)
            {
                BaseBuilding building = col.GetComponent<BaseBuilding>()
                                     ?? col.GetComponentInParent<BaseBuilding>();

                if (building == null || !building.HasHealth || building.CurrentHP <= 0f) continue;
                if (building.Data != null && building.Data.zombiePassThrough) continue;

                // Chỉ cắn công trình nằm ở phía trước hướng di chuyển (góc mở rộng 120 độ)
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

            if (_currentHp <= 0f)
            {
                HandleDeath();
            }
        }

        protected virtual void HandleDeath()
        {
            if (_isDead) return;
            _isDead = true;

            OnZombieDied?.Invoke(this);
            _stateMachine.ChangeState(DeadState);

            Debug.Log($"[BaseZombie] {name} đã bị tiêu diệt -> chuyển ZombieDeadState!");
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