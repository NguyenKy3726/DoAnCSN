using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;

namespace SurvivalGame.Gameplay
{
    /// <summary>
    /// Thanh máu nhỏ tại chỗ (World-Space, 0 GC, không phụ thuộc UI/Canvas — Strict MVP):
    /// - Nằm ngay phía trên đầu thực thể bị mất HP (Công trình có máu, Động vật, Zombie; KHÔNG gắn cho ResourceNode).
    /// - Hiện trong entityHpBarVisibleSeconds (4 giây) mỗi khi bị tấn công; đầy 100% hoặc chết thì ẩn ngay.
    /// - Dùng chung nhân dựng thanh ngang WorldBarRenderer2D.
    /// </summary>
    public class WorldHealthBar2D : MonoBehaviour
    {
        [Header("Cấu hình kích thước & vị trí trên đầu thực thể")]
        [SerializeField] private Vector3 _headOffset = new Vector3(0f, 0.62f, 0f);
        [SerializeField] private Vector2 _barInnerSize = new Vector2(0.72f, 0.09f);
        [SerializeField] private float _borderPadding = 0.04f;

        [Header("Bảng màu theo tỷ lệ % HP")]
        [SerializeField] private Color _highHpColor = new Color(0.24f, 0.92f, 0.36f, 0.95f);
        [SerializeField] private Color _midHpColor = new Color(0.98f, 0.80f, 0.18f, 0.95f);
        [SerializeField] private Color _lowHpColor = new Color(0.96f, 0.24f, 0.22f, 0.95f);

        [Header("Tham chiếu nội bộ (Tự dựng nếu để trống)")]
        [SerializeField] private Transform _barRoot;
        [SerializeField] private SpriteRenderer _bgRenderer;
        [SerializeField] private SpriteRenderer _trackRenderer;
        [SerializeField] private SpriteRenderer _fillRenderer;

        private float _hideTimer;
        private float _currentRatio = 1f;
        private bool _isBarBuilt;

        public bool IsVisible => _barRoot != null && _barRoot.gameObject.activeSelf;

        public static void ShowOnHit(
            Transform owner,
            float currentHp,
            float maxHp,
            WorldConfigSO worldConfig,
            float yOffset = 0.62f,
            float barWidth = 0.72f)
        {
            if (owner == null || maxHp <= 0f) return;

            if (currentHp <= 0f || currentHp >= maxHp - 0.001f)
            {
                HideIfPresent(owner);
                return;
            }

            if (!owner.TryGetComponent(out WorldHealthBar2D bar))
            {
                bar = owner.gameObject.AddComponent<WorldHealthBar2D>();
                bar._headOffset = new Vector3(0f, yOffset, 0f);
                bar._barInnerSize = new Vector2(barWidth, 0.09f);
            }

            float duration = worldConfig != null ? Mathf.Max(0.5f, worldConfig.entityHpBarVisibleSeconds) : 4f;
            bar.ShowForDuration(currentHp / maxHp, duration);
        }

        public static void RefreshIfVisible(Transform owner, float currentHp, float maxHp)
        {
            if (owner == null) return;
            if (!owner.TryGetComponent(out WorldHealthBar2D bar) || !bar.IsVisible) return;

            if (maxHp <= 0f || currentHp <= 0f || currentHp >= maxHp - 0.001f)
            {
                bar.HideImmediate();
                return;
            }

            bar.ApplyRatioVisual(currentHp / maxHp);
        }

        public static void HideIfPresent(Transform owner)
        {
            if (owner != null && owner.TryGetComponent(out WorldHealthBar2D bar))
                bar.HideImmediate();
        }

        private void Awake()
        {
            EnsureBarVisualsBuilt();
            HideImmediate();
        }

        private void OnDisable()
        {
            _hideTimer = 0f;
            if (_barRoot != null && _barRoot.gameObject.activeSelf)
                _barRoot.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (_hideTimer <= 0f) return;

            _hideTimer -= Time.deltaTime;
            if (_hideTimer <= 0f)
            {
                HideImmediate();
                return;
            }

            WorldBarRenderer2D.SyncUprightWorldPose(transform, _barRoot, _headOffset);
        }

        public void ConfigureLayout(float yOffset, float width)
        {
            _headOffset = new Vector3(0f, yOffset, 0f);
            _barInnerSize = new Vector2(Mathf.Max(0.25f, width), 0.09f);
            EnsureBarVisualsBuilt();
            HideImmediate();
        }

        public void ShowForDuration(float normalizedHp, float durationSeconds)
        {
            EnsureBarVisualsBuilt();
            if (_barRoot == null) return;

            _hideTimer = Mathf.Max(0.2f, durationSeconds);
            if (!_barRoot.gameObject.activeSelf)
                _barRoot.gameObject.SetActive(true);

            WorldBarRenderer2D.SyncUprightWorldPose(transform, _barRoot, _headOffset);
            ApplyRatioVisual(normalizedHp);
        }

        public void HideImmediate()
        {
            _hideTimer = 0f;
            if (_barRoot != null && _barRoot.gameObject.activeSelf)
                _barRoot.gameObject.SetActive(false);
        }

        private void ApplyRatioVisual(float ratio)
        {
            _currentRatio = Mathf.Clamp01(ratio);
            Color barColor = _currentRatio >= 0.5f
                ? Color.Lerp(_midHpColor, _highHpColor, (_currentRatio - 0.5f) * 2f)
                : Color.Lerp(_lowHpColor, _midHpColor, _currentRatio * 2f);

            WorldBarRenderer2D.ApplyFillLayout(
                _bgRenderer,
                _trackRenderer,
                _fillRenderer,
                _barInnerSize,
                _borderPadding,
                _currentRatio,
                barColor);
        }

        private void EnsureBarVisualsBuilt()
        {
            if (_isBarBuilt && _barRoot != null && _fillRenderer != null)
                return;

            ResolveOwnerSorting(out int sortingLayerId, out int baseOrder);
            WorldBarRenderer2D.EnsureBarHierarchy(
                transform,
                "WorldHpBarRoot",
                "HpBg",
                "HpTrack",
                "HpFill",
                new Color(0.07f, 0.06f, 0.05f, 0.90f),
                new Color(0.22f, 0.18f, 0.18f, 0.88f),
                _highHpColor,
                sortingLayerId,
                baseOrder,
                ref _barRoot,
                ref _bgRenderer,
                ref _trackRenderer,
                ref _fillRenderer);

            _isBarBuilt = true;
        }

        private void ResolveOwnerSorting(out int sortingLayerId, out int baseOrder)
        {
            if (!TryGetComponent(out SpriteRenderer ownerSr))
                ownerSr = GetComponentInChildren<SpriteRenderer>();

            if (ownerSr != null && (_barRoot == null || !ownerSr.transform.IsChildOf(_barRoot)))
            {
                sortingLayerId = ownerSr.sortingLayerID;
                baseOrder = ownerSr.sortingOrder + 30;
                return;
            }

            int entitiesId = SortingLayer.NameToID("Entities");
            sortingLayerId = SortingLayer.IsValid(entitiesId) ? entitiesId : 0;
            baseOrder = 45;
        }
    }
}
