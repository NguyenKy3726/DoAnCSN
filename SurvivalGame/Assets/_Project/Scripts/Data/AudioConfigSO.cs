using System;
using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;

namespace SurvivalGame.Data
{
    [Serializable]
    public class BgmEntry
    {
        public BgmType type;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.55f;
    }

    [Serializable]
    public class SfxEntry
    {
        public SfxType type;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.8f;
        [Range(0.5f, 1.5f)] public float pitchMin = 0.94f;
        [Range(0.5f, 1.5f)] public float pitchMax = 1.06f;
    }

    [CreateAssetMenu(fileName = "AudioConfig_Default", menuName = "SurvivalGame/Data/Audio Config")]
    public class AudioConfigSO : ScriptableObject
    {
        [Header("Âm lượng tổng & Chuyển nhạc")]
        [Range(0f, 1f)] public float defaultMasterVolume = 0.9f;
        [Range(0f, 1f)] public float defaultBgmVolume = 0.6f;
        [Range(0f, 1f)] public float defaultSfxVolume = 0.85f;
        [Min(0.1f)] public float bgmCrossfadeSeconds = 1.5f;

        [Header("Pool SFX & Chống rè loa khi trùng frame")]
        [Min(4)] public int sfxSourcePoolSize = 12;
        [Min(0.01f)] public float minRepeatIntervalSeconds = 0.06f;

        [Header("Nhạc nền (BGM)")]
        public List<BgmEntry> bgmEntries = new List<BgmEntry>();

        [Header("Âm thanh môi trường (Mưa)")]
        public AudioClip rainAmbienceClip;
        [Range(0f, 1f)] public float rainAmbienceVolume = 0.35f;
        [Min(0.1f)] public float ambienceFadeSeconds = 1.2f;

        [Header("Hiệu ứng âm thanh (SFX)")]
        public List<SfxEntry> sfxEntries = new List<SfxEntry>();
    }
}