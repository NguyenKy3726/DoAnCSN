using System;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Lớp nền (Base Class) cho tất cả công trình đặt trên lưới 1x1.
    /// Cài đặt 3 Interface: IDamageable (nhận sát thương), IDismantlable (tháo dỡ), IRepairable (sửa chữa).
    /// </summary>
    public class BaseBuilding : MonoBehaviour, IDamageable, IDismantlable, IRepairable
    {
        [Header("Dữ liệu & Trạng thái (Runtime)")]
        [SerializeField] protected BuildingDataSO _data;        // Dữ liệu tĩnh Flyweight của công trình    
        [SerializeField] protected float _currentHp;            // Máu hiện tại
        [SerializeField] protected float _maxHp;                // Máu tối đa (đọc từ SO)
        [SerializeField] protected bool _hasHealth = true;      // False với công trình không có máu (như Đuốc/Lửa trại)

        [Header("Cấu hình Tháo dỡ (Dismantle)")]
        [SerializeField] private float _dismantleThreshold = 100f; // Ngưỡng điểm để tháo dỡ bằng tay/công cụ thường
        [SerializeField] private int _hammerHitsRequired = 4;      // Số nhát Búa thu hồi cần thiết (4 hoặc 2; Đuốc = 1)
        [SerializeField] private float _dismantleResetDelay = 5f;  // Tự reset thanh tháo dỡ sau 5s nếu ngừng đập

        // Trạng thái nội bộ
        private Vector2Int _cellPosition;      // Tọa độ ô lưới mà công trình này đang đứng
        private GridSystem _gridSystem;        // Tham chiếu GridSystem để tự gỡ ô khi bị phá/tháo dỡ
        private float _dismantleProgress;      // Điểm tháo dỡ đã tích lũy (khi dùng tay/rìu/cuốc)
        private int _hammerHitsCount;          // Số nhát búa đã đập
        private float _lastDismantleHitTime;   // Thời điểm đập tháo dỡ gần nhất để đếm ngược 5s

        // Thuộc tính công khai cho các hệ thống khác đọc
        public BuildingDataSO Data => _data;
        public Vector2Int CellPosition => _cellPosition;
        public float CurrentHP => _currentHp;
        public float MaxHP => _maxHp;

        // Sự kiện phát ra khi công trình thay đổi máu, bị tháo dỡ hoặc bị phá hủy (để UI/Save/Factory lắng nghe)
        public event Action<BaseBuilding, float, float> OnHealthChanged;
        public event Action<BaseBuilding, float> OnDismantled; // Tham số float là tỷ lệ % HP còn lại để lưu vào item rơi ra
        public event Action<BaseBuilding> OnDestroyed;

        /// <summary>
        /// Hàm khởi tạo được gọi ngay bởi BuildingFactory sau khi sinh Prefab.
        /// hpRatio: tỷ lệ máu ban đầu (1f = đầy máu, < 1f nếu đặt lại công trình cũ từng tháo dỡ).
        /// </summary>
        public virtual void Initialize(
            BuildingDataSO data,
            Vector2Int cellPos,
            GridSystem gridSystem,
            float maxHpOverride = 100f,
            float hpRatio = 1f)
        {
            _data = data;
            _cellPosition = cellPos;
            _gridSystem = gridSystem;

            // Gán máu tối đa (sẽ đọc từ _data ở bước nối SO, tạm dùng maxHpOverride nếu chưa gán SO)
            _maxHp = Mathf.Max(1f, maxHpOverride);
            _currentHp = Mathf.Clamp(_maxHp * hpRatio, 1f, _maxHp);

            _dismantleProgress = 0f;
            _hammerHitsCount = 0;

            OnHealthChanged?.Invoke(this, _currentHp, _maxHp);
        }

        protected virtual void Update()
        {
            // Tự động reset tiến trình tháo dỡ nếu người chơi ngừng đập quá 5 giây
            if ((_dismantleProgress > 0f || _hammerHitsCount > 0) &&
                Time.time - _lastDismantleHitTime >= _dismantleResetDelay)
            {
                _dismantleProgress = 0f;
                _hammerHitsCount = 0;
            }
        }

        // ==================== 1. IDamageable (Nhận sát thương) ====================

        public virtual void TakeDamage(DamageInfo info)
        {
            if (!_hasHealth || _currentHp <= 0f) return; // Công trình không có HP hoặc đã sập thì bỏ qua

            _currentHp = Mathf.Max(0f, _currentHp - info.Amount);
            OnHealthChanged?.Invoke(this, _currentHp, _maxHp);

            Debug.Log($"[BaseBuilding] {name} nhận {info.Amount} sát thương -> HP còn: {_currentHp}/{_maxHp}");

            if (_currentHp <= 0f)
            {
                HandleDestroyed();
            }
        }

        // ==================== 2. IDismantlable (Tháo dỡ thu hồi) ====================

        public virtual void ApplyDismantleHit(float progressOrHits, bool isHammer)
        {
            _lastDismantleHitTime = Time.time; // Ghi lại mốc giờ để đếm lại 5 giây reset

            if (isHammer)
            {
                // Dùng Búa thu hồi: đếm theo số nhát cố định (không trừ máu công trình)
                _hammerHitsCount += Mathf.Max(1, Mathf.RoundToInt(progressOrHits));
                Debug.Log($"[BaseBuilding] Tháo dỡ bằng Búa: {_hammerHitsCount}/{_hammerHitsRequired} nhát");

                if (_hammerHitsCount >= _hammerHitsRequired)
                {
                    HandleDismantled();
                }
            }
            else
            {
                // Dùng Tay/Rìu/Cuốc/Khoan: tích 40 điểm/nhát (0 trừ HP, 0 mất độ bền)
                _dismantleProgress += progressOrHits;
                Debug.Log($"[BaseBuilding] Tháo dỡ thường: {_dismantleProgress}/{_dismantleThreshold} điểm");

                if (_dismantleProgress >= _dismantleThreshold)
                {
                    HandleDismantled();
                }
            }
        }

        public float GetHpRatio()
        {
            if (!_hasHealth || _maxHp <= 0f) return 1f;
            return Mathf.Clamp01(_currentHp / _maxHp);
        }

        // ==================== 3. IRepairable (Sửa chữa) ====================

        public virtual bool NeedsRepair()
        {
            // Công trình không có máu (Lửa trại/Đuốc) hoặc đang đầy máu thì không cần sửa
            return _hasHealth && _currentHp < _maxHp;
        }

        public virtual void RepairByPercent(float percent)
        {
            if (!NeedsRepair() || percent <= 0f) return;

            float healAmount = _maxHp * percent; // VD: Cờ lê 0.15f (15%), Thú Thợ máy 0.05f (5%)
            _currentHp = Mathf.Min(_maxHp, _currentHp + healAmount);
            OnHealthChanged?.Invoke(this, _currentHp, _maxHp);

            Debug.Log($"[BaseBuilding] Đã sửa {name} (+{healAmount:F1} HP) -> HP hiện tại: {_currentHp}/{_maxHp}");
        }

        // ==================== Xử lý dọn dẹp khi bị phá / tháo dỡ ====================

        protected virtual void HandleDismantled()
        {
            float savedHpRatio = GetHpRatio(); // Lưu lại % máu cũ trước khi xóa
            Debug.Log($"[BaseBuilding] Đã tháo dỡ {name}! Tỷ lệ HP lưu lại: {savedHpRatio * 100f:F0}%");

            ReleaseGridCell();
            OnDismantled?.Invoke(this, savedHpRatio);
            Destroy(gameObject);
        }

        protected virtual void HandleDestroyed()
        {
            Debug.Log($"[BaseBuilding] Công trình {name} đã bị phá hủy hoàn toàn!");

            ReleaseGridCell();
            OnDestroyed?.Invoke(this);
            Destroy(gameObject);
        }

        /// <summary>
        /// Gỡ ô khỏi GridSystem để ô đất đó trống trở lại và có thể xây công trình mới.
        /// </summary>
        private void ReleaseGridCell()
        {
            if (_gridSystem != null)
            {
                _gridSystem.UnregisterCell(_cellPosition);
            }
        }
        // ===== BỔ SUNG VÀO BaseBuilding.cs =====

        [Header("Cấu hình Nâng cấp Thực địa (In-place Upgrade)")]
        [Tooltip("Prefab của bậc kế tiếp (ví dụ: Tường Gỗ giữ Prefab Tường Đá). Để trống nếu là bậc tối đa.")]
        [SerializeField] protected BaseBuilding _nextTierPrefab;
        [SerializeField] protected string _nextTierBuildingId;
        [SerializeField] protected float _nextTierMaxHp;
        [SerializeField] protected Color _upgradeVisualColor = Color.white; // Màu đổi tạm để nhận diện bậc mới (nếu chưa có sprite riêng)

        public bool CanUpgrade => _nextTierPrefab != null;
        public string NextTierBuildingId => _nextTierBuildingId;
        public float NextTierMaxHp => _nextTierMaxHp;

        /// <summary>
        /// Nâng cấp công trình ngay tại vị trí hiện tại.
        /// Sau khi nâng cấp, công trình bậc mới sẽ hồi đầy 100% Max HP.
        /// </summary>
        public virtual BaseBuilding UpgradeInPlace()
        {
            if (!CanUpgrade)
            {
                Debug.LogWarning($"[BaseBuilding] {name} đã đạt bậc tối đa, không thể nâng cấp tiếp!");
                return null;
            }

            // 1. Lấy tên công trình an toàn (dùng tên file SO nếu có, không thì dùng tên GameObject) -> sửa lỗi CS1061
            string currentName = _data != null ? _data.name : name;

            // 2. Tính lượng Max HP mới cho bậc kế tiếp (nếu quên nhập ở Inspector thì tự nhân 1.5 lần)
            float newMaxHp = _nextTierMaxHp > 0f ? _nextTierMaxHp : _maxHp * 1.5f;

            Debug.Log($"[BaseBuilding] Nâng cấp {currentName} -> {_nextTierBuildingId} " +
                      $"(HP cũ: {_currentHp}/{_maxHp} -> Đầy HP mới: {newMaxHp}/{newMaxHp})");

            // 3. Sinh công trình bậc mới tại đúng vị trí, góc xoay và nằm chung thư mục BuildingsContainer
            BaseBuilding newBuilding = Instantiate(_nextTierPrefab, transform.position, transform.rotation, transform.parent);
            newBuilding.name = $"{_nextTierBuildingId}_{_cellPosition.x}_{_cellPosition.y}";

            // 4. Khởi tạo chỉ số cho công trình mới với hpRatio = 1f (hồi đầy 100% HP)
            newBuilding.Initialize(
                data: null,
                cellPos: _cellPosition,
                gridSystem: _gridSystem,
                maxHpOverride: newMaxHp,
                hpRatio: 1f // 1f = 100% Max HP
            );

            // Đổi màu tạm để dễ nhìn phân biệt cấp độ (khi chưa vẽ sprite riêng)
            var newRenderer = newBuilding.GetComponentInChildren<SpriteRenderer>();
            if (newRenderer != null && _upgradeVisualColor != Color.white)
            {
                newRenderer.color = _upgradeVisualColor;
            }

            // 5. Cập nhật lại ô lưới trong GridSystem để trỏ sang công trình mới (giữ nguyên vùng bo kín BFS)
            if (_gridSystem != null)
            {
                _gridSystem.UnregisterCell(_cellPosition);
                _gridSystem.RegisterCell(new GridCellData
                {
                    CellPosition = _cellPosition,
                    BuildingObject = newBuilding.gameObject,
                    BuildingId = _nextTierBuildingId,
                    CountsForEnclosure = true,
                    BlocksMovement = true
                });
            }

            // 6. Xóa công trình bậc cũ khỏi Scene
            Destroy(gameObject);

            return newBuilding;
        }
    }
}