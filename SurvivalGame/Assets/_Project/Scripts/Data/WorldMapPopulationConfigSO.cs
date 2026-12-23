using System;
using System.Collections.Generic;
using UnityEngine;

namespace SurvivalGame.Data
{
    public enum BiomePreference
    {
        Any,
        PreferSand,
        PreferDarkRock
    }

    [Serializable]
    public class ResourceSpawnRule
    {
        public string label;
        public GameObject prefab;
        [Min(0)] public int targetCount = 20;
        [Range(0f, 1f)] public float minNormalizedRadius = 0.05f;
        [Range(0f, 1f)] public float maxNormalizedRadius = 0.95f;
        [Min(1)] public int minCellSpacing = 2;
        public BiomePreference biomePreference = BiomePreference.Any;
    }

    [Serializable]
    public class AnimalSpawnRule
    {
        public string label;
        public GameObject prefab;
        [Min(0)] public int targetCount = 10;
        [Range(0f, 1f)] public float minNormalizedRadius = 0.1f;
        [Range(0f, 1f)] public float maxNormalizedRadius = 0.9f;
    }

    [CreateAssetMenu(fileName = "WorldMapPopulationConfig_Default", menuName = "SurvivalGame/Data/World Map Population Config")]
    public class WorldMapPopulationConfigSO : ScriptableObject
    {
        [Header("Thiết lập chung")]
        public int randomSeed = 2026;
        [Min(4f)] public float safeSpawnRadius = 6f;
        [Min(2f)] public float minAnimalSpacing = 5f;
        public bool guaranteeStarterClusterNearSpawn = true;

        [Header("Danh sách 13 loại Mỏ tài nguyên (Căn chuẩn lưới 1x1)")]
        public List<ResourceSpawnRule> resourceRules = new List<ResourceSpawnRule>();

        [Header("Danh sách 6 loài Động vật hoang dã")]
        public List<AnimalSpawnRule> animalRules = new List<AnimalSpawnRule>();
    }
}