using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Gameplay.Inventory;

namespace SurvivalGame.Gameplay.Enemies
{
    /// <summary>
    /// Trạng thái chết của Zombie: rơi vật phẩm (chỉ khi bị hạ trong chiến đấu, KHÔNG rơi khi chết do nắng)
    /// qua ObjectPoolManager và thu hồi chính Zombie về Pool.
    /// </summary>
    public class ZombieDeadState : IState
    {
        private readonly BaseZombie _zombie;

        public ZombieDeadState(BaseZombie zombie)
        {
            _zombie = zombie;
        }

        public void Enter()
        {
            _zombie.StopMovement();

            // Chết do ánh sáng mặt trời -> không rơi bất kỳ vật phẩm nào
            if (!_zombie.KilledBySunlight)
            {
                SpawnDropItemIfConfigured();
            }

            _zombie.ReturnToPool();
        }

        public void Tick(float deltaTime)
        {
        }

        public void FixedTick(float fixedDeltaTime)
        {
        }

        public void Exit()
        {
        }

        private void SpawnDropItemIfConfigured()
        {
            if (_zombie.Stats == null || _zombie.Stats.dropItem == null || _zombie.Stats.dropAmount <= 0)
                return;

            if (_zombie.ItemDropPrefab == null || ObjectPoolManager.Instance == null)
                return;

            Vector3 spawnPos = _zombie.transform.position;
            spawnPos.z = 0f;

            GameObject dropObj = ObjectPoolManager.Instance.Spawn(
                ItemDropPickup.PoolKey,
                _zombie.ItemDropPrefab,
                spawnPos,
                Quaternion.identity);

            if (dropObj != null && dropObj.TryGetComponent(out ItemDropPickup pickup))
            {
                pickup.Initialize(_zombie.Stats.dropItem, _zombie.Stats.dropAmount, _zombie.PlayerTarget);
            }
        }
    }
}