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
        [SerializeField] protected BuildingDataSO _data;
        [SerializeField] protected WorldConfigSO _worldConfig;

        [Header("Trạng thái Runtime (Chỉ để theo dõi trong Inspector)")]
        [SerializeField] protected float _currentHp;
        [SerializeField] protected float _maxHp;

        private Vector2Int _cellPosition;
        private GridSystem _gridSystem;
        private float _dismantleProgress;
        private int _hammerHitsCount;
        private float _lastDismantleHitTime;
        private bool _isInitialized;

        public BuildingDataSO Data => _data;
        public WorldConfigSO WorldConfig => _worldConfig;
        public Vector2Int CellPosition => _cellPosition;
        public float CurrentHP => _currentHp;
        public float MaxHP => _maxHp;
        public bool HasHealth => _data == null || _data.hasHealth;
        public virtual bool CanUpgrade => _data != null && _data.nextUpgrade != null && _data.nextUpgrade.prefab != null;

        public event Action<BaseBuilding, float, float> OnHealthChanged;
        public event Action<BaseBuilding, float> OnDismantled;
        public event Action<BaseBuilding> OnDestroyed;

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

            _maxHp = _data != null ? Mathf.Max(1f, _data.maxHP) : 100f;
            _currentHp = HasHealth ? Mathf.Clamp(_maxHp * hpRatio, 1f, _maxHp) : _maxHp;

            _dismantleProgress = 0f;
            _hammerHitsCount = 0;
            _isInitialized = true;

            OnHealthChanged?.Invoke(this, _currentHp, _maxHp);
        }

        protected virtual void Start()
        {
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

            if ((_dismantleProgress > 0f || _hammerHitsCount > 0) &&
                Time.time - _lastDismantleHitTime >= resetDelay)
            {
                _dismantleProgress = 0f;
                _hammerHitsCount = 0;
            }
        }

        public virtual void TakeDamage(DamageInfo info)
        {
            if (!HasHealth || _currentHp <= 0f) return;

            _currentHp = Mathf.Max(0f, _currentHp - info.Amount);
            OnHealthChanged?.Invoke(this, _currentHp, _maxHp);

            if (_currentHp > 0f)
                WorldHealthBar2D.ShowOnHit(transform, _currentHp, _maxHp, _worldConfig, yOffset: 0.60f, barWidth: 0.74f);
            else
                WorldHealthBar2D.HideIfPresent(transform);

            Debug.Log($"[BaseBuilding] {name} nhận {info.Amount} sát thương -> HP còn: {_currentHp}/{_maxHp}");

            if (_currentHp <= 0f)
                HandleDestroyed();
        }

        public virtual void ApplyDismantleHit(float progressOrHits, bool isHammer)
        {
            _lastDismantleHitTime = Time.time;

            if (isHammer)
            {
                int hitsRequired = _data != null ? Mathf.Max(1, _data.hammerHitsRequired) : 4;
                _hammerHitsCount += Mathf.Max(1, Mathf.RoundToInt(progressOrHits));
                Debug.Log($"[BaseBuilding] Tháo dỡ bằng Búa: {_hammerHitsCount}/{hitsRequired} nhát");

                if (_hammerHitsCount >= hitsRequired)
                    HandleDismantled();
            }
            else
            {
                // Chuẩn FS-34 / D-14 / AC-095: Tích 40 điểm/nhát vào ngưỡng MaxHP (⌈MaxHP / 40⌉ nhát);
                // riêng công trình không có thanh máu dùng hammerHitsRequired * 40 (Torch = 1 nhát, Campfire = 4 nhát).
                float pointsPerHit = _worldConfig != null ? Mathf.Max(1f, _worldConfig.dismantlePointsPerHit) : 40f;
                float threshold = HasHealth
                    ? Mathf.Max(pointsPerHit, _maxHp)
                    : ((_data != null ? Mathf.Max(1, _data.hammerHitsRequired) : 4) * pointsPerHit);

                _dismantleProgress += progressOrHits;
                Debug.Log($"[BaseBuilding] Tháo dỡ thường: {_dismantleProgress:F0}/{threshold:F0} điểm");

                if (_dismantleProgress >= threshold)
                    HandleDismantled();
            }
        }

        public float GetHpRatio()
        {
            if (!HasHealth || _maxHp <= 0f) return 1f;
            return Mathf.Clamp01(_currentHp / _maxHp);
        }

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
            WorldHealthBar2D.RefreshIfVisible(transform, _currentHp, _maxHp);

            Debug.Log($"[BaseBuilding] Đã sửa {name} (+{healAmount:F1} HP) -> HP hiện tại: {_currentHp}/{_maxHp}");
        }

        public virtual void RepairFlat(float flatAmount)
        {
            if (!NeedsRepair() || flatAmount <= 0f) return;

            _currentHp = Mathf.Min(_maxHp, _currentHp + flatAmount);
            OnHealthChanged?.Invoke(this, _currentHp, _maxHp);
            WorldHealthBar2D.RefreshIfVisible(transform, _currentHp, _maxHp);
        }

        public virtual string GetPromptText()
        {
            if (_data == null) return string.Empty;

            if (CanUpgrade)
                return $"Chuột phải: Nâng cấp {_data.displayName} -> {_data.nextUpgrade.displayName}";

            return $"{_data.displayName} (Đã đạt cấp tối đa)";
        }

        public virtual void Interact(GameObject interactor)
        {
            InteractionUIEvents.RaiseUpgradePanelRequested(this, interactor);
        }

        /// <summary>
        /// Mặc định công trình chỉ tương tác 1 lần mỗi cú click (mở UI, đi Toilet...).
        /// Công trình nào hỗ trợ giữ chuột phải lặp thao tác (VD: Campfire nướng Thịt sống) sẽ override trả về true.
        /// </summary>
        public virtual bool CanHoldRepeatInteract(GameObject interactor) => false;

        public virtual BaseBuilding UpgradeInPlace()
        {
            if (!CanUpgrade)
            {
                Debug.LogWarning($"[BaseBuilding] {name} đã đạt bậc tối đa hoặc chưa gán nextUpgrade trong BuildingDataSO!");
                return null;
            }

            BuildingDataSO nextData = _data.nextUpgrade;

            Debug.Log($"[BaseBuilding] Nâng cấp {_data.buildingId} -> {nextData.buildingId} " +
                      $"(HP cũ: {_currentHp}/{_maxHp} -> Đầy HP mới: {nextData.maxHP}/{nextData.maxHP})");

            GameObject newObj = Instantiate(nextData.prefab, transform.position, transform.rotation, transform.parent);
            newObj.name = $"{nextData.buildingId}_{_cellPosition.x}_{_cellPosition.y}";

            if (newObj.TryGetComponent(out BaseBuilding newBuilding))
                newBuilding.Initialize(nextData, _cellPosition, _gridSystem, _worldConfig, hpRatio: 1f);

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

        protected virtual void HandleDismantled()
        {
            float savedHpRatio = GetHpRatio();
            Debug.Log($"[BaseBuilding] Đã tháo dỡ {name}! Tỷ lệ HP lưu lại: {savedHpRatio * 100f:F0}%");

            ReleaseGridCell();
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

        protected void ReleaseGridCell()
        {
            if (_gridSystem != null)
                _gridSystem.UnregisterCell(_cellPosition);
        }
    }
}