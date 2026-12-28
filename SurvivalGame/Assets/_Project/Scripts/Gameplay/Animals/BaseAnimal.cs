using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Survival;

namespace SurvivalGame.Gameplay.Animals
{
    /// <summary>
    /// Thực thể Động vật hoang dã (6 loài, 3 tính cách Passive / Neutral / Aggressive).
    /// Cài đặt IDamageable, dùng StateMachine chuẩn của dự án, không chạm trực tiếp UI.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public class BaseAnimal : MonoBehaviour, IDamageable
    {
        private static readonly HashSet<BaseAnimal> _allAnimals = new HashSet<BaseAnimal>();
        public static IReadOnlyCollection<BaseAnimal> AllAnimals => _allAnimals;

        [Header("Dữ liệu Flyweight (Bắt buộc)")]
        [SerializeField] private AnimalDataSO _data;
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private GameObject _itemDropPrefab;

        [Header("Phản hồi thị giác")]
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Color _hitFlashColor = new Color(1f, 0.35f, 0.35f, 1f);
        [SerializeField] private float _hitFlashDuration = 0.12f;

        [Header("Trạng thái Runtime (Chỉ đọc)")]
        [SerializeField] private float _currentHp;
        [SerializeField] private string _debugState;

        private Rigidbody2D _rb;
        private StateMachine _fsm;
        private Color _originalColor = Color.white;
        private float _flashTimer;
        private bool _isDead;
        private Vector3 _homePosition;
        private Vector3 _baseScale;

        public AnimalDataSO Data => _data;
        public Vector3 HomePosition => _homePosition;
        public Transform ThreatTarget { get; private set; }
        public IDamageable ThreatDamageable { get; private set; }

        public AnimalWanderState WanderState { get; private set; }
        public AnimalFleeState FleeState { get; private set; }
        public AnimalCombatState CombatState { get; private set; }

        public float CurrentHP => _currentHp;
        public float MaxHP => _data != null ? _data.maxHP : 50f;
        public bool IsDeadOrInactive => _isDead || !gameObject.activeSelf || _currentHp <= 0f;
        public StateMachine FSM => _fsm;

        private void Awake()
        {
            EnsureInitializedComponents();
            _allAnimals.Add(this);
        }

        private void OnDestroy()
        {
            _allAnimals.Remove(this);
        }

        private void EnsureInitializedComponents()
        {
            if (_rb == null)
            {
                _rb = GetComponent<Rigidbody2D>();
                if (_rb != null)
                {
                    _rb.bodyType = RigidbodyType2D.Dynamic;
                    _rb.gravityScale = 0f;
                    _rb.freezeRotation = true;
                }
            }

            if (_spriteRenderer == null)
                _spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            if (_fsm == null)
            {
                if (_spriteRenderer != null)
                    _originalColor = _spriteRenderer.color;

                _baseScale = transform.localScale;
                if (Mathf.Abs(_baseScale.x) < 0.001f)
                    _baseScale = Vector3.one;
                else
                    _baseScale.x = Mathf.Abs(_baseScale.x);

                _homePosition = transform.position;
                _currentHp = MaxHP;

                _fsm = new StateMachine();
                WanderState = new AnimalWanderState(this);
                FleeState = new AnimalFleeState(this);
                CombatState = new AnimalCombatState(this);
            }
        }

        private void Start()
        {
            if (_isDead) return;
            if (_currentHp <= 0f) _currentHp = MaxHP;
            _homePosition = transform.position;
            if (_fsm.CurrentState == null)
                _fsm.Initialize(WanderState);
        }

        private void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f && _spriteRenderer != null)
                    _spriteRenderer.color = _originalColor;
            }

            if (_isDead || _data == null) return;

            _fsm.Tick(Time.deltaTime);
            _debugState = _fsm.CurrentState != null ? _fsm.CurrentState.GetType().Name : "None";
        }

        private void FixedUpdate()
        {
            if (!_isDead && _data != null)
                _fsm.FixedTick(Time.fixedDeltaTime);
        }

        public void MoveVelocity(Vector2 velocity)
        {
            if (_rb == null) return;
            _rb.linearVelocity = velocity;

            if (Mathf.Abs(velocity.x) > 0.05f)
            {
                Vector3 s = _baseScale;
                s.x = Mathf.Abs(_baseScale.x) * (velocity.x >= 0f ? 1f : -1f);
                transform.localScale = s;
            }
        }

        public void StopMovement()
        {
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
        }

        public void SetThreat(Transform threat)
        {
            ThreatTarget = threat;
            ThreatDamageable = threat != null ? threat.GetComponent<IDamageable>() : null;
        }

        public void ClearThreat()
        {
            ThreatTarget = null;
            ThreatDamageable = null;
        }

        public Transform FindPlayerInDetectRange()
        {
            if (_data == null) return null;
            PlayerSurvivalController player = FindFirstObjectByType<PlayerSurvivalController>();
            if (player == null || player.CurrentHP <= 0f) return null;

            float dist = Vector2.Distance(transform.position, player.transform.position);
            return dist <= _data.detectRange ? player.transform : null;
        }

        public void TakeDamage(DamageInfo info)
        {
            if (_isDead || _data == null) return;

            _currentHp = Mathf.Max(0f, _currentHp - info.Amount);
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = _hitFlashColor;
                _flashTimer = _hitFlashDuration;
            }

            VfxEvents.Raise(VfxType.ZombieHit, transform.position, 0.85f);

            if (_currentHp <= 0f)
            {
                WorldHealthBar2D.HideIfPresent(transform);
                HandleDeath(info.Attacker != null ? info.Attacker.transform : null);
                return;
            }

            WorldHealthBar2D.ShowOnHit(transform, _currentHp, MaxHP, _worldConfig, yOffset: 0.58f, barWidth: 0.66f);

            // Phản ứng theo 3 nhóm tính cách (FS-21)
            Transform attackerTr = info.Attacker != null ? info.Attacker.transform : null;
            if (attackerTr != null)
            {
                SetThreat(attackerTr);
                if (_data.temperament == AnimalTemperament.Passive)
                {
                    _fsm.ChangeState(FleeState);
                }
                else
                {
                    _fsm.ChangeState(CombatState);
                }
            }
        }

        private void HandleDeath(Transform killer)
        {
            if (_isDead) return;
            _isDead = true;
            StopMovement();

            VfxEvents.Raise(VfxType.ZombieDeath, transform.position, 0.9f);

            Transform collector = killer;
            if (collector == null)
            {
                PlayerSurvivalController p = FindFirstObjectByType<PlayerSurvivalController>();
                if (p != null) collector = p.transform;
            }

            SpawnLoot(_data.meatDropItem, _data.meatDropAmount, collector);
            SpawnLoot(_data.leatherDropItem, _data.leatherDropAmount, collector);
            SpawnLoot(_data.boneDropItem, _data.boneDropAmount, collector);

            Debug.Log($"[Animal] Đã săn được {_data.displayName}! (Sẽ tái sinh ngoài vùng bo kín sau cơn mưa tiếp theo)");
            SetDeadForSaveLoad();
        }

        public float GetHpRatio()
        {
            return MaxHP > 0f ? Mathf.Clamp01(_currentHp / MaxHP) : 1f;
        }

        public void RestoreFullHpInPlace()
        {
            if (IsDeadOrInactive) return;
            _currentHp = MaxHP;
            WorldHealthBar2D.HideIfPresent(transform);
        }

        /// <summary>
        /// Tái sinh thú hoang tại vị trí mới ngoài vùng bo kín (sau cơn mưa hoặc khi khôi phục Save JSON).
        /// </summary>
        public void RespawnAt(Vector3 newWorldPosition, float hpRatio = 1f)
        {
            EnsureInitializedComponents();
            _allAnimals.Add(this);

            newWorldPosition.z = 0f;
            transform.position = newWorldPosition;
            _homePosition = newWorldPosition;

            if (_rb != null)
            {
                _rb.position = new Vector2(newWorldPosition.x, newWorldPosition.y);
                _rb.linearVelocity = Vector2.zero;
            }

            _isDead = false;
            _flashTimer = 0f;
            ClearThreat();
            _currentHp = Mathf.Clamp(MaxHP * Mathf.Clamp(hpRatio, 0.01f, 1f), 1f, MaxHP);

            if (_spriteRenderer != null)
                _spriteRenderer.color = _originalColor;

            transform.localScale = _baseScale;
            WorldHealthBar2D.HideIfPresent(transform);

            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            _fsm.Initialize(WanderState);
        }

        /// <summary>
        /// Đưa thú về trạng thái ẩn chờ tái sinh (không Destroy để 0 GC & giữ nguyên danh sách 70 cá thể).
        /// </summary>
        public void SetDeadForSaveLoad()
        {
            EnsureInitializedComponents();
            _allAnimals.Add(this);

            _isDead = true;
            _currentHp = 0f;
            _flashTimer = 0f;
            ClearThreat();
            StopMovement();
            WorldHealthBar2D.HideIfPresent(transform);

            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        private void SpawnLoot(ItemDataSO item, int amount, Transform collector)
        {
            if (item == null || amount <= 0 || _itemDropPrefab == null) return;

            Vector3 dropPos = transform.position + (Vector3)(Random.insideUnitCircle * 0.45f);
            dropPos.z = 0f;

            GameObject obj = ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance.Spawn(ItemDropPickup.PoolKey, _itemDropPrefab, dropPos, Quaternion.identity)
                : Instantiate(_itemDropPrefab, dropPos, Quaternion.identity);

            if (obj != null && obj.TryGetComponent(out ItemDropPickup pickup))
            {
                pickup.Initialize(item, amount, collector);
            }
        }
    }

    // ==================== 3 TRẠNG THÁI FSM CỦA ĐỘNG VẬT ====================

    public class AnimalWanderState : IState
    {
        private readonly BaseAnimal _animal;
        private Vector2 _moveDir;
        private float _stateTimer;
        private float _detectTimer;

        public AnimalWanderState(BaseAnimal animal) => _animal = animal;

        public void Enter()
        {
            _animal.ClearThreat();
            PickNextWanderStep();
        }

        public void Tick(float deltaTime)
        {
            AnimalDataSO d = _animal.Data;
            if (d == null) return;

            // Nhóm Hung dữ (Sói, Gấu) chủ động dò Player trong detectRange
            if (d.temperament == AnimalTemperament.Aggressive)
            {
                _detectTimer -= deltaTime;
                if (_detectTimer <= 0f)
                {
                    _detectTimer = 0.3f;
                    Transform player = _animal.FindPlayerInDetectRange();
                    if (player != null)
                    {
                        _animal.SetThreat(player);
                        _animal.FSM.ChangeState(_animal.CombatState);
                        return;
                    }
                }
            }

            _stateTimer -= deltaTime;
            if (_stateTimer <= 0f)
            {
                PickNextWanderStep();
            }
        }

        public void FixedTick(float fixedDeltaTime)
        {
            if (_moveDir.sqrMagnitude > 0.01f)
                _animal.MoveVelocity(_moveDir * _animal.Data.walkSpeed);
            else
                _animal.StopMovement();
        }

        public void Exit() => _animal.StopMovement();

        private void PickNextWanderStep()
        {
            AnimalDataSO d = _animal.Data;
            _stateTimer = Random.Range(d.wanderInterval * 0.6f, d.wanderInterval * 1.3f);

            // 40% đứng nghỉ, 60% đi dạo quanh vùng nhà
            if (Random.value < 0.4f)
            {
                _moveDir = Vector2.zero;
                return;
            }

            Vector2 toHome = (Vector2)_animal.HomePosition - (Vector2)_animal.transform.position;
            if (toHome.magnitude > d.wanderRadius)
                _moveDir = toHome.normalized;
            else
                _moveDir = Random.insideUnitCircle.normalized;
        }
    }

    public class AnimalFleeState : IState
    {
        private readonly BaseAnimal _animal;
        private float _fleeTimer;
        private Vector2 _fleeDir;

        public AnimalFleeState(BaseAnimal animal) => _animal = animal;

        public void Enter()
        {
            _fleeTimer = _animal.Data != null ? _animal.Data.fleeDuration : 4f;
        }

        public void Tick(float deltaTime)
        {
            _fleeTimer -= deltaTime;
            if (_fleeTimer <= 0f || _animal.ThreatTarget == null)
            {
                _animal.FSM.ChangeState(_animal.WanderState);
                return;
            }

            Vector2 away = (Vector2)_animal.transform.position - (Vector2)_animal.ThreatTarget.position;
            _fleeDir = away.sqrMagnitude > 0.001f ? away.normalized : Vector2.right;
        }

        public void FixedTick(float fixedDeltaTime)
        {
            _animal.MoveVelocity(_fleeDir * _animal.Data.runSpeed);
        }

        public void Exit() => _animal.StopMovement();
    }

    public class AnimalCombatState : IState
    {
        private readonly BaseAnimal _animal;
        private Vector2 _chaseDir;
        private float _attackTimer;

        public AnimalCombatState(BaseAnimal animal) => _animal = animal;

        public void Enter()
        {
            _attackTimer = 0.2f;
        }

        public void Tick(float deltaTime)
        {
            AnimalDataSO d = _animal.Data;
            if (d == null || _animal.ThreatTarget == null || _animal.ThreatDamageable == null || _animal.ThreatDamageable.CurrentHP <= 0f)
            {
                _animal.FSM.ChangeState(_animal.WanderState);
                return;
            }

            float dist = Vector2.Distance(_animal.transform.position, _animal.ThreatTarget.position);
            if (dist > d.maxChaseRange)
            {
                _animal.FSM.ChangeState(_animal.WanderState);
                return;
            }

            if (dist <= d.attackRange)
            {
                _chaseDir = Vector2.zero;
                _attackTimer -= deltaTime;
                if (_attackTimer <= 0f)
                {
                    _attackTimer = d.attackCooldown;
                    _animal.ThreatDamageable.TakeDamage(new DamageInfo(
                        d.attackDamage, ToolType.Unarmed, _animal.gameObject, false, _animal.ThreatTarget.position));
                }
            }
            else
            {
                _chaseDir = ((Vector2)_animal.ThreatTarget.position - (Vector2)_animal.transform.position).normalized;
            }
        }

        public void FixedTick(float fixedDeltaTime)
        {
            if (_chaseDir.sqrMagnitude > 0.01f)
                _animal.MoveVelocity(_chaseDir * _animal.Data.runSpeed);
            else
                _animal.StopMovement();
        }

        public void Exit() => _animal.StopMovement();
    }
}