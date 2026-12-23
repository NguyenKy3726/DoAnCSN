using System;
using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;

namespace SurvivalGame.Data
{
    [Serializable]
    public class VfxEntry
    {
        public VfxType type;
        public string poolKey;
        public GameObject prefab;
        [Min(0.1f)] public float fallbackLifetime = 0.8f;
        [Min(0)] public int prewarmCount = 8;
    }

    [CreateAssetMenu(fileName = "VfxConfig_Default", menuName = "SurvivalGame/Data/VFX Config")]
    public class VfxConfigSO : ScriptableObject
    {
        [Header("Danh sách hiệu ứng VFX (Tái sử dụng qua ObjectPoolManager)")]
        public List<VfxEntry> entries = new List<VfxEntry>();

        [Header("Cấu hình Hạt mưa 2D bám Camera (FS-36)")]
        [Min(10f)] public float rainEmissionRate = 180f;
        [Min(100)] public int rainMaxParticles = 450;
        [Min(4f)] public float rainFallSpeed = 16f;
        public float rainHorizontalDrift = -3.2f;
        public Vector2 rainDropSize = new Vector2(0.08f, 0.55f);
        public Color rainDropColor = new Color(0.76f, 0.89f, 1f, 0.55f);
        [Min(2f)] public float rainSpawnPaddingX = 10f;
        [Min(0.5f)] public float rainSpawnOffsetY = 2.5f;
        public int rainSortingOrder = 510; // Trên NightFogOverlay (500) nhưng dưới UI Canvas Overlay

        public bool TryGetEntry(VfxType type, out VfxEntry result)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] != null && entries[i].type == type)
                {
                    result = entries[i];
                    return true;
                }
            }

            result = null;
            return false;
        }
    }
}