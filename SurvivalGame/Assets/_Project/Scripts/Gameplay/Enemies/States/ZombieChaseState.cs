using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Gameplay.Buildings;

namespace SurvivalGame.Gameplay.Enemies
{
    /// <summary>
    /// Trạng thái đuổi mục tiêu của Zombie chuẩn FS-24 / D-06 / AC-056, AC-057, AC-058:
    /// - Mặc định ưu tiên săn Player.
    /// - Đổi sang khóa công trình nếu bị công trình chặn đường HOẶC d(công trình) <= 0.5 * d(Player).
    /// - Khi đã khóa một công trình, kiên quyết bám đánh công trình đó đến khi sập hoàn toàn mới tính lại mục tiêu.
    /// </summary>
    public class ZombieChaseState : IState
    {
        private readonly BaseZombie _zombie;
        private Vector2 _moveDirection;
        private float _nearbyBuildingCheckTimer;

        public ZombieChaseState(BaseZombie zombie)
        {
            _zombie = zombie;
        }

        public void Enter()
        {
            _moveDirection = Vector2.zero;
            _nearbyBuildingCheckTimer = 0f;
        }

        public void Tick(float deltaTime)
        {
            float attackRange = _zombie.Stats != null ? _zombie.Stats.attackRange : 1.2f;
            Vector2 zombiePos = _zombie.transform.position;

            // 1. Nếu đã khóa cố định 1 công trình (AC-058) -> giữ mục tiêu đến khi công trình sập hoàn toàn
            BaseBuilding lockedBuilding = _zombie.CurrentBuildingTarget;
            if (lockedBuilding != null)
            {
                if (!lockedBuilding.HasHealth || lockedBuilding.CurrentHP <= 0f || lockedBuilding.IsCurrentlyPassThrough)
                {
                    _zombie.SetBuildingTarget(null);
                }
                else
                {
                    float distToLocked = _zombie.GetDistanceToBuilding(lockedBuilding);
                    if (distToLocked <= attackRange)
                    {
                        _zombie.FSM.ChangeState(_zombie.AttackBuildingState);
                        return;
                    }

                    Vector2 dirToLocked = ((Vector2)lockedBuilding.transform.position - zombiePos).normalized;
                    BaseBuilding frontBlocker = _zombie.FindBlockingBuilding(dirToLocked, attackRange);
                    if (frontBlocker != null && frontBlocker != lockedBuilding)
                    {
                        _zombie.SetBuildingTarget(frontBlocker);
                        _zombie.FSM.ChangeState(_zombie.AttackBuildingState);
                        return;
                    }

                    _moveDirection = _zombie.GetSteeredDirection(dirToLocked, deltaTime);
                    return;
                }
            }

            // 2. Chưa khóa công trình -> săn Player
            if (_zombie.PlayerTarget == null || (_zombie.PlayerDamageable != null && _zombie.PlayerDamageable.CurrentHP <= 0f))
            {
                _zombie.FSM.ChangeState(_zombie.IdleState);
                return;
            }

            Vector2 playerPos = _zombie.PlayerTarget.position;
            float distToPlayer = Vector2.Distance(zombiePos, playerPos);

            if (distToPlayer <= attackRange)
            {
                _zombie.FSM.ChangeState(_zombie.AttackPlayerState);
                return;
            }

            Vector2 desiredDir = (playerPos - zombiePos).normalized;

            // 3. Bị công trình cản trực diện trên đường đi
            BaseBuilding blockingBuilding = _zombie.FindBlockingBuilding(desiredDir, attackRange);
            if (blockingBuilding != null)
            {
                _zombie.SetBuildingTarget(blockingBuilding);
                _zombie.FSM.ChangeState(_zombie.AttackBuildingState);
                return;
            }

            // 4. Quy tắc D-06 / AC-057: d(công trình) <= 0.5 * d(Player) -> lập tức khóa sang công trình gần nhất
            _nearbyBuildingCheckTimer -= deltaTime;
            if (_nearbyBuildingCheckTimer <= 0f)
            {
                _nearbyBuildingCheckTimer = 0.2f;
                float switchMaxDist = distToPlayer * _zombie.BuildingSwitchDistRatio;
                BaseBuilding closerBuilding = _zombie.FindNearestBuildingWithinDistance(switchMaxDist);
                if (closerBuilding != null)
                {
                    _zombie.SetBuildingTarget(closerBuilding);
                    if (_zombie.GetDistanceToBuilding(closerBuilding) <= attackRange)
                    {
                        _zombie.FSM.ChangeState(_zombie.AttackBuildingState);
                        return;
                    }

                    Vector2 dirToBuilding = ((Vector2)closerBuilding.transform.position - zombiePos).normalized;
                    _moveDirection = _zombie.GetSteeredDirection(dirToBuilding, deltaTime);
                    return;
                }
            }

            // 5. Lách qua vật cản thiên nhiên (cây, đá, mép hồ) để đuổi Player
            _moveDirection = _zombie.GetSteeredDirection(desiredDir, deltaTime);
        }

        public void FixedTick(float fixedDeltaTime)
        {
            if (_moveDirection.sqrMagnitude > 0.001f)
                _zombie.MoveInDirection(_moveDirection);
            else
                _zombie.StopMovement();
        }

        public void Exit()
        {
            _zombie.StopMovement();
        }
    }
}