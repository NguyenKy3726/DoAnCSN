using UnityEngine;
using SurvivalGame.Core;

namespace SurvivalGame.Gameplay.Enemies
{
    /// <summary>
    /// Bia tập bắn giả lập (150 HP bằng 1 Zombie chuẩn) cài đặt IDamageable.
    /// Dùng để kiểm thử toàn bộ hệ thống Tháp phòng thủ ở Bước 8 trước khi làm AI Zombie ở Bước 9.
    /// </summary>
    public class DummyEnemy : MonoBehaviour, IDamageable
    {
        [Header("Chỉ số giả lập (150 HP = 1 Zombie tiêu chuẩn)")]
        [SerializeField] private float _maxHp = 150f;
        [SerializeField] private float _currentHp;

        [Header("Phản hồi trúng đòn")]
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Color _hitFlashColor = Color.red; // Chớp đỏ 0.12s mỗi khi trúng đạn

        private Color _originalColor = Color.white;
        private float _flashTimer;

        public float CurrentHP => _currentHp;
        public float MaxHP => _maxHp;

        private void Awake()
        {
            _currentHp = _maxHp;

            if (_spriteRenderer == null)
                _spriteRenderer = GetComponent<SpriteRenderer>();

            if (_spriteRenderer != null)
                _originalColor = _spriteRenderer.color;
        }

        private void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f && _spriteRenderer != null)
                {
                    _spriteRenderer.color = _originalColor;
                }
            }
        }

        public void TakeDamage(DamageInfo info)
        {
            if (_currentHp <= 0f) return;

            _currentHp = Mathf.Max(0f, _currentHp - info.Amount);
            Debug.Log($"[DummyEnemy] {name} trúng {info.Amount} sát thương -> HP còn: {_currentHp}/{_maxHp}");

            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = _hitFlashColor;
                _flashTimer = 0.12f;
            }

            if (_currentHp <= 0f)
            {
                Debug.Log($"[DummyEnemy] {name} đã bị tiêu diệt!");
                Destroy(gameObject);
            }
        }
    }
}