using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Data;

namespace SurvivalGame.Gameplay.Player
{
    /// <summary>
    /// Bộ chọn đơn mục tiêu thống nhất cho toàn bộ thế giới:
    /// Quét cả Công trình, Zombie, Tài nguyên và Thú (mọi đối tượng có IDamageable hoặc IInteractable)
    /// trong phạm vi 1m và góc nhìn đọc từ WorldConfigSO.
    /// </summary>
    public class PlayerTargetSelector : MonoBehaviour
    {
        [Header("Cấu hình & Tham chiếu")]
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private PlayerController _playerController;
        [SerializeField] private LayerMask _targetableLayerMask = ~0; // Quét tất cả Layer có mục tiêu (Default, Enemy, Buildings...)

        private bool _isSelectionEnabled = true;

        // Thông tin mục tiêu đơn hiện đang khóa (Script chiến đấu / khai thác đọc thẳng từ đây)
        public GameObject CurrentTargetObject { get; private set; }
        public Collider2D CurrentTargetCollider { get; private set; }
        public IDamageable CurrentDamageable { get; private set; }
        public IInteractable CurrentInteractable { get; private set; }
        public IRepairable CurrentRepairable { get; private set; }
        public IDismantlable CurrentDismantlable { get; private set; }

        // Phát sự kiện khi mục tiêu đơn thay đổi (hoặc về null khi đi xa / quay mặt đi)
        public event Action<GameObject, Collider2D> OnTargetChanged;

        private void Awake()
        {
            if (_playerController == null)
                _playerController = GetComponent<PlayerController>();
        }

        private void Update()
        {
            if (!_isSelectionEnabled)
            {
                ClearTarget();
                return;
            }

            UpdateSingleTargetSelection();
            HandleRightClickInteract();
        }

        /// <summary>
        /// Cho phép tạm tắt khóa mục tiêu (ví dụ khi đang mở chế độ đặt công trình Build Mode).
        /// </summary>
        public void SetSelectionEnabled(bool isEnabled)
        {
            _isSelectionEnabled = isEnabled;
            if (!isEnabled) ClearTarget();
        }

        private void UpdateSingleTargetSelection()
        {
            float range = _worldConfig != null ? _worldConfig.interactionRange : 1f;
            float coneAngle = _worldConfig != null ? _worldConfig.interactionConeAngle : 100f;
            float minDot = Mathf.Cos((coneAngle * 0.5f) * Mathf.Deg2Rad);

            Vector2 playerPos = transform.position;
            Vector2 facingDir = _playerController != null ? _playerController.FacingDirection : Vector2.up;

            // Quét rộng thêm 0.75m rồi lọc chính xác khoảng cách tới MÉP gần nhất của Collider (ClosestPoint)
            Collider2D[] hits = Physics2D.OverlapCircleAll(playerPos, range + 0.75f, _targetableLayerMask);

            GameObject bestObj = null;
            Collider2D bestCol = null;
            IDamageable bestDamageable = null;
            IInteractable bestInteractable = null;
            IRepairable bestRepairable = null;
            IDismantlable bestDismantlable = null;
            float bestScore = float.MinValue;

            foreach (Collider2D col in hits)
            {
                if (col == null || col.transform.root == transform.root) continue;

                // Kiểm tra đối tượng có thuộc nhóm mục tiêu hợp lệ không (Zombie/Tài nguyên/Thú/Công trình)
                IDamageable damageable = FindInterface<IDamageable>(col);
                IInteractable interactable = FindInterface<IInteractable>(col);

                // Bỏ qua vật thể trang trí không thể đánh cũng không thể tương tác
                if (damageable == null && interactable == null) continue;

                // Bỏ qua kẻ địch hoặc tài nguyên đã cạn máu chờ hủy
                if (damageable != null && damageable.CurrentHP <= 0f && interactable == null) continue;

                // 1. Đo khoảng cách từ nhân vật tới MÉP gần nhất của vật thể (chuẩn 1m)
                Vector2 closestPoint = col.ClosestPoint(playerPos);
                float distToEdge = Vector2.Distance(playerPos, closestPoint);
                if (distToEdge > range) continue;

                // 2. Kiểm tra hướng nhìn của nhân vật có đang hướng về vật thể không
                Vector2 dirToTarget = ((Vector2)col.bounds.center - playerPos).normalized;
                float dot = Vector2.Dot(facingDir, dirToTarget);
                if (dot < minDot) continue;

                // 3. Chọn duy nhất 1 mục tiêu thẳng hướng nhìn & gần nhất
                float score = (dot * 2f) - (distToEdge / Mathf.Max(0.01f, range));
                if (score > bestScore)
                {
                    bestScore = score;
                    bestCol = col;
                    bestDamageable = damageable;
                    bestInteractable = interactable;
                    bestRepairable = FindInterface<IRepairable>(col);
                    bestDismantlable = FindInterface<IDismantlable>(col);

                    Component ownerComp = (interactable as Component) ?? (damageable as Component);
                    bestObj = ownerComp != null ? ownerComp.gameObject : col.gameObject;
                }
            }

            ApplyTarget(bestObj, bestCol, bestDamageable, bestInteractable, bestRepairable, bestDismantlable);
        }

        private void HandleRightClickInteract()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.rightButton.wasPressedThisFrame) return;

            // Không tương tác thế giới nếu chuột đang click lên nút UI
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            // Chỉ gọi Interact nếu mục tiêu đang khóa có hỗ trợ tương tác Chuột phải
            if (CurrentInteractable != null)
            {
                CurrentInteractable.Interact(gameObject);
            }
        }

        private void ApplyTarget(
            GameObject targetObj,
            Collider2D targetCol,
            IDamageable damageable,
            IInteractable interactable,
            IRepairable repairable,
            IDismantlable dismantlable)
        {
            bool changed = CurrentTargetObject != targetObj || CurrentTargetCollider != targetCol;

            CurrentTargetObject = targetObj;
            CurrentTargetCollider = targetCol;
            CurrentDamageable = damageable;
            CurrentInteractable = interactable;
            CurrentRepairable = repairable;
            CurrentDismantlable = dismantlable;

            if (changed)
            {
                OnTargetChanged?.Invoke(CurrentTargetObject, CurrentTargetCollider);
            }
        }

        private void ClearTarget()
        {
            ApplyTarget(null, null, null, null, null, null);
        }

        private T FindInterface<T>(Collider2D col) where T : class
        {
            return col.GetComponent<T>()
                ?? col.GetComponentInParent<T>()
                ?? col.GetComponentInChildren<T>();
        }

        private void OnDrawGizmosSelected()
        {
            float range = _worldConfig != null ? _worldConfig.interactionRange : 1f;
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, range);
        }
    }
}