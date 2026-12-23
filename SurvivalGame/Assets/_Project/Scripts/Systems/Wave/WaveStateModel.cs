using System;

namespace SurvivalGame.Systems.Wave
{
    /// <summary>
    /// Pure C# Model quản lý trạng thái runtime của đợt tấn công đêm (tách biệt hoàn toàn khỏi UI).
    /// Hỗ trợ chia thành nhiều đợt con (22:00 / 00:30 / 03:00).
    /// </summary>
    public class WaveStateModel
    {
        public int CurrentNightDay { get; private set; }
        public int TotalToSpawn { get; private set; }
        public int UnlockedToSpawn { get; private set; }
        public int SpawnedCount { get; private set; }
        public int AliveCount { get; private set; }
        public bool IsWaveActive { get; private set; }

        public bool HasRemainingToSpawn => IsWaveActive && SpawnedCount < UnlockedToSpawn;

        public event Action<int, int> OnWaveStarted;          // day, totalToSpawn
        public event Action<int, int, int> OnWaveUpdated;     // spawned, total, alive
        public event Action<int> OnWaveEnded;                 // day

        public void StartWave(int dayNumber, int totalToSpawn, int initialUnlockedCount = -1)
        {
            CurrentNightDay = dayNumber;
            TotalToSpawn = Math.Max(0, totalToSpawn);
            UnlockedToSpawn = initialUnlockedCount < 0
                ? TotalToSpawn
                : Math.Min(TotalToSpawn, Math.Max(0, initialUnlockedCount));
            SpawnedCount = 0;
            AliveCount = 0;
            IsWaveActive = true;

            OnWaveStarted?.Invoke(CurrentNightDay, TotalToSpawn);
            OnWaveUpdated?.Invoke(SpawnedCount, TotalToSpawn, AliveCount);
        }

        public void UnlockAdditionalSpawns(int count)
        {
            if (!IsWaveActive || count <= 0) return;
            UnlockedToSpawn = Math.Min(TotalToSpawn, UnlockedToSpawn + count);
            OnWaveUpdated?.Invoke(SpawnedCount, TotalToSpawn, AliveCount);
        }

        public void RegisterSpawned()
        {
            SpawnedCount++;
            AliveCount++;
            OnWaveUpdated?.Invoke(SpawnedCount, TotalToSpawn, AliveCount);
        }

        public void RegisterZombieRemoved()
        {
            if (AliveCount > 0) AliveCount--;
            OnWaveUpdated?.Invoke(SpawnedCount, TotalToSpawn, AliveCount);
        }

        public void StopWave()
        {
            if (!IsWaveActive) return;
            IsWaveActive = false;
            OnWaveEnded?.Invoke(CurrentNightDay);
        }
    }
}