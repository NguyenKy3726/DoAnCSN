using UnityEngine;
using SurvivalGame.Core;

namespace SurvivalGame.Gameplay.Pets
{
    /// <summary>
    /// Trạng thái 1: Đi theo và bay lượn quanh Player khi chưa có mục tiêu kỹ năng.
    /// </summary>
    public class PetFollowState : IState
    {
        private readonly BasePet _pet;
        private float _scanTimer;

        public PetFollowState(BasePet pet)
        {
            _pet = pet;
        }

        public void Enter()
        {
            _scanTimer = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (_pet.Owner == null || _pet.Data == null) return;

            float distToOwner = Vector2.Distance(_pet.transform.position, _pet.Owner.position);
            if (distToOwner > _pet.Data.maxLeashDistance)
            {
                _pet.FSM.ChangeState(_pet.ReturnState);
                return;
            }

            // Quét mục tiêu kỹ năng định kỳ 0.25s/lần để tối ưu hiệu năng
            _scanTimer -= deltaTime;
            if (_scanTimer <= 0f)
            {
                _scanTimer = 0.25f;
                if (_pet.TryAcquireTarget())
                {
                    _pet.FSM.ChangeState(_pet.ActionState);
                    return;
                }
            }

            Vector3 desiredPos = _pet.GetFollowAnchorPosition();
            _pet.MoveTowardsPoint(desiredPos, _pet.Data.moveSpeed, deltaTime);
        }

        public void FixedTick(float fixedDeltaTime) { }
        public void Exit() { }
    }

    /// <summary>
    /// Trạng thái 2: Tiếp cận mục tiêu (công trình hỏng / Zombie / vật phẩm rơi) và thi triển kỹ năng.
    /// </summary>
    public class PetActionState : IState
    {
        private readonly BasePet _pet;

        public PetActionState(BasePet pet)
        {
            _pet = pet;
        }

        public void Enter() { }

        public void Tick(float deltaTime)
        {
            if (_pet.Owner == null || _pet.Data == null) return;

            float distToOwner = Vector2.Distance(_pet.transform.position, _pet.Owner.position);
            if (distToOwner > _pet.Data.maxLeashDistance)
            {
                _pet.ClearTarget();
                _pet.FSM.ChangeState(_pet.ReturnState);
                return;
            }

            if (!_pet.ValidateCurrentTarget() && !_pet.TryAcquireTarget())
            {
                _pet.FSM.ChangeState(_pet.FollowState);
                return;
            }

            Vector3 targetPos = _pet.GetCurrentTargetPosition();
            float distToTarget = Vector2.Distance(_pet.transform.position, targetPos);

            if (distToTarget > _pet.Data.actionRange)
            {
                _pet.MoveTowardsPoint(targetPos, _pet.Data.moveSpeed * 1.15f, deltaTime);
            }
            else
            {
                _pet.TickSkillExecution(deltaTime);
            }
        }

        public void FixedTick(float fixedDeltaTime) { }
        public void Exit() { }
    }

    /// <summary>
    /// Trạng thái 3: Chạy nhanh quay về bên cạnh Player nếu bị bỏ lại quá xa.
    /// </summary>
    public class PetReturnState : IState
    {
        private readonly BasePet _pet;

        public PetReturnState(BasePet pet)
        {
            _pet = pet;
        }

        public void Enter()
        {
            _pet.ClearTarget();
        }

        public void Tick(float deltaTime)
        {
            if (_pet.Owner == null || _pet.Data == null) return;

            Vector3 anchor = _pet.GetFollowAnchorPosition();
            _pet.MoveTowardsPoint(anchor, _pet.Data.moveSpeed * 1.45f, deltaTime);

            float distToOwner = Vector2.Distance(_pet.transform.position, _pet.Owner.position);
            if (distToOwner <= _pet.Data.followDistance + 0.3f)
            {
                _pet.FSM.ChangeState(_pet.FollowState);
            }
        }

        public void FixedTick(float fixedDeltaTime) { }
        public void Exit() { }
    }
}