using System;

namespace SurvivalGame.Systems.Wave
{
    /// <summary>
    /// Pure C# Model quản lý trạng thái runtime của đợt tấn công đêm (tách biệt hoàn toàn khỏi UI).
    /// </summary>
    public class WaveStateModel
    {
        public int CurrentNightDay { get; private set; }
        public int TotalToSpawn { get; private set; }
        public int SpawnedCount { get; private set; }
        public int AliveCount { get; private set; }
        public bool IsWaveActive { get; private set; }

        public bool HasRemainingToSpawn => IsWaveActive && SpawnedCount < TotalToSpawn;

        public event Action<int, int> OnWaveStarted;          // day, totalToSpawn
        public event Action<int, int, int> OnWaveUpdated;     // spawned, total, alive
        public event Action<int> OnWaveEnded;                 // day

        public void StartWave(int dayNumber, int totalToSpawn)
        {
            CurrentNightDay = dayNumber;
            TotalToSpawn = Math.Max(0, totalToSpawn);
            SpawnedCount = 0;
            AliveCount = 0;
            IsWaveActive = true;

            OnWaveStarted?.Invoke(CurrentNightDay, TotalToSpawn);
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