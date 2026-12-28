using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;

namespace SurvivalGame.Gameplay.Player
{
    /// <summary>
    /// Bộ chọn đơn mục tiêu thống nhất cho toàn bộ thế giới:
    /// Quét cả Công trình, Zombie, Tài nguyên và Thú trong phạm vi 1m & góc nhìn đọc từ WorldConfigSO.
    /// Hỗ trợ giữ chuột phải lặp tương tác cho công trình cho phép (VD: nướng thịt tại Lửa trại).
    /// </summary>
    public class PlayerTargetSelector : MonoBehaviour
    {
        [Header("Cấu hình & Tham chiếu")]
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private PlayerController _playerController;
        [SerializeField] private LayerMask _targetableLayerMask = ~0;

        private bool _isSelectionEnabled = true;
        private bool _isHoldingRepeatInteract;
        private float _nextHoldInteractTime;

        public GameObject CurrentTargetObject { get; private set; }
        public Collider2D CurrentTargetCollider { get; private set; }
        public IDamageable CurrentDamageable { get; private set; }
        public IInteractable CurrentInteractable { get; private set; }
        public IRepairable CurrentRepairable { get; private set; }
        public IDismantlable CurrentDismantlable { get; private set; }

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
                _isHoldingRepeatInteract = false;
                ClearTarget();
                return;
            }

            UpdateSingleTargetSelection();
            HandleRightClickInteract();
        }

        public void SetSelectionEnabled(bool isEnabled)
        {
            _isSelectionEnabled = isEnabled;
            if (!isEnabled)
            {
                _isHoldingRepeatInteract = false;
                ClearTarget();
            }
        }

        private void UpdateSingleTargetSelection()
        {
            float range = _worldConfig != null ? _worldConfig.interactionRange : 1f;
            float coneAngle = _worldConfig != null ? _worldConfig.interactionConeAngle : 100f;
            float minDot = Mathf.Cos((coneAngle * 0.5f) * Mathf.Deg2Rad);

            Vector2 playerPos = transform.position;
            Vector2 facingDir = _playerController != null ? _playerController.FacingDirection : Vector2.up;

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

                IDamageable damageable = FindInterface<IDamageable>(col);
                IInteractable interactable = FindInterface<IInteractable>(col);

                if (damageable == null && interactable == null) continue;
                if (damageable != null && damageable.CurrentHP <= 0f && interactable == null) continue;

                Vector2 closestPoint = col.ClosestPoint(playerPos);
                float distToEdge = Vector2.Distance(playerPos, closestPoint);
                if (distToEdge > range) continue;

                Vector2 dirToTarget = ((Vector2)col.bounds.center - playerPos).normalized;
                float dot = Vector2.Dot(facingDir, dirToTarget);
                if (dot < minDot) continue;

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
            if (mouse == null) return;

            if (!mouse.rightButton.isPressed)
            {
                _isHoldingRepeatInteract = false;
                return;
            }

            if (Time.timeScale <= 0f ||
                (_playerController != null && _playerController.IsMovementLocked) ||
                InteractionUIEvents.IsAnyModalOpen ||
                InteractionUIEvents.LastModalClosedFrame == Time.frameCount ||
                (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            {
                _isHoldingRepeatInteract = false;
                return;
            }

            if (CurrentInteractable == null)
            {
                _isHoldingRepeatInteract = false;
                return;
            }

            float speedMult = _playerController != null ? Mathf.Max(0.15f, _playerController.ActionSpeedMultiplier) : 1f;
            float baseRepeat = _worldConfig != null ? _worldConfig.holdInteractRepeatInterval : 0.35f;
            float repeatInterval = baseRepeat / speedMult;

            if (mouse.rightButton.wasPressedThisFrame)
            {
                bool allowHold = CurrentInteractable is BaseBuilding b && b.CanHoldRepeatInteract(gameObject);
                CurrentInteractable.Interact(gameObject);

                _isHoldingRepeatInteract = allowHold;
                _nextHoldInteractTime = Time.time + repeatInterval;
                return;
            }

            if (_isHoldingRepeatInteract && Time.time >= _nextHoldInteractTime)
            {
                if (CurrentInteractable is BaseBuilding b && b.CanHoldRepeatInteract(gameObject))
                {
                    CurrentInteractable.Interact(gameObject);
                    _nextHoldInteractTime = Time.time + repeatInterval;
                }
                else
                {
                    _isHoldingRepeatInteract = false;
                }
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
                _isHoldingRepeatInteract = false;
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