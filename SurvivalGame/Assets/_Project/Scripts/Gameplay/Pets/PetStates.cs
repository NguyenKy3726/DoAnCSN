using UnityEngine;
using SurvivalGame.Core;

namespace SurvivalGame.Gameplay.Pets
{
    /// <summary>
    /// Trạng thái 1: Bám theo chủ ở khoảng cách 1.5m - 3m.
    /// Riêng Thú Khai Thác (Miner) không tự ý đi đào khi chủ rảnh mà chờ sự kiện Player đập tài nguyên.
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

            // Quét mục tiêu tự động (Thợ Máy / Vệ Sĩ); Thú Khai Thác & May Mắn dùng cơ chế riêng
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

            if (distToOwner > _pet.Data.followMinDistance)
            {
                Vector3 desiredPos = _pet.GetFollowAnchorPosition();
                _pet.MoveTowardsPoint(desiredPos, _pet.Data.moveSpeed, deltaTime);
            }
        }

        public void FixedTick(float fixedDeltaTime) { }
        public void Exit() { }
    }

    /// <summary>
    /// Trạng thái 2: Tiếp cận mục tiêu và thực thi kỹ năng (Đào cùng chủ / Sửa nhà / Đánh Zombie).
    /// Bỏ dở ngay lập tức nếu chủ rời xa quá maxLeashDistance (10m).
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
    /// Trạng thái 3: Bỏ việc hiện tại và tăng tốc (catchUpSpeed = 4.5) chạy thẳng về cạnh chủ khi xa > 10m.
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
            float speed = Mathf.Max(_pet.Data.moveSpeed, _pet.Data.catchUpSpeed);
            _pet.MoveTowardsPoint(anchor, speed, deltaTime);

            float distToOwner = Vector2.Distance(_pet.transform.position, _pet.Owner.position);
            if (distToOwner <= _pet.Data.followMaxDistance)
            {
                _pet.FSM.ChangeState(_pet.FollowState);
            }
        }

        public void FixedTick(float fixedDeltaTime) { }
        public void Exit() { }
    }
}