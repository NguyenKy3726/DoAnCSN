using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Systems.Defense;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Gameplay.Towers
{
    /// <summary>
    /// Lớp nền cho các Tháp tấn công (Tháp Điện & Pháo AoE).
    /// Kế thừa BaseBuilding, đọc 100% thông số tĩnh từ BuildingDataSO (Flyweight)
    /// và ủy quyền cơ chế gây sát thương cho ITowerAttackStrategy (Strategy Pattern).
    /// </summary>
    public class BaseTower : BaseBuilding
    {
        [Header("Bộ phận hiển thị & Quét mục tiêu")]
        [SerializeField] private Transform _turretHead;      // Khớp xoay (chứa nòng tháp) sẽ xoay chĩa vào kẻ địch
        [SerializeField] private Transform _firePoint;       // Đầu mũi nòng — nơi tia sét/đạn xuất phát
        [SerializeField] private LayerMask _enemyLayerMask;  // CHỈ tích Layer 'Enemy' để không bắn nhầm Player hay Cây
        [SerializeField] private float _rotationSpeed = 12f; // Độ mượt khi xoay nòng (thông số kỹ thuật hiển thị)

        [Header("Debug Gizmos")]
        [SerializeField] private bool _drawRangeGizmo = true; // Vẽ vòng tròn tầm bắn trong Scene View khi chọn tháp

        private ITowerAttackStrategy _attackStrategy; // Chiến lược bắn đang gắn trên tháp
        private Transform _currentTarget;             // Mục tiêu gần nhất hiện đang khóa
        private float _attackCooldown;                // Đếm ngược thời gian tới phát bắn tiếp theo
        private bool _isCapRegistered;                // Đảm bảo không cộng trùng điểm trần phòng thủ 2 lần

        // Đọc toàn bộ chỉ số chiến đấu trực tiếp từ _data (BuildingDataSO của lớp cha BaseBuilding)
        public int DefenseCapCost => _data != null ? _data.defenseCapCost : 0;
        public float AttackDamage => _data != null ? _data.attackDamage : 0f;
        public float AttackRange => _data != null ? _data.attackRange : 0f;
        public float AttackInterval => (_data != null && _data.attackInterval > 0f) ? _data.attackInterval : 1f;
        public float SecondaryRadius => _data != null ? _data.aoeRadius : 0f;
        public int MaxChainTargets => _data != null ? _data.maxChainTargets : 1;
        public LayerMask EnemyLayerMask => _enemyLayerMask; // [THÊM DÒNG NÀY] Chia sẻ LayerMask cho Strategy
        protected virtual void Awake()
        {
            // Tự động tìm chiến lược bắn (ITowerAttackStrategy) gắn chung trên GameObject này
            _attackStrategy = GetComponent<ITowerAttackStrategy>();
        }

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
            // Hỗ trợ kéo thả trực tiếp Prefab tháp ra Scene test mà không cần qua BuildingFactory
            RegisterDefenseCap();
        }

        protected override void Update()
        {
            base.Update(); // Giữ nguyên logic đếm ngược reset tháo dỡ từ BaseBuilding

            if (_data == null || AttackRange <= 0f) return;

            // 1. Giảm thời gian hồi chiêu bắn
            if (_attackCooldown > 0f)
                _attackCooldown -= Time.deltaTime;

            // 2. Nếu chưa có mục tiêu, hoặc mục tiêu đã chết / chạy ra khỏi tầm -> tìm mục tiêu gần nhất mới
            if (!IsTargetValid(_currentTarget))
            {
                _currentTarget = FindNearestEnemy();
            }

            if (_currentTarget == null) return;

            // 3. Xoay nòng tháp hướng mượt về phía kẻ địch
            RotateTurretTowards(_currentTarget.position);

            // 4. Hết hồi chiêu -> Gọi Strategy khai hỏa
            if (_attackCooldown <= 0f)
            {
                FireAtTarget();
                _attackCooldown = AttackInterval;
            }
        }

        /// <summary>
        /// Cho phép hoán đổi chiến lược bắn lúc runtime (Strategy Pattern).
        /// </summary>
        public void SetAttackStrategy(ITowerAttackStrategy strategy)
        {
            _attackStrategy = strategy;
        }

        /// <summary>
        /// Quét tất cả Collider trên Layer 'Enemy' trong bán kính AttackRange và chọn mục tiêu gần nhất.
        /// </summary>
        private Transform FindNearestEnemy()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, AttackRange, _enemyLayerMask);

            Transform nearest = null;
            float shortestSqrDist = float.MaxValue;

            foreach (Collider2D hit in hits)
            {
                IDamageable damageable = hit.GetComponent<IDamageable>();
                if (damageable == null || damageable.CurrentHP <= 0f) continue;

                float sqrDist = (hit.transform.position - transform.position).sqrMagnitude;
                if (sqrDist < shortestSqrDist)
                {
                    shortestSqrDist = sqrDist;
                    nearest = hit.transform;
                }
            }

            return nearest;
        }

        /// <summary>
        /// Kiểm tra mục tiêu đang khóa còn tồn tại, còn máu > 0 và còn nằm trong tầm bắn không.
        /// </summary>
        private bool IsTargetValid(Transform target)
        {
            if (target == null || !target.gameObject.activeInHierarchy) return false;

            IDamageable damageable = target.GetComponent<IDamageable>();
            if (damageable == null || damageable.CurrentHP <= 0f) return false;

            float sqrDist = (target.position - transform.position).sqrMagnitude;
            return sqrDist <= AttackRange * AttackRange;
        }

        /// <summary>
        /// Xoay khớp _turretHead hướng về mục tiêu (quy ước sprite nòng mặc định chĩa sang phải +X).
        /// </summary>
        private void RotateTurretTowards(Vector3 targetPos)
        {
            if (_turretHead == null) return;

            Vector2 dir = targetPos - _turretHead.position;
            float targetAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Quaternion targetRot = Quaternion.Euler(0f, 0f, targetAngle);

            _turretHead.rotation = Quaternion.Lerp(_turretHead.rotation, targetRot, _rotationSpeed * Time.deltaTime);
        }

        /// <summary>
        /// Ủy quyền hành động tấn công sang ITowerAttackStrategy.
        /// </summary>
        private void FireAtTarget()
        {
            if (_attackStrategy == null)
            {
                Debug.LogWarning($"[BaseTower] {name} chưa gắn chiến lược bắn (ITowerAttackStrategy)!");
                return;
            }

            Transform origin = _firePoint != null ? _firePoint : transform;
            _attackStrategy.ExecuteAttack(origin, _currentTarget, AttackDamage, SecondaryRadius);
            if (_data != null && _data.category == BuildingCategory.TeslaTower && _currentTarget != null)
            {
                VfxEvents.Raise(VfxType.ElectricSpark, _currentTarget.position, 1f);
            }
        }

        // ==================== TÍCH HỢP TRẦN ĐIỂM PHÒNG THỦ ====================

        /// <summary>
        /// Kiểm tra đủ phần chênh lệch điểm trần trước khi cho phép nâng cấp Tháp lên bậc tiếp theo.
        /// </summary>
        public override BaseBuilding UpgradeInPlace()
        {
            if (!CanUpgrade)
            {
                return base.UpgradeInPlace();
            }

            if (DefenseCapManager.Instance != null)
            {
                int nextCost = _data.nextUpgrade.defenseCapCost;
                if (!DefenseCapManager.Instance.Model.CanAffordUpgrade(DefenseCapCost, nextCost))
                {
                    Debug.LogWarning($"[BaseTower] KHÔNG ĐỦ ĐIỂM TRẦN để nâng cấp {name} " +
                                     $"(cần thêm {nextCost - DefenseCapCost} điểm)!");
                    return null;
                }
            }

            // Gỡ điểm bậc cũ trước khi sinh tháp bậc mới để tổng điểm cập nhật chính xác trong cùng frame
            UnregisterDefenseCap();
            return base.UpgradeInPlace();
        }

        private void OnDestroy()
        {
            // Bị Zombie phá hủy hoặc người chơi tháo dỡ -> tự trả lại điểm trần phòng thủ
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
            if (!_drawRangeGizmo || AttackRange <= 0f) return;

            // Vẽ vòng tròn vàng thể hiện tầm bắn chuẩn (VD: 6m = 6 ô lưới) khi bấm chọn tháp trong Scene
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, AttackRange);
        }
    }
}