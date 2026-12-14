using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Gameplay.Buildings;

namespace SurvivalGame.Gameplay.Enemies
{
    /// <summary>
    /// Trạng thái đuổi theo Player. Nếu gặp công trình cản đường sẽ chuyển sang cắn công trình;
    /// nếu vào tầm đánh Player sẽ chuyển sang tấn công Player.
    /// </summary>
    public class ZombieChaseState : IState
    {
        private readonly BaseZombie _zombie;
        private Vector2 _moveDirection;

        public ZombieChaseState(BaseZombie zombie)
        {
            _zombie = zombie;
        }

        public void Enter()
        {
            _moveDirection = Vector2.zero;
        }

        public void Tick(float deltaTime)
        {
            if (_zombie.PlayerTarget == null || (_zombie.PlayerDamageable != null && _zombie.PlayerDamageable.CurrentHP <= 0f))
            {
                _zombie.FSM.ChangeState(_zombie.IdleState);
                return;
            }

            float attackRange = _zombie.Stats.attackRange;
            Vector2 zombiePos = _zombie.transform.position;
            Vector2 playerPos = _zombie.PlayerTarget.position;
            float distToPlayer = Vector2.Distance(zombiePos, playerPos);

            // 1. Ưu tiên tấn công Player nếu đã vào tầm đánh
            if (distToPlayer <= attackRange)
            {
                _zombie.FSM.ChangeState(_zombie.AttackPlayerState);
                return;
            }

            // 2. Tính hướng di chuyển về phía Player
            Vector2 desiredDir = (playerPos - zombiePos).normalized;

            // 3. Kiểm tra công trình cản đường trên đường thẳng tới Player trước
            BaseBuilding blockingBuilding = _zombie.FindBlockingBuilding(desiredDir, attackRange);
            if (blockingBuilding != null)
            {
                _zombie.SetBuildingTarget(blockingBuilding);
                _zombie.FSM.ChangeState(_zombie.AttackBuildingState);
                return;
            }

            // 4. Lách qua vật cản thiên nhiên (cây, mép hồ) nếu có
            _moveDirection = _zombie.GetSteeredDirection(desiredDir, deltaTime);
        }

        public void FixedTick(float fixedDeltaTime)
        {
            if (_moveDirection.sqrMagnitude > 0.001f)
            {
                _zombie.MoveInDirection(_moveDirection);
            }
            else
            {
                _zombie.StopMovement();
            }
        }

        public void Exit()
        {
            _zombie.StopMovement();
        }
    }
}