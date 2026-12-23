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

        [Header("Quy mô & Độ khó theo Ngày")]
        [Min(1)] public int baseZombiesPerNight = 5;
        [Min(0)] public int additionalZombiesPerDay = 3;
        [Min(1)] public int maxActiveZombies = 25;

        [Header("Nhịp & Phạm vi Spawn (Ngoài vùng sáng / lãnh thổ)")]
        [Min(0.2f)] public float spawnIntervalSeconds = 2.5f;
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
            return Mathf.Max(1, baseZombiesPerNight + dayIndex * additionalZombiesPerDay);
        }
    }
}