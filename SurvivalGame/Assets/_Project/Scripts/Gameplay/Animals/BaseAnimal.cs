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
        private static readonly RaycastHit2D[] _steerHitBuffer = new RaycastHit2D[12];
        private static PhysicsMaterial2D _sharedZeroFrictionMat;

        public static IReadOnlyCollection<BaseAnimal> AllAnimals => _allAnimals;

        [Header("Dữ liệu Flyweight (Bắt buộc)")]
        [SerializeField] private AnimalDataSO _data;
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private GameObject _itemDropPrefab;

        [Header("Dò né & trượt qua vật cản (Cây, Đá, Công trình, Hồ nước)")]
        [SerializeField] private LayerMask _obstacleLayerMask = (1 << 0) | (1 << 4); // Default + Water
        [SerializeField] private float _obstacleLookAheadPadding = 0.85f;
        [SerializeField] private float _avoidSideLockSeconds = 0.36f;

        [Header("Phản hồi thị giác, Xoay 360° (+Y) & Chồm Tấn Công")]
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Color _hitFlashColor = new Color(1f, 0.35f, 0.35f, 1f);
        [SerializeField] private float _hitFlashDuration = 0.12f;
        [SerializeField] private float _turnSpeedDegPerSec = 540f;
        [SerializeField] private float _attackLungeDistance = 0.34f;
        [SerializeField] private float _attackRecoilDistance = 0.13f;
        [SerializeField] private float _attackAnimDuration = 0.34f;

        [Header("Trạng thái Runtime (Chỉ đọc)")]
        [SerializeField] private float _currentHp;
        [SerializeField] private string _debugState;

        private Rigidbody2D _rb;
        private Collider2D _collider;
        private Transform _attackVisualRoot;
        private StateMachine _fsm;
        private Color _originalColor = Color.white;
        private float _flashTimer;
        private bool _isDead;
        private Vector3 _homePosition;
        private Vector3 _baseScale;

        // Trạng thái né vật cản & gỡ kẹt
        private int _preferredAvoidSide = 1;
        private float _avoidLockTimer;
        private Vector2 _lastStuckCheckPos;
        private float _stuckCheckTimer;
        private float _unstuckForceTimer;
        private float _lastDesiredSpeed;

        // Trạng thái hoạt ảnh chồm tới -> giật lùi khi tấn công
        private float _attackAnimTimer;
        private float _activeAttackAnimDuration;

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

        private static PhysicsMaterial2D GetZeroFrictionMaterial()
        {
            if (_sharedZeroFrictionMat == null)
            {
                _sharedZeroFrictionMat = new PhysicsMaterial2D("Animal_ZeroFriction")
                {
                    friction = 0f,
                    bounciness = 0f
                };
            }
            return _sharedZeroFrictionMat;
        }

        private void EnsureInitializedComponents()
        {
            if (_obstacleLayerMask.value == 0)
                _obstacleLayerMask = (1 << 0) | (1 << 4);

            PhysicsMaterial2D zeroFric = GetZeroFrictionMaterial();

            if (_rb == null)
            {
                _rb = GetComponent<Rigidbody2D>();
                if (_rb != null)
                {
                    _rb.bodyType = RigidbodyType2D.Dynamic;
                    _rb.gravityScale = 0f;
                    _rb.freezeRotation = true;
                    if (_rb.sharedMaterial == null)
                        _rb.sharedMaterial = zeroFric;
                }
            }

            if (_collider == null)
            {
                _collider = GetComponent<Collider2D>();
                if (_collider != null && _collider.sharedMaterial == null)
                    _collider.sharedMaterial = zeroFric;
            }

            if (_spriteRenderer == null)
                _spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            EnsureAttackVisualPivot();

            if (_fsm == null)
            {
                if (_spriteRenderer != null)
                    _originalColor = _spriteRenderer.color;

                _baseScale = transform.localScale;
                if (Mathf.Abs(_baseScale.x) < 0.001f || Mathf.Abs(_baseScale.y) < 0.001f)
                    _baseScale = Vector3.one;
                else
                    _baseScale = new Vector3(Mathf.Abs(_baseScale.x), Mathf.Abs(_baseScale.y), 1f);

                transform.localScale = _baseScale;
                _homePosition = transform.position;
                _lastStuckCheckPos = transform.position;
                _preferredAvoidSide = (GetInstanceID() & 1) == 0 ? 1 : -1;
                _currentHp = MaxHP;

                _fsm = new StateMachine();
                WanderState = new AnimalWanderState(this);
                FleeState = new AnimalFleeState(this);
                CombatState = new AnimalCombatState(this);
            }
        }

        /// <summary>
        /// Tách Sprite hiển thị sang khớp con AttackVisual để thú có thể chồm tới (+Y) & giật lùi mượt mà
        /// ngay cả khi Collider gốc đang tỳ sát vào người Player.
        /// </summary>
        private void EnsureAttackVisualPivot()
        {
            if (_attackVisualRoot != null || _spriteRenderer == null)
                return;

            if (_spriteRenderer.transform != transform)
            {
                _attackVisualRoot = _spriteRenderer.transform;
                return;
            }

            Transform existing = transform.Find("AttackVisual");
            GameObject visObj;
            if (existing != null)
            {
                visObj = existing.gameObject;
            }
            else
            {
                visObj = new GameObject("AttackVisual");
                visObj.layer = gameObject.layer;
                visObj.transform.SetParent(transform, false);
                visObj.transform.localPosition = Vector3.zero;
                visObj.transform.localRotation = Quaternion.identity;
                visObj.transform.localScale = Vector3.one;
            }

            _attackVisualRoot = visObj.transform;
            if (!visObj.TryGetComponent(out SpriteRenderer childSr))
                childSr = visObj.AddComponent<SpriteRenderer>();

            SpriteRenderer rootSr = _spriteRenderer;
            childSr.sprite = rootSr.sprite;
            childSr.color = rootSr.color;
            childSr.sharedMaterial = rootSr.sharedMaterial;
            childSr.sortingLayerID = rootSr.sortingLayerID;
            childSr.sortingOrder = rootSr.sortingOrder;
            childSr.flipX = rootSr.flipX;
            childSr.flipY = rootSr.flipY;
            childSr.drawMode = rootSr.drawMode;
            childSr.maskInteraction = rootSr.maskInteraction;
            childSr.spriteSortPoint = rootSr.spriteSortPoint;

            rootSr.enabled = false;
            _spriteRenderer = childSr;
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
            float dt = Time.deltaTime;

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f && _spriteRenderer != null)
                    _spriteRenderer.color = _originalColor;
            }

            UpdateAttackLungeAnimation(dt);

            if (_isDead || _data == null) return;

            _fsm.Tick(dt);
            _debugState = _fsm.CurrentState != null ? _fsm.CurrentState.GetType().Name : "None";
        }

        private void FixedUpdate()
        {
            if (!_isDead && _data != null)
            {
                _fsm.FixedTick(Time.fixedDeltaTime);
                MonitorAndRecoverIfStuck(Time.fixedDeltaTime);
            }
        }

        public void MoveVelocity(Vector2 velocity)
        {
            if (_rb == null) return;
            _rb.linearVelocity = velocity;
            _lastDesiredSpeed = velocity.magnitude;

            if (velocity.sqrMagnitude > 0.0025f)
            {
                RotateTowardsDirection(velocity, Time.fixedDeltaTime);
            }
        }

        public void StopMovement()
        {
            _lastDesiredSpeed = 0f;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
        }

        // ==================== CHỒM TỚI & GIẬT LÙI KHI TẤN CÔNG ====================

        public void TriggerAttackLunge()
        {
            EnsureAttackVisualPivot();
            float cd = _data != null ? Mathf.Max(0.25f, _data.attackCooldown) : 1.0f;
            _activeAttackAnimDuration = Mathf.Min(_attackAnimDuration, cd * 0.85f);
            _attackAnimTimer = _activeAttackAnimDuration;
            AudioEvents.RaiseSfx(SfxType.MeleeSwing, 0.65f);
        }

        private void UpdateAttackLungeAnimation(float dt)
        {
            if (_attackVisualRoot == null || _attackAnimTimer <= 0f)
                return;

            _attackAnimTimer -= dt;
            if (_attackAnimTimer <= 0f || _activeAttackAnimDuration <= 0.01f)
            {
                ResetAttackLungeImmediate();
                return;
            }

            float t = 1f - Mathf.Clamp01(_attackAnimTimer / _activeAttackAnimDuration);
            float bodyLengthBoost = Mathf.Clamp(GetBodyHalfLength() * 0.36f, 0.26f, 0.42f);
            float lungePeak = Mathf.Max(_attackLungeDistance, bodyLengthBoost);
            float recoilDepth = -Mathf.Abs(_attackRecoilDistance);

            float localY;
            float scaleX;
            float scaleY;

            if (t < 0.16f)
            {
                // Pha 1: Co nhẹ lấy đà trước khi chồm
                float p = t / 0.16f;
                localY = Mathf.Lerp(0f, -0.07f, p);
                scaleX = Mathf.Lerp(1f, 1.06f, p);
                scaleY = Mathf.Lerp(1f, 0.92f, p);
            }
            else if (t < 0.42f)
            {
                // Pha 2: Phóng chồm mạnh về phía trước (+Y) húc/đớp mục tiêu
                float p = (t - 0.16f) / 0.26f;
                float eased = 1f - (1f - p) * (1f - p);
                localY = Mathf.Lerp(-0.07f, lungePeak, eased);
                scaleX = Mathf.Lerp(1.06f, 0.90f, eased);
                scaleY = Mathf.Lerp(0.92f, 1.14f, eased);
            }
            else if (t < 0.72f)
            {
                // Pha 3: Giật bật ngược về sau một nhịp sau cú va chạm
                float p = (t - 0.42f) / 0.30f;
                float eased = p * (2f - p);
                localY = Mathf.Lerp(lungePeak, recoilDepth, eased);
                scaleX = Mathf.Lerp(0.90f, 1.05f, eased);
                scaleY = Mathf.Lerp(1.14f, 0.94f, eased);
            }
            else
            {
                // Pha 4: Hồi êm về tư thế chuẩn
                float p = (t - 0.72f) / 0.28f;
                localY = Mathf.Lerp(recoilDepth, 0f, p);
                scaleX = Mathf.Lerp(1.05f, 1f, p);
                scaleY = Mathf.Lerp(0.94f, 1f, p);
            }

            _attackVisualRoot.localPosition = new Vector3(0f, localY, 0f);
            _attackVisualRoot.localScale = new Vector3(scaleX, scaleY, 1f);
        }

        private void ResetAttackLungeImmediate()
        {
            _attackAnimTimer = 0f;
            if (_attackVisualRoot != null)
            {
                _attackVisualRoot.localPosition = Vector3.zero;
                _attackVisualRoot.localScale = Vector3.one;
            }
        }

        // ==================== NÉ VẬT CẢN & TRƯỢT MƯỢT QUANH CÂY / ĐÁ / TƯỜNG / HỒ ====================

        public Vector2 GetSteeredDirection(Vector2 desiredDir, float deltaTime, Transform ignoreTarget = null)
        {
            if (desiredDir.sqrMagnitude < 0.0004f)
                return Vector2.zero;

            desiredDir.Normalize();

            if (_avoidLockTimer > 0f)
                _avoidLockTimer -= deltaTime;

            if (_unstuckForceTimer > 0f)
            {
                _unstuckForceTimer -= deltaTime;
                Vector2 escapeDir = RotateVec2(desiredDir, 105f * _preferredAvoidSide);
                if (!TryDetectBlockingObstacle(escapeDir, ignoreTarget, out _))
                    return escapeDir;
            }

            if (!TryDetectBlockingObstacle(desiredDir, ignoreTarget, out RaycastHit2D frontHit))
                return desiredDir;

            // Khi chưa khóa hướng lách, ưu tiên trượt xuôi theo tiếp tuyến bề mặt vật cản để không bị khựng vuông góc
            if (_avoidLockTimer <= 0f && frontHit.normal.sqrMagnitude > 0.01f)
            {
                Vector2 leftTangent = new Vector2(-frontHit.normal.y, frontHit.normal.x); // xoay +90 độ
                float dotLeft = Vector2.Dot(desiredDir, leftTangent);
                if (Mathf.Abs(dotLeft) > 0.06f)
                    _preferredAvoidSide = dotLeft >= 0f ? 1 : -1;
            }

            float[] steerAngles = { 22f, 42f, 64f, 88f, 115f, 142f };
            int firstSide = _preferredAvoidSide;
            int secondSide = -_preferredAvoidSide;

            for (int i = 0; i < steerAngles.Length; i++)
            {
                float ang = steerAngles[i];
                Vector2 dirA = RotateVec2(desiredDir, ang * firstSide);
                if (!TryDetectBlockingObstacle(dirA, ignoreTarget, out _))
                {
                    _avoidLockTimer = _avoidSideLockSeconds;
                    return dirA;
                }

                if (_avoidLockTimer <= 0f || ang >= 64f)
                {
                    Vector2 dirB = RotateVec2(desiredDir, ang * secondSide);
                    if (!TryDetectBlockingObstacle(dirB, ignoreTarget, out _))
                    {
                        _preferredAvoidSide = secondSide;
                        _avoidLockTimer = _avoidSideLockSeconds;
                        return dirB;
                    }
                }
            }

            // Nếu khe quá hẹp, trượt tiếp tuyến dọc mặt phẳng vật cản gần nhất
            if (frontHit.normal.sqrMagnitude > 0.01f)
            {
                Vector2 slide = desiredDir - Vector2.Dot(desiredDir, frontHit.normal) * frontHit.normal;
                if (slide.sqrMagnitude > 0.01f)
                    return slide.normalized;
            }

            return RotateVec2(desiredDir, 95f * firstSide);
        }

        private bool TryDetectBlockingObstacle(Vector2 dir, Transform ignoreTarget, out RaycastHit2D closestHit)
        {
            closestHit = default;
            float castRadius = Mathf.Max(0.24f, GetBodyHalfWidth() * 0.88f);
            float snoutReach = Mathf.Max(0f, GetBodyHalfLength() - castRadius);
            float castDist = snoutReach + _obstacleLookAheadPadding;

            ContactFilter2D filter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = _obstacleLayerMask,
                useTriggers = false
            };

            int hitCount = Physics2D.CircleCast(
                transform.position,
                castRadius,
                dir,
                filter,
                _steerHitBuffer,
                castDist);

            float bestDist = float.MaxValue;
            bool found = false;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = _steerHitBuffer[i];
                Collider2D col = hit.collider;
                if (col == null || col.isTrigger) continue;
                if (col.gameObject == gameObject || col.transform.IsChildOf(transform)) continue;
                if (ignoreTarget != null && (col.transform == ignoreTarget || col.transform.IsChildOf(ignoreTarget)))
                    continue;

                // Bỏ qua các thực thể di động (Player / Thú khác / Zombie) để thú không tự né mục tiêu đang săn
                Rigidbody2D hitRb = hit.rigidbody;
                if (hitRb != null && hitRb.bodyType == RigidbodyType2D.Dynamic)
                    continue;

                if (hit.distance < bestDist)
                {
                    bestDist = hit.distance;
                    closestHit = hit;
                    found = true;
                }
            }

            return found;
        }

        private void MonitorAndRecoverIfStuck(float fixedDt)
        {
            if (_lastDesiredSpeed < 0.6f)
            {
                _stuckCheckTimer = 0f;
                _lastStuckCheckPos = transform.position;
                return;
            }

            _stuckCheckTimer += fixedDt;
            if (_stuckCheckTimer < 0.28f)
                return;

            Vector2 curPos = transform.position;
            float moved = Vector2.Distance(curPos, _lastStuckCheckPos);
            float expected = _lastDesiredSpeed * _stuckCheckTimer;

            _lastStuckCheckPos = curPos;
            _stuckCheckTimer = 0f;

            if (moved < expected * 0.16f)
            {
                _preferredAvoidSide = -_preferredAvoidSide;
                _avoidLockTimer = _avoidSideLockSeconds * 1.25f;
                _unstuckForceTimer = 0.32f;
            }
        }

        private float GetBodyHalfWidth()
        {
            if (_collider is CapsuleCollider2D cap)
                return Mathf.Max(0.28f, cap.size.x * 0.5f * Mathf.Abs(transform.lossyScale.x));
            if (_collider is CircleCollider2D cir)
                return Mathf.Max(0.28f, cir.radius * Mathf.Abs(transform.lossyScale.x));
            return _collider != null ? Mathf.Max(0.28f, _collider.bounds.extents.x) : 0.38f;
        }

        private float GetBodyHalfLength()
        {
            if (_collider is CapsuleCollider2D cap)
                return Mathf.Max(0.35f, cap.size.y * 0.5f * Mathf.Abs(transform.lossyScale.y));
            if (_collider is CircleCollider2D cir)
                return Mathf.Max(0.35f, cir.radius * Mathf.Abs(transform.lossyScale.y));
            return _collider != null ? Mathf.Max(0.35f, _collider.bounds.extents.y) : 0.45f;
        }

        private static Vector2 RotateVec2(Vector2 v, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos).normalized;
        }

        public void RotateTowardsDirection(Vector2 dir, float deltaTime)
        {
            if (dir.sqrMagnitude < 0.0004f) return;
            float targetAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            float nextAngle = Mathf.MoveTowardsAngle(transform.eulerAngles.z, targetAngle, _turnSpeedDegPerSec * deltaTime);
            transform.rotation = Quaternion.Euler(0f, 0f, nextAngle);
        }

        public void FaceWorldPoint(Vector3 worldPos, float deltaTime)
        {
            RotateTowardsDirection((Vector2)worldPos - (Vector2)transform.position, deltaTime);
        }

        /// <summary>
        /// Tính tầm cắn/húc theo mép Collider để các loài thú thân dài (Heo 1.2x2.0, Hươu 1.1x2.0, Sói 1.1x1.8, Gấu 1.5x2.4)
        /// không bị chính mõm Collider dài cản mất đòn đánh khi áp sát Player.
        /// </summary>
        public bool IsWithinAttackReach(Vector3 targetWorldPos)
        {
            float cfgRange = _data != null ? _data.attackRange : 1.1f;
            if (Vector2.Distance(transform.position, targetWorldPos) <= cfgRange)
                return true;

            if (_collider != null && _collider.enabled)
            {
                Vector2 closestOnBody = _collider.ClosestPoint(targetWorldPos);
                float edgeToTargetCenter = Vector2.Distance(closestOnBody, targetWorldPos);
                float effectiveEdgeReach = Mathf.Max(0.75f, cfgRange - 0.32f);
                return edgeToTargetCenter <= effectiveEdgeReach;
            }

            return false;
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

            float halfSpan = _collider != null
                ? Mathf.Max(_collider.bounds.extents.x, _collider.bounds.extents.y)
                : 0.45f;
            float hpYOffset = Mathf.Max(0.66f, halfSpan + 0.24f);
            float hpBarWidth = Mathf.Clamp(halfSpan * 1.15f, 0.68f, 1.12f);
            WorldHealthBar2D.ShowOnHit(transform, _currentHp, MaxHP, _worldConfig, yOffset: hpYOffset, barWidth: hpBarWidth);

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
            _avoidLockTimer = 0f;
            _unstuckForceTimer = 0f;
            _stuckCheckTimer = 0f;
            _lastStuckCheckPos = newWorldPosition;
            ResetAttackLungeImmediate();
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
            ResetAttackLungeImmediate();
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
            {
                Vector2 steered = _animal.GetSteeredDirection(_moveDir, fixedDeltaTime);
                _animal.MoveVelocity(steered * _animal.Data.walkSpeed);
            }
            else
            {
                _animal.StopMovement();
            }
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
            Vector2 desiredAway = away.sqrMagnitude > 0.001f ? away.normalized : Vector2.right;
            _fleeDir = _animal.GetSteeredDirection(desiredAway, deltaTime, _animal.ThreatTarget);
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

            if (_animal.IsWithinAttackReach(_animal.ThreatTarget.position))
            {
                _chaseDir = Vector2.zero;
                _animal.FaceWorldPoint(_animal.ThreatTarget.position, deltaTime);
                _attackTimer -= deltaTime;
                if (_attackTimer <= 0f)
                {
                    _attackTimer = d.attackCooldown;
                    _animal.TriggerAttackLunge();
                    _animal.ThreatDamageable.TakeDamage(new DamageInfo(
                        d.attackDamage, ToolType.Unarmed, _animal.gameObject, false, _animal.ThreatTarget.position));
                }
            }
            else
            {
                Vector2 desiredDir = ((Vector2)_animal.ThreatTarget.position - (Vector2)_animal.transform.position).normalized;
                _chaseDir = _animal.GetSteeredDirection(desiredDir, deltaTime, _animal.ThreatTarget);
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