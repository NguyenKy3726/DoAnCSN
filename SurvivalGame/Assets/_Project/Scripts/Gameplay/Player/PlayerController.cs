using UnityEngine;
using UnityEngine.InputSystem;
using SurvivalGame.Data;

namespace SurvivalGame.Gameplay.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Dữ liệu & Tham chiếu")]
        [SerializeField] private EntityStatsSO _stats;
        [SerializeField] private Transform _visualRoot;
        [SerializeField] private Camera _mainCamera;

        [Header("Trạng thái Runtime (Chỉ đọc)")]
        [SerializeField] private float _stunTimer;

        private Rigidbody2D _rb;
        private Vector2 _moveInput;
        private bool _isMovementLocked;

        // Hướng mặt hiện tại của nhân vật (được cập nhật theo vị trí chuột)
        public Vector2 FacingDirection { get; private set; } = Vector2.up;
        public bool IsStunned => _stunTimer > 0f;
        public float RemainingStunTime => Mathf.Max(0f, _stunTimer);
        public bool IsMovementLocked => _isMovementLocked;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            if (_mainCamera == null) _mainCamera = Camera.main;
        }

        private void Update()
        {
            if (_stunTimer > 0f)
            {
                _stunTimer = Mathf.Max(0f, _stunTimer - Time.deltaTime);
            }

            if (IsStunned || _isMovementLocked)
            {
                _moveInput = Vector2.zero;
                return;
            }

            ReadMoveInput();
            RotateVisualTowardMouse();
        }

        private void FixedUpdate()
        {
            if (IsStunned || _isMovementLocked)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            // Bấm là chạy, nhả là dừng ngay (không đà trượt)
            float speed = _stats != null ? _stats.moveSpeed : 4f;
            _rb.linearVelocity = _moveInput.normalized * speed;
        }

        /// <summary>
        /// Khóa/mở di chuyển và xoay chuột tạm thời (VD: khi đang vào Nhà vệ sinh 1s).
        /// </summary>
        public void SetMovementLocked(bool locked)
        {
            _isMovementLocked = locked;
            if (_isMovementLocked)
            {
                _moveInput = Vector2.zero;
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
            }
        }

        /// <summary>
        /// Gây choáng nhân vật trong số giây chỉ định (VD: ăn đồ sống / uống nước bẩn).
        /// </summary>
        public void ApplyStun(float durationSeconds)
        {
            if (durationSeconds <= 0f) return;

            _stunTimer = Mathf.Max(_stunTimer, durationSeconds);
            _moveInput = Vector2.zero;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;

            Debug.Log($"[Player] Bị CHOÁNG trong {_stunTimer:F1} giây!");
        }

        private void ReadMoveInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            float x = 0f;
            float y = 0f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;

            _moveInput = new Vector2(x, y);
        }

        private void RotateVisualTowardMouse()
        {
            if (_visualRoot == null || _mainCamera == null || Mouse.current == null) return;

            Vector2 mouseScreen = Mouse.current.position.ReadValue();
            Vector3 mouseWorld = _mainCamera.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, -_mainCamera.transform.position.z));
            Vector2 dir = (Vector2)mouseWorld - (Vector2)transform.position;

            if (dir.sqrMagnitude > 0.001f)
            {
                FacingDirection = dir.normalized;
                // Trừ 90 độ vì 2 bàn tay đang hướng lên trục +Y
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                _visualRoot.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

    }
}