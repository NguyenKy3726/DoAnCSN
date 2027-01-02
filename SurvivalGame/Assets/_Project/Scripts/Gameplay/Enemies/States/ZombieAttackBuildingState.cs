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

            // Kiểm tra khoảng cách đến mép công trình: nếu bị đẩy lùi nhẹ thì giữ nguyên CurrentBuildingTarget
            // và chuyển sang ChaseState để bước lại sát công trình đang khóa (AC-058)
            float dist = _zombie.GetDistanceToBuilding(target);
            if (dist > _zombie.Stats.attackRange * 1.25f)
            {
                _zombie.FSM.ChangeState(_zombie.ChaseState);
                return;
            }

            _zombie.FaceWorldPoint(target.transform.position, deltaTime);

            _attackTimer -= deltaTime;
            if (_attackTimer <= 0f)
            {
                _attackTimer = _zombie.EffectiveAttackCooldown;
                _zombie.TriggerAttackLunge();

                // IsPlayerAttack = false để TrapBuilding tự kích hoạt phản sát thương chuẩn 1 lần
                target.TakeDamage(new DamageInfo
                {
                    Amount = _zombie.EffectiveAttackDamage,
                    Attacker = _zombie.gameObject,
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