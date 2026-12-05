using UnityEngine;

namespace SurvivalGame.Core
{
    public struct DamageInfo
    {
        public float Amount;
        public ToolType ToolUsed;
        public GameObject Attacker;
        public bool IsPlayerAttack;
        public Vector2 HitPoint;

        public DamageInfo(
            float amount,
            ToolType toolUsed,
            GameObject attacker,
            bool isPlayerAttack,
            Vector2 hitPoint = default)
        {
            Amount = amount;
            ToolUsed = toolUsed;
            Attacker = attacker;
            IsPlayerAttack = isPlayerAttack;
            HitPoint = hitPoint;
        }
    }
}