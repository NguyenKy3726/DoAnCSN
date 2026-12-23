using System;
using System.Collections.Generic;
using UnityEngine;

namespace SurvivalGame.Data
{
    public enum DawnCleanupMode
    {
        BurnBySunlight,      // Cháy nắng mất HP dần mỗi giây khi sang Bình minh
        DespawnImmediately,  // Thu hồi lặng lẽ về Pool (không VFX chết)
        InstantSunlightKill  // Chết cháy nắng NGAY LẬP TỨC khi sang Bình minh/Ban ngày (có VFX, 0 SP, 0 rơi đồ)
    }

    [Serializable]
    public class ZombieSpawnEntry
    {
        public string poolKey = "Zombie_Normal";
        public GameObject prefab;
        public EntityStatsSO stats;
        [Min(1)] public int minDayToAppear = 1;
        [Min(1)] public int spawnWeight = 10;
        [Min(0)] public int prewarmCount = 10;
    }

    [CreateAssetMenu(fileName = "WaveConfig_Default", menuName = "SurvivalGame/Data/Wave Config")]
    public class WaveConfigSO : ScriptableObject
    {
        [Header("Danh sách loại Zombie có thể xuất hiện")]
        public List<ZombieSpawnEntry> zombiePool = new List<ZombieSpawnEntry>();

        [Header("Sóng 3 đợt chuẩn FS-23 (N = 2 + 2*(X-1), W = min(3, X))")]
        public bool useScheduledNightWaves = true;
        [Min(1)] public int waveBaseCount = 2;
        [Min(0)] public int waveCountIncreasePerDay = 2;
        [Range(1, 3)] public int maxSubWavesPerNight = 3;
        public float[] subWaveHours = { 22f, 0.5f, 3f }; // 22:00 (0s), 00:30 (+75s), 03:00 (+150s)

        [Header("Tham số cũ (Chỉ dùng nếu tắt useScheduledNightWaves)")]
        [Min(1)] public int baseZombiesPerNight = 5;
        [Min(0)] public int additionalZombiesPerDay = 3;
        [Min(1)] public int maxActiveZombies = 25;

        [Header("Nhịp & Phạm vi Spawn (Ngoài vùng sáng / lãnh thổ)")]
        [Min(0.2f)] public float spawnIntervalSeconds = 2.0f;
        [Min(2f)] public float minSpawnRadius = 10f;
        [Min(3f)] public float maxSpawnRadius = 16f;
        [Min(1)] public int maxSpawnPositionAttempts = 15;
        [Min(0.1f)] public float spawnClearanceRadius = 0.65f;

        [Header("Xử lý khi sang Bình minh / Ban ngày")]
        public DawnCleanupMode dawnCleanupMode = DawnCleanupMode.InstantSunlightKill;
        [Min(1f)] public float sunlightBurnDamagePerSecond = 50f;

        /// <summary>
        /// Tính tổng số Zombie cần spawn cho đêm thứ dayNumber.
        /// </summary>
        public int GetTotalZombiesForDay(int dayNumber)
        {
            int dayIndex = Mathf.Max(0, dayNumber - 1);
            if (useScheduledNightWaves)
                return Mathf.Max(1, waveBaseCount + dayIndex * waveCountIncreasePerDay);

            return Mathf.Max(1, baseZombiesPerNight + dayIndex * additionalZombiesPerDay);
        }

        /// <summary>
        /// Chia tổng số Zombie thành W = min(maxSubWavesPerNight, dayNumber) đợt; phần dư dồn vào đợt cuối.
        /// VD: Ngày 1 -> [2] | Ngày 2 -> [2, 2] | Ngày 3 -> [2, 2, 2] | Ngày 4 -> [2, 2, 4] | Ngày 5 -> [3, 3, 4].
        /// </summary>
        public int[] GetSubWaveCountsForDay(int dayNumber)
        {
            int total = GetTotalZombiesForDay(dayNumber);
            if (!useScheduledNightWaves)
                return new[] { total };

            int waveCount = Mathf.Clamp(dayNumber, 1, Mathf.Max(1, maxSubWavesPerNight));
            int[] counts = new int[waveCount];
            int basePerWave = total / waveCount;
            int remainder = total % waveCount;

            for (int i = 0; i < waveCount; i++)
                counts[i] = basePerWave + (i == waveCount - 1 ? remainder : 0);

            return counts;
        }
    }
}