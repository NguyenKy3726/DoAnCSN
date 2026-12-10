using System;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;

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

        [Header("Cấu hình Pool")]
        [SerializeField] private string _poolKey = "Zombie_Normal";

        [Header("Phản hồi thị giác")]
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Color _hitFlashColor = Color.red;
        [SerializeField] private float _hitFlashDuration = 0.12f;

        [Header("Trạng thái Runtime (Chỉ đọc trong Inspector)")]
        [SerializeField] private float _currentHp;
        [SerializeField] private float _speedMultiplier = 1f;
        [SerializeField] private float _powerMultiplier = 1f;

        private Rigidbody2D _rb;
        private StateMachine _stateMachine;
        private ZombieIdleState _idleState;

        private Color _originalColor = Color.white;
        private float _flashTimer;
        private float _speedDebuffTimer;
        private float _powerDebuffTimer;
        private bool _isDead;

        public EntityStatsSO Stats => _stats;
        public string PoolKey => _poolKey;
        public Rigidbody2D Rb => _rb;
        public StateMachine FSM => _stateMachine;
        public Transform PlayerTarget { get; private set; }

        public float CurrentHP => _currentHp;
        public float MaxHP => _stats != null ? _stats.maxHP : 0f;
        public bool IsDead => _isDead;

        // Chỉ số thực tế sau khi áp dụng Debuff từ AuraTower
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
            _idleState = new ZombieIdleState(this);
        }

        protected virtual void OnEnable()
        {
            // Hỗ trợ test trực tiếp khi đặt sẵn trong Scene (không qua Spawner)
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
                PlayerTarget = playerTarget;

            if (_stats == null)
            {
                Debug.LogError($"[BaseZombie] {name} chưa được gán EntityStatsSO!");
                return;
            }

            // Đảm bảo tọa độ 2D Top-Down Z = 0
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

            if (_spriteRenderer != null)
                _spriteRenderer.color = _originalColor;

            StopMovement();
            InitializeStartingState();
        }

        /// <summary>
        /// Lớp con hoặc Bước 9.2 có thể override để chọn State khởi đầu (VD: ChaseState).
        /// </summary>
        protected virtual void InitializeStartingState()
        {
            _stateMachine.Initialize(_idleState);
        }

        protected virtual void Update()
        {
            UpdateVisualFlash(Time.deltaTime);
            UpdateDebuffTimers(Time.deltaTime);

            if (!_isDead)
            {
                _stateMachine.Tick(Time.deltaTime);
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

        public void TakeDamage(DamageInfo info)
        {
            if (_isDead || _stats == null) return;
            if (_stats.isImmortal) return;

            _currentHp = Mathf.Max(0f, _currentHp - info.Amount);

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
            StopMovement();

            OnZombieDied?.Invoke(this);

            // Tạm thời thu hồi ngay về Pool ở Bước 9.1 (Bước 9.2 sẽ chuyển sang ZombieDeadState)
            ReturnToPool();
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

#if UNITY_EDITOR
        [ContextMenu("Test: ResetState (Hồi đầy HP & Xóa Debuff)")]
        private void DebugResetState()
        {
            ResetState();
            Debug.Log($"[BaseZombie] Đã ResetState: HP = {_currentHp}/{MaxHP}, Speed = {EffectiveMoveSpeed}");
        }
#endif
    }
}