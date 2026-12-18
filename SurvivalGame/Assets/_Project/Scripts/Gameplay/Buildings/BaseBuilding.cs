using System;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Lớp nền (Base Class) cho mọi công trình đặt trên lưới 1x1.
    /// Đọc 100% thông số tĩnh từ BuildingDataSO và WorldConfigSO (Flyweight Pattern, không hardcode).
    /// </summary>
    public class BaseBuilding : MonoBehaviour, IDamageable, IDismantlable, IRepairable, IInteractable
    {
        [Header("Dữ liệu Flyweight (ScriptableObjects)")]
        [SerializeField] protected BuildingDataSO _data;        // Hồ sơ thông số riêng của công trình này
        [SerializeField] protected WorldConfigSO _worldConfig;  // Luật chung toàn thế giới (thời gian reset tháo dỡ...)

        [Header("Trạng thái Runtime (Chỉ để theo dõi trong Inspector)")]
        [SerializeField] protected float _currentHp;            // Máu hiện tại
        [SerializeField] protected float _maxHp;                // Máu tối đa (đọc từ _data.maxHP)

        // Trạng thái nội bộ
        private Vector2Int _cellPosition;      // Tọa độ ô lưới đang đứng
        private GridSystem _gridSystem;        // Tham chiếu GridSystem để tự gỡ ô khi bị phá/tháo dỡ
        private float _dismantleProgress;      // Điểm tháo dỡ đã tích lũy
        private int _hammerHitsCount;          // Số nhát búa đã đập
        private float _lastDismantleHitTime;   // Thời điểm đập tháo dỡ gần nhất
        private bool _isInitialized;           // Tránh gọi Initialize bị ghi đè 2 lần

        // Thuộc tính công khai đọc thẳng từ dữ liệu SO
        public BuildingDataSO Data => _data;
        public WorldConfigSO WorldConfig => _worldConfig;
        public Vector2Int CellPosition => _cellPosition;
        public float CurrentHP => _currentHp;
        public float MaxHP => _maxHp;
        public bool HasHealth => _data == null || _data.hasHealth;
        public virtual bool CanUpgrade => _data != null && _data.nextUpgrade != null && _data.nextUpgrade.prefab != null;

        // Sự kiện Observer (MVP: tách hoàn toàn Logic khỏi UI)
        public event Action<BaseBuilding, float, float> OnHealthChanged;
        public event Action<BaseBuilding, float> OnDismantled;
        public event Action<BaseBuilding> OnDestroyed;

        /// <summary>
        /// Hàm khởi tạo chuẩn được gọi bởi BuildingFactory hoặc UpgradeInPlace.
        /// </summary>
        public virtual void Initialize(
            BuildingDataSO data,
            Vector2Int cellPos,
            GridSystem gridSystem,
            WorldConfigSO worldConfig,
            float hpRatio = 1f)
        {
            _data = data;
            _cellPosition = cellPos;
            _gridSystem = gridSystem;
            if (worldConfig != null) _worldConfig = worldConfig;

            // Đọc Max HP hoàn toàn từ file BuildingDataSO
            _maxHp = _data != null ? Mathf.Max(1f, _data.maxHP) : 100f;
            _currentHp = HasHealth ? Mathf.Clamp(_maxHp * hpRatio, 1f, _maxHp) : _maxHp;

            _dismantleProgress = 0f;
            _hammerHitsCount = 0;
            _isInitialized = true;

            OnHealthChanged?.Invoke(this, _currentHp, _maxHp);
        }

        protected virtual void Start()
        {
            // Hỗ trợ kéo thả trực tiếp Prefab vào Scene để test mà không qua Factory
            if (!_isInitialized && _data != null)
            {
                _maxHp = Mathf.Max(1f, _data.maxHP);
                _currentHp = _maxHp;
                _isInitialized = true;
                OnHealthChanged?.Invoke(this, _currentHp, _maxHp);
            }
        }

        protected virtual void Update()
        {
            float resetDelay = _worldConfig != null ? _worldConfig.dismantleResetSeconds : 5f;

            // Tự động reset tiến trình tháo dỡ nếu ngừng đập quá số giây quy định trong WorldConfigSO
            if ((_dismantleProgress > 0f || _hammerHitsCount > 0) &&
                Time.time - _lastDismantleHitTime >= resetDelay)
            {
                _dismantleProgress = 0f;
                _hammerHitsCount = 0;
            }
        }

        // ==================== 1. IDamageable (Nhận sát thương) ====================

        public virtual void TakeDamage(DamageInfo info)
        {
            if (!HasHealth || _currentHp <= 0f) return;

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
            _lastDismantleHitTime = Time.time;

            if (isHammer)
            {
                int hitsRequired = _data != null ? Mathf.Max(1, _data.hammerHitsRequired) : 4;
                _hammerHitsCount += Mathf.Max(1, Mathf.RoundToInt(progressOrHits));
                Debug.Log($"[BaseBuilding] Tháo dỡ bằng Búa: {_hammerHitsCount}/{hitsRequired} nhát");

                if (_hammerHitsCount >= hitsRequired)
                {
                    HandleDismantled();
                }
            }
            else
            {
                float threshold = _worldConfig != null ? _worldConfig.dismantleThreshold : 100f;
                _dismantleProgress += progressOrHits;
                Debug.Log($"[BaseBuilding] Tháo dỡ thường: {_dismantleProgress}/{threshold} điểm");

                if (_dismantleProgress >= threshold)
                {
                    HandleDismantled();
                }
            }
        }

        public float GetHpRatio()
        {
            if (!HasHealth || _maxHp <= 0f) return 1f;
            return Mathf.Clamp01(_currentHp / _maxHp);
        }

        // ==================== 3. IRepairable (Sửa chữa) ====================

        public virtual bool NeedsRepair()
        {
            return HasHealth && _currentHp < _maxHp;
        }

        public virtual void RepairByPercent(float percent)
        {
            if (!NeedsRepair() || percent <= 0f) return;

            float healAmount = _maxHp * percent;
            _currentHp = Mathf.Min(_maxHp, _currentHp + healAmount);
            OnHealthChanged?.Invoke(this, _currentHp, _maxHp);

            Debug.Log($"[BaseBuilding] Đã sửa {name} (+{healAmount:F1} HP) -> HP hiện tại: {_currentHp}/{_maxHp}");
        }

        // ==================== 4. IInteractable (Tương tác đơn mục tiêu bằng Chuột phải) ====================

        public virtual string GetPromptText()
        {
            if (_data == null) return string.Empty;

            if (CanUpgrade)
                return $"Chuột phải: Nâng cấp {_data.displayName} -> {_data.nextUpgrade.displayName}";

            return $"{_data.displayName} (Đã đạt cấp tối đa)";
        }

        public virtual void Interact(GameObject interactor)
        {
            // Mặc định phát sự kiện mở bảng phụ Nâng cấp (Tường, Tháp, Bẫy...).
            // Công trình đặc biệt (Nhà vệ sinh, Máy lọc nước...) chỉ cần override lại hàm này.
            InteractionUIEvents.RaiseUpgradePanelRequested(this, interactor);
        }

        // ==================== 5. Nâng cấp tại chỗ (Đọc chuỗi nâng cấp từ _data.nextUpgrade) ====================

        /// <summary>
        /// Nâng cấp công trình lên bậc tiếp theo định nghĩa trong _data.nextUpgrade và hồi đầy 100% HP.
        /// </summary>
        public virtual BaseBuilding UpgradeInPlace()
        {
            if (!CanUpgrade)
            {
                Debug.LogWarning($"[BaseBuilding] {name} đã đạt bậc tối đa hoặc chưa gán nextUpgrade trong BuildingDataSO!");
                return null;
            }

            BuildingDataSO nextData = _data.nextUpgrade; // Lấy thẳng tờ hồ sơ bậc kế tiếp

            Debug.Log($"[BaseBuilding] Nâng cấp {_data.buildingId} -> {nextData.buildingId} " +
                      $"(HP cũ: {_currentHp}/{_maxHp} -> Đầy HP mới: {nextData.maxHP}/{nextData.maxHP})");

            // Sinh Prefab của bậc mới lấy trực tiếp từ nextData.prefab
            GameObject newObj = Instantiate(nextData.prefab, transform.position, transform.rotation, transform.parent);
            newObj.name = $"{nextData.buildingId}_{_cellPosition.x}_{_cellPosition.y}";

            BaseBuilding newBuilding = newObj.GetComponent<BaseBuilding>();
            if (newBuilding != null)
            {
                // Truyền đầy đủ SO mới và hồi đầy 100% máu (hpRatio: 1f)
                newBuilding.Initialize(nextData, _cellPosition, _gridSystem, _worldConfig, hpRatio: 1f);
            }

            // Cập nhật lại đăng ký trong GridSystem theo đúng dữ liệu của bậc mới
            if (_gridSystem != null)
            {
                _gridSystem.UnregisterCell(_cellPosition);
                _gridSystem.RegisterCell(new GridCellData
                {
                    CellPosition = _cellPosition,
                    BuildingObject = newObj,
                    BuildingId = nextData.buildingId,
                    CountsForEnclosure = nextData.countsAsBoundary,
                    BlocksMovement = !nextData.zombiePassThrough
                });
            }
            AudioEvents.RaiseSfx(SfxType.BuildingUpgrade);
            Destroy(gameObject);
            return newBuilding;
        }

        // ==================== Dọn dẹp khi bị phá / tháo dỡ ====================

        protected virtual void HandleDismantled()
        {
            float savedHpRatio = GetHpRatio();
            Debug.Log($"[BaseBuilding] Đã tháo dỡ {name}! Tỷ lệ HP lưu lại: {savedHpRatio * 100f:F0}%");

            ReleaseGridCell();
            // Phát đồng thời cả event nội bộ và kênh GameEvents tĩnh trước khi Destroy
            GameEvents.RaiseBuildingDismantled(this, savedHpRatio);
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

        private void ReleaseGridCell()
        {
            if (_gridSystem != null)
            {
                _gridSystem.UnregisterCell(_cellPosition);
            }
        }
    }
}