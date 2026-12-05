using UnityEngine;

namespace SurvivalGame.Core
{
    public interface ITowerAttackStrategy
    {
        // Strategy cho Attack Tower (đơn mục tiêu), Tháp Pháo (đạn rơi nổ AoE) và Tháp Điện (giật lan)
        void ExecuteAttack(Transform origin, Transform target, float damage, float rangeOrRadius);
    }
}