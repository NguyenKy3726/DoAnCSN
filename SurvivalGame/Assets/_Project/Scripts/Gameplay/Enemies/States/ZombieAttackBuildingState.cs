using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Gameplay.Buildings;

namespace SurvivalGame.Gameplay.Enemies
{
    /// <summary>
    /// Trạng thái dừng lại cắn công trình cản đường theo attackCooldown từ EntityStatsSO.
    /// Tự động chịu phản sát thương khi cắn TrapBuilding và giảm sát thương khi dính PowerDownTower.
    /// </summary>
    public class ZombieAttackBuildingState : IState
    {
        private readonly BaseZombie _zombie;
        private float _attackTimer;

        public ZombieAttackBuildingState(BaseZombie zombie)
        {
            _zombie = zombie;
        }

        public void Enter()
        {
            _zombie.StopMovement();
            _attackTimer = 0f;
        }

        public void Tick(float deltaTime)
        {
            BaseBuilding target = _zombie.CurrentBuildingTarget;

            // Công trình đã vỡ hoặc biến mất -> quay lại đuổi Player
            if (target == null || !target.HasHealth || target.CurrentHP <= 0f)
            {
                _zombie.SetBuildingTarget(null);
                _zombie.FSM.ChangeState(_zombie.ChaseState);
                return;
            }

            // Kiểm tra khoảng cách đến mép công trình
            float dist = _zombie.GetDistanceToBuilding(target);
            if (dist > _zombie.Stats.attackRange * 1.25f)
            {
                _zombie.SetBuildingTarget(null);
                _zombie.FSM.ChangeState(_zombie.ChaseState);
                return;
            }

            _attackTimer -= deltaTime;
            if (_attackTimer <= 0f)
            {
                _attackTimer = _zombie.Stats.attackCooldown;

                // IsPlayerAttack = false để TrapBuilding tự kích hoạt phản sát thương chuẩn 1 lần
                target.TakeDamage(new DamageInfo
                {
                    Amount = _zombie.EffectiveAttackDamage,
                    IsPlayerAttack = false
                });
            }
        }

        public void FixedTick(float fixedDeltaTime)
        {
            _zombie.StopMovement();
        }

        public void Exit()
        {
        }
    }
}