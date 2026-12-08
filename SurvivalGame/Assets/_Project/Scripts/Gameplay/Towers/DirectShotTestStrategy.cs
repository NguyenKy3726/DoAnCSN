using UnityEngine;
using SurvivalGame.Core;

namespace SurvivalGame.Gameplay.Towers
{
    /// <summary>
    /// Chiến lược bắn thử đơn mục tiêu dùng để kiểm chứng BaseTower ở Bước 8.2.
    /// Sang Bước 8.3 sẽ thay thế bằng ChainLightningStrategy (Tháp Điện) và ArcAoEStrategy (Pháo).
    /// </summary>
    public class DirectShotTestStrategy : MonoBehaviour, ITowerAttackStrategy
    {
        public void ExecuteAttack(Transform origin, Transform target, float damage, float rangeOrRadius)
        {
            if (target == null) return;

            // Vẽ tia laser đỏ trong Scene View kéo dài 0.25s để quan sát trực quan phát bắn từ đầu nòng
            Debug.DrawLine(origin.position, target.position, Color.red, 0.25f);

            // Gây sát thương thông qua Interface IDamageable (không phụ thuộc đó là DummyEnemy hay Zombie)
            IDamageable damageable = target.GetComponent<IDamageable>();
            if (damageable != null)
            {
                damageable.TakeDamage(new DamageInfo
                {
                    Amount = damage,
                    IsPlayerAttack = false
                });
            }
        }
    }
}