using UnityEngine;
using SurvivalGame.Core;

namespace SurvivalGame.Gameplay.Enemies
{
    /// <summary>
    /// Bia tập bắn giả lập (150 HP bằng 1 Zombie tiêu chuẩn) cài đặt IDamageable và IAuraDebuffable.
    /// </summary>
    public class DummyEnemy : MonoBehaviour, IDamageable, IAuraDebuffable
    {
        [Header("Chỉ số giả lập (150 HP = 1 Zombie tiêu chuẩn)")]
        [SerializeField] private float _maxHp = 150f;
        [SerializeField] private float _currentHp;

        [Header("Trạng thái Debuff từ Aura Tower (Theo dõi trong Inspector)")]
        [SerializeField] private float _speedMultiplier = 1f;  // 1.0 = bình thường; 0.7 = bị làm chậm 30%
        [SerializeField] private float _powerMultiplier = 1f;  // 1.0 = bình thường; 0.7 = bị giảm công 30%

        [Header("Phản hồi trúng đòn")]
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Color _hitFlashColor = Color.red;

        private Color _originalColor = Color.white;
        private float _flashTimer;
        private float _speedDebuffTimer;
        private float _powerDebuffTimer;

        public float CurrentHP => _currentHp;
        public float MaxHP => _maxHp;
        public float SpeedMultiplier => _speedMultiplier;
        public float PowerMultiplier => _powerMultiplier;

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
                    _spriteRenderer.color = _originalColor;
            }

            // Tự khôi phục tốc độ khi rời khỏi tầm Speed Down Tower
            if (_speedDebuffTimer > 0f)
            {
                _speedDebuffTimer -= Time.deltaTime;
                if (_speedDebuffTimer <= 0f)
                {
                    _speedMultiplier = 1f;
                    Debug.Log($"[DummyEnemy] {name} đã hết hiệu ứng làm chậm (Speed = 100%)");
                }
            }

            // Tự khôi phục sát thương khi rời khỏi tầm Power Down Tower
            if (_powerDebuffTimer > 0f)
            {
                _powerDebuffTimer -= Time.deltaTime;
                if (_powerDebuffTimer <= 0f)
                {
                    _powerMultiplier = 1f;
                    Debug.Log($"[DummyEnemy] {name} đã hết hiệu ứng giảm công (Power = 100%)");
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

        public void ApplySpeedDebuff(float slowPercent, float duration)
        {
            float targetMult = Mathf.Clamp01(1f - slowPercent);
            bool wasNormal = _speedDebuffTimer <= 0f;

            _speedMultiplier = Mathf.Min(_speedMultiplier, targetMult);
            _speedDebuffTimer = Mathf.Max(_speedDebuffTimer, duration);

            if (wasNormal)
                Debug.Log($"[DummyEnemy] {name} bị Speed Down Tower làm chậm -> Tốc độ còn {_speedMultiplier * 100f:F0}%!");
        }

        public void ApplyPowerDebuff(float weakenPercent, float duration)
        {
            float targetMult = Mathf.Clamp01(1f - weakenPercent);
            bool wasNormal = _powerDebuffTimer <= 0f;

            _powerMultiplier = Mathf.Min(_powerMultiplier, targetMult);
            _powerDebuffTimer = Mathf.Max(_powerDebuffTimer, duration);

            if (wasNormal)
                Debug.Log($"[DummyEnemy] {name} bị Power Down Tower làm yếu -> Sát thương còn {_powerMultiplier * 100f:F0}%!");
        }
    }
}