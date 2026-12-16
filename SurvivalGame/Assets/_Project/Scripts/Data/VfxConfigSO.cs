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