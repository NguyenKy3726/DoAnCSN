using SurvivalGame.Core;

namespace SurvivalGame.Gameplay.Enemies
{
    /// <summary>
    /// Trạng thái chờ mặc định của Zombie khi vừa khởi tạo hoặc chưa có mục tiêu.
    /// </summary>
    public class ZombieIdleState : IState
    {
        private readonly BaseZombie _zombie;

        public ZombieIdleState(BaseZombie zombie)
        {
            _zombie = zombie;
        }

        public void Enter()
        {
            _zombie.StopMovement();
        }

        public void Tick(float deltaTime)
        {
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