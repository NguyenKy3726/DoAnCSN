using UnityEngine;

namespace SurvivalGame.Gameplay.Player
{
    /// <summary>
    /// Hiển thị dấu màu đỏ dưới chân mục tiêu đơn đang được PlayerTargetSelector khóa
    /// (áp dụng chung cho Công trình, Zombie, Tài nguyên và Thú).
    /// </summary>
    public class TargetHighlightVisual : MonoBehaviour
    {
        [Header("Tham chiếu")]
        [SerializeField] private PlayerTargetSelector _targetSelector;
        [SerializeField] private SpriteRenderer _highlightRenderer;
        [SerializeField] private float _sizePadding = 1.15f;

        private Collider2D _trackedCollider;

        private void Awake()
        {
            if (_highlightRenderer == null)
                _highlightRenderer = GetComponent<SpriteRenderer>();

            if (_highlightRenderer != null)
                _highlightRenderer.enabled = false;
        }

        private void OnEnable()
        {
            if (_targetSelector != null)
                _targetSelector.OnTargetChanged += HandleTargetChanged;
        }

        private void OnDisable()
        {
            if (_targetSelector != null)
                _targetSelector.OnTargetChanged -= HandleTargetChanged;
        }

        private void LateUpdate()
        {
            // Bám theo nếu mục tiêu đang di chuyển (Zombie, Thú) hoặc tự ẩn nếu mục tiêu vừa chết/bị phá
            if (_trackedCollider == null || !_trackedCollider.gameObject.activeInHierarchy)
            {
                if (_highlightRenderer != null && _highlightRenderer.enabled)
                    _highlightRenderer.enabled = false;
                return;
            }

            UpdateTransformFromCollider(_trackedCollider);
        }

        private void HandleTargetChanged(GameObject targetObj, Collider2D targetCollider)
        {
            _trackedCollider = targetCollider;

            if (_highlightRenderer == null) return;

            if (targetObj == null || targetCollider == null)
            {
                _highlightRenderer.enabled = false;
                return;
            }

            UpdateTransformFromCollider(targetCollider);
            _highlightRenderer.enabled = true;
        }

        private void UpdateTransformFromCollider(Collider2D col)
        {
            Bounds bounds = col.bounds;
            transform.position = new Vector3(bounds.center.x, bounds.center.y, 0f);
            transform.localScale = new Vector3(
                bounds.size.x * _sizePadding,
                bounds.size.y * _sizePadding,
                1f);
        }
    }
}