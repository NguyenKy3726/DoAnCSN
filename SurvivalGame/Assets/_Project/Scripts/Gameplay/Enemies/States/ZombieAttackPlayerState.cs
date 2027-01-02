using UnityEngine;
using SurvivalGame.Core;

namespace SurvivalGame.Gameplay.Enemies
{
    /// <summary>
    /// Trạng thái tấn công Player khi vào trong attackRange.
    /// </summary>
    public class ZombieAttackPlayerState : IState
    {
        private readonly BaseZombie _zombie;
        private float _attackTimer;

        public ZombieAttackPlayerState(BaseZombie zombie)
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
            if (_zombie.PlayerTarget == null || _zombie.PlayerDamageable == null || _zombie.PlayerDamageable.CurrentHP <= 0f)
            {
                _zombie.FSM.ChangeState(_zombie.IdleState);
                return;
            }

            float distToPlayer = Vector2.Distance(_zombie.transform.position, _zombie.PlayerTarget.position);

            // Player chạy ra khỏi tầm đánh -> đuổi tiếp
            if (distToPlayer > _zombie.Stats.attackRange * 1.15f)
            {
                _zombie.FSM.ChangeState(_zombie.ChaseState);
                return;
            }

            _zombie.FaceWorldPoint(_zombie.PlayerTarget.position, deltaTime);

            _attackTimer -= deltaTime;
            if (_attackTimer <= 0f)
            {
                _attackTimer = _zombie.EffectiveAttackCooldown;
                _zombie.TriggerAttackLunge();

                _zombie.PlayerDamageable.TakeDamage(new DamageInfo(
                    _zombie.EffectiveAttackDamage,
                    ToolType.Unarmed,
                    _zombie.gameObject,
                    false,
                    _zombie.PlayerTarget.position));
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