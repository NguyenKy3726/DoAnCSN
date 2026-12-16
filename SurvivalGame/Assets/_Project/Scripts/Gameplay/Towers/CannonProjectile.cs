using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;

namespace SurvivalGame.Gameplay.Towers
{
    /// <summary>
    /// Đạn Pháo AoE bay theo quỹ đạo vòng cung parabol.
    /// Chạm đích sẽ nổ sát thương lan trong bán kính aoeRadius rồi tự trả về ObjectPoolManager.
    /// </summary>
    public class CannonProjectile : MonoBehaviour
    {
        private string _poolKey;
        private Vector3 _startPos;
        private Vector3 _targetPos;
        private float _damage;
        private float _aoeRadius;
        private LayerMask _enemyLayerMask;
        private float _flightDuration;
        private float _arcHeight;
        private float _elapsed;
        private Vector3 _baseScale;
        private bool _isFlying;

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        /// <summary>
        /// Khởi chạy viên đạn vừa lấy từ ObjectPoolManager với thông số đọc từ BuildingDataSO.
        /// </summary>
        public void Launch(
            string poolKey,
            Vector3 startPos,
            Vector3 targetPos,
            float damage,
            float aoeRadius,
            LayerMask enemyLayerMask,
            float flightDuration,
            float arcHeight)
        {
            _poolKey = poolKey;
            _startPos = startPos;
            _targetPos = targetPos;
            _damage = damage;
            _aoeRadius = aoeRadius;
            _enemyLayerMask = enemyLayerMask;
            _flightDuration = Mathf.Max(0.1f, flightDuration);
            _arcHeight = arcHeight;

            _elapsed = 0f;
            _isFlying = true;
            transform.position = _startPos;
            transform.localScale = _baseScale;
        }

        private void Update()
        {
            if (!_isFlying) return;

            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _flightDuration);

            // Công thức parabol 4*t*(1-t): bằng 0 ở đầu & cuối, đạt đỉnh 1.0 tại giữa đường bay
            float parabola = 4f * t * (1f - t);

            Vector3 currentPos = Vector3.Lerp(_startPos, _targetPos, t);
            currentPos.y += parabola * _arcHeight;
            transform.position = currentPos;

            // Phóng to nhẹ khi đạn lên cao để tạo cảm giác chiều sâu Top-Down
            transform.localScale = _baseScale * (1f + parabola * 0.4f);

            if (t >= 1f)
            {
                Explode();
            }
        }

        /// <summary>
        /// Phát nổ tại điểm rơi: quét toàn bộ kẻ địch trong bán kính _aoeRadius và gây sát thương lan.
        /// </summary>
        private void Explode()
        {
            _isFlying = false;
            transform.localScale = _baseScale;

            Collider2D[] hits = Physics2D.OverlapCircleAll(_targetPos, _aoeRadius, _enemyLayerMask);
            HashSet<IDamageable> damagedSet = new HashSet<IDamageable>();

            foreach (Collider2D col in hits)
            {
                IDamageable dmg = col.GetComponent<IDamageable>()
                               ?? col.GetComponentInParent<IDamageable>()
                               ?? col.GetComponentInChildren<IDamageable>();

                if (dmg == null || dmg.CurrentHP <= 0f || damagedSet.Contains(dmg)) continue;

                damagedSet.Add(dmg);
                dmg.TakeDamage(new DamageInfo
                {
                    Amount = _damage,
                    IsPlayerAttack = false
                });
            }

            Debug.Log($"[CannonProjectile] Nổ AoE (bán kính {_aoeRadius}m) -> trúng {damagedSet.Count} mục tiêu ({_damage} dmg)!");
            VfxEvents.Raise(VfxType.CannonExplosion, _targetPos, Mathf.Max(0.8f, _aoeRadius * 0.65f));
            DrawExplosionDebug(_targetPos, _aoeRadius);

            // Thu hồi trực tiếp về ObjectPoolManager của dự án (không gọi Destroy)
            if (ObjectPoolManager.Instance != null && !string.IsNullOrEmpty(_poolKey))
            {
                ObjectPoolManager.Instance.Despawn(_poolKey, gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void DrawExplosionDebug(Vector3 center, float radius)
        {
            int steps = 16;
            for (int i = 0; i < steps; i++)
            {
                float a1 = (i / (float)steps) * Mathf.PI * 2f;
                float a2 = ((i + 1) / (float)steps) * Mathf.PI * 2f;
                Vector3 p1 = center + new Vector3(Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius, 0f);
                Vector3 p2 = center + new Vector3(Mathf.Cos(a2) * radius, Mathf.Sin(a2) * radius, 0f);
                Debug.DrawLine(p1, p2, new Color(1f, 0.5f, 0f), 0.35f);
            }
        }
    }
}