using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Công trình Bẫy (Wood Trap / Iron Trap) kế thừa BaseBuilding.
    /// Đọc chỉ số máu và sát thương phản đòn 100% từ BuildingDataSO.
    /// </summary>
    public class TrapBuilding : BaseBuilding
    {
        [Header("Cấu hình Phản sát thương")]
        [SerializeField] private LayerMask _enemyLayerMask;       // Tích chọn duy nhất Layer 'Enemy'
        [SerializeField] private float _reflectRadius = 1.35f;    // Phạm vi sát cạnh bẫy để phản đòn kẻ địch đang cắn

        public float ReflectDamage => _data != null ? _data.reflectDamage : 0f;

        /// <summary>
        /// Khi bị kẻ địch tấn công (!IsPlayerAttack), bẫy tự động phản sát thương lại kẻ địch áp sát.
        /// </summary>
        public override void TakeDamage(DamageInfo info)
        {
            // Phản sát thương trước khi xử lý phá hủy (để cú đánh làm vỡ bẫy vẫn bị phản đòn)
            if (!info.IsPlayerAttack && ReflectDamage > 0f && _currentHp > 0f)
            {
                ReflectToNearbyEnemies();
            }

            base.TakeDamage(info);
        }

        /// <summary>
        /// Cho phép AI Zombie (Bước 9) gọi trực tiếp để nhận phản sát thương chính xác 1-1 khi cắn vào bẫy.
        /// </summary>
        public void ReflectDamageTo(IDamageable attacker)
        {
            if (attacker == null || attacker.CurrentHP <= 0f || ReflectDamage <= 0f) return;

            attacker.TakeDamage(new DamageInfo
            {
                Amount = ReflectDamage,
                IsPlayerAttack = false
            });

            Debug.Log($"[TrapBuilding] {name} phản {ReflectDamage} sát thương trực tiếp!");
        }

        private void ReflectToNearbyEnemies()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, _reflectRadius, _enemyLayerMask);
            HashSet<IDamageable> reflectedSet = new HashSet<IDamageable>();

            foreach (Collider2D col in hits)
            {
                IDamageable dmg = col.GetComponent<IDamageable>()
                               ?? col.GetComponentInParent<IDamageable>()
                               ?? col.GetComponentInChildren<IDamageable>();

                if (dmg == null || dmg.CurrentHP <= 0f || reflectedSet.Contains(dmg)) continue;

                reflectedSet.Add(dmg);
                dmg.TakeDamage(new DamageInfo
                {
                    Amount = ReflectDamage,
                    IsPlayerAttack = false
                });
            }

            if (reflectedSet.Count > 0)
            {
                Debug.Log($"[TrapBuilding] {name} phản {ReflectDamage} sát thương lên {reflectedSet.Count} kẻ địch áp sát!");
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.4f, 0f);
            Gizmos.DrawWireSphere(transform.position, _reflectRadius);
        }

        // ===== NÚT TEST NHANH TRONG INSPECTOR =====

        [ContextMenu("Test: Giả lập Zombie cắn vào Bẫy (-10 HP & Phản sát thương)")]
        private void DebugSimulateEnemyBite()
        {
            TakeDamage(new DamageInfo { Amount = 10f, IsPlayerAttack = false });
        }
    }
}