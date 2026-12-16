using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Systems.Audio;
using SurvivalGame.Systems.Time;
using SurvivalGame.Systems.Weather;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click cho Bước 11.3:
    /// Tổng hợp sẵn các file .wav mẫu (BGM Ngày/Đêm/Menu, Mưa, 13 SFX),
    /// tạo AudioConfig_Default.asset và gắn sẵn AudioManager vào Scene hiện tại.
    /// </summary>
    public static class AudioSystemBuilderEditor
    {
        private const int SampleRate = 22050;
        private const string BgmFolder = "Assets/_Project/Audio/BGM";
        private const string SfxFolder = "Assets/_Project/Audio/SFX";
        private const string ConfigFolder = "Assets/_Project/ScriptableObjects/Config";
        private const string AudioConfigPath = ConfigFolder + "/AudioConfig_Default.asset";

        [MenuItem("SurvivalGame/Step 11.3 Setup/Tạo đủ AudioClip mẫu, AudioConfigSO & AudioManager")]
        public static void BuildAudioSystem()
        {
            EnsureFolder(BgmFolder);
            EnsureFolder(SfxFolder);
            EnsureFolder(ConfigFolder);

            // 1. Tạo các file BGM & Ambience .wav (nếu chưa có)
            CreateWavIfMissing(BgmFolder + "/BGM_MainMenu.wav", GeneratePadLoop(6f, new[] { 261.63f, 329.63f, 392.00f, 493.88f }, 0.22f, false));
            CreateWavIfMissing(BgmFolder + "/BGM_Day.wav", GeneratePadLoop(6f, new[] { 261.63f, 329.63f, 392.00f, 349.23f }, 0.20f, false));
            CreateWavIfMissing(BgmFolder + "/BGM_Night.wav", GeneratePadLoop(6f, new[] { 110.00f, 130.81f, 164.81f, 123.47f }, 0.24f, true));
            CreateWavIfMissing(BgmFolder + "/AMB_Rain.wav", GenerateRainLoop(4f));

            // 2. Tạo 13 file SFX .wav (nếu chưa có)
            CreateWavIfMissing(SfxFolder + "/SFX_CannonExplosion.wav", GenerateExplosion(0.48f));
            CreateWavIfMissing(SfxFolder + "/SFX_ElectricSpark.wav", GenerateElectricZap(0.22f));
            CreateWavIfMissing(SfxFolder + "/SFX_ResourceHit.wav", GenerateWoodKnock(0.12f, 220f));
            CreateWavIfMissing(SfxFolder + "/SFX_ResourceDepleted.wav", GenerateSweep(0.28f, 300f, 90f, 0.35f, true));
            CreateWavIfMissing(SfxFolder + "/SFX_ZombieHit.wav", GenerateSweep(0.14f, 190f, 95f, 0.3f, true));
            CreateWavIfMissing(SfxFolder + "/SFX_ZombieDeath.wav", GenerateSweep(0.35f, 170f, 55f, 0.35f, true));
            CreateWavIfMissing(SfxFolder + "/SFX_MeleeSwing.wav", GenerateNoiseBurst(0.11f, 0.25f));
            CreateWavIfMissing(SfxFolder + "/SFX_BuildPlace.wav", GenerateWoodKnock(0.15f, 150f));
            CreateWavIfMissing(SfxFolder + "/SFX_BuildingUpgrade.wav", GenerateArpeggio(0.32f, new[] { 440f, 554.37f, 659.25f }));
            CreateWavIfMissing(SfxFolder + "/SFX_CraftSuccess.wav", GenerateArpeggio(0.36f, new[] { 523.25f, 659.25f, 783.99f, 1046.5f }));
            CreateWavIfMissing(SfxFolder + "/SFX_PlayerHurt.wav", GenerateSweep(0.18f, 240f, 110f, 0.35f, false));
            CreateWavIfMissing(SfxFolder + "/SFX_PlayerDeath.wav", GenerateArpeggio(0.55f, new[] { 329.63f, 261.63f, 196.00f, 130.81f }));
            CreateWavIfMissing(SfxFolder + "/SFX_UiClick.wav", GenerateWoodKnock(0.06f, 680f));

            AssetDatabase.Refresh();

            // 3. Tạo và nạp AudioConfig_Default.asset
            AudioConfigSO config = AssetDatabase.LoadAssetAtPath<AudioConfigSO>(AudioConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<AudioConfigSO>();
                AssetDatabase.CreateAsset(config, AudioConfigPath);
            }

            config.bgmEntries = new List<BgmEntry>
            {
                new BgmEntry { type = BgmType.MainMenu, clip = LoadClip(BgmFolder + "/BGM_MainMenu.wav"), volume = 0.55f },
                new BgmEntry { type = BgmType.Day,      clip = LoadClip(BgmFolder + "/BGM_Day.wav"),      volume = 0.50f },
                new BgmEntry { type = BgmType.Night,    clip = LoadClip(BgmFolder + "/BGM_Night.wav"),    volume = 0.60f }
            };

            config.rainAmbienceClip = LoadClip(BgmFolder + "/AMB_Rain.wav");
            config.rainAmbienceVolume = 0.35f;

            config.sfxEntries = new List<SfxEntry>
            {
                MakeSfxEntry(SfxType.CannonExplosion,  SfxFolder + "/SFX_CannonExplosion.wav",  0.90f, 0.90f, 1.05f),
                MakeSfxEntry(SfxType.ElectricSpark,    SfxFolder + "/SFX_ElectricSpark.wav",    0.75f, 0.92f, 1.12f),
                MakeSfxEntry(SfxType.ResourceHit,      SfxFolder + "/SFX_ResourceHit.wav",      0.70f, 0.90f, 1.10f),
                MakeSfxEntry(SfxType.ResourceDepleted, SfxFolder + "/SFX_ResourceDepleted.wav", 0.80f, 0.95f, 1.05f),
                MakeSfxEntry(SfxType.ZombieHit,        SfxFolder + "/SFX_ZombieHit.wav",        0.65f, 0.90f, 1.12f),
                MakeSfxEntry(SfxType.ZombieDeath,      SfxFolder + "/SFX_ZombieDeath.wav",      0.80f, 0.90f, 1.08f),
                MakeSfxEntry(SfxType.MeleeSwing,       SfxFolder + "/SFX_MeleeSwing.wav",       0.65f, 0.92f, 1.10f),
                MakeSfxEntry(SfxType.BuildPlace,       SfxFolder + "/SFX_BuildPlace.wav",       0.80f, 0.95f, 1.05f),
                MakeSfxEntry(SfxType.BuildingUpgrade,  SfxFolder + "/SFX_BuildingUpgrade.wav",  0.85f, 0.98f, 1.03f),
                MakeSfxEntry(SfxType.CraftSuccess,     SfxFolder + "/SFX_CraftSuccess.wav",     0.85f, 0.98f, 1.03f),
                MakeSfxEntry(SfxType.PlayerHurt,       SfxFolder + "/SFX_PlayerHurt.wav",       0.85f, 0.94f, 1.06f),
                MakeSfxEntry(SfxType.PlayerDeath,      SfxFolder + "/SFX_PlayerDeath.wav",      0.90f, 1.00f, 1.00f),
                MakeSfxEntry(SfxType.UiClick,          SfxFolder + "/SFX_UiClick.wav",          0.65f, 0.96f, 1.04f)
            };

            EditorUtility.SetDirty(config);

            // 4. Gắn & nối AudioManager trong Scene hiện tại
            WireAudioManagerInScene(config);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Step 11.3 Builder] Đã tạo xong 17 file .wav mẫu, AudioConfig_Default và gắn AudioManager vào Scene!");
        }

        private static void WireAudioManagerInScene(AudioConfigSO config)
        {
            AudioManager mgr = UnityEngine.Object.FindFirstObjectByType<AudioManager>();
            if (mgr == null)
            {
                GameObject go = new GameObject("AudioManager");
                Undo.RegisterCreatedObjectUndo(go, "Create AudioManager");
                mgr = go.AddComponent<AudioManager>();
            }

            SerializedObject so = new SerializedObject(mgr);
            so.FindProperty("_audioConfig").objectReferenceValue = config;
            so.FindProperty("_timeManager").objectReferenceValue = UnityEngine.Object.FindFirstObjectByType<TimeManager>();
            so.FindProperty("_weatherManager").objectReferenceValue = UnityEngine.Object.FindFirstObjectByType<WeatherManager>();
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(mgr);
            EditorSceneManager.MarkSceneDirty(mgr.gameObject.scene);
        }

        private static SfxEntry MakeSfxEntry(SfxType type, string path, float vol, float pMin, float pMax)
        {
            return new SfxEntry
            {
                type = type,
                clip = LoadClip(path),
                volume = vol,
                pitchMin = pMin,
                pitchMax = pMax
            };
        }

        private static AudioClip LoadClip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

        // ==================== TỔNG HỢP SÓNG ÂM .WAV MẪU ====================

        private static float[] GeneratePadLoop(float seconds, float[] freqs, float amp, bool darkPulse)
        {
            int total = Mathf.RoundToInt(seconds * SampleRate);
            float[] data = new float[total];
            int segLen = total / freqs.Length;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)SampleRate;
                int seg = Mathf.Min(freqs.Length - 1, i / segLen);
                float baseFreq = freqs[seg];

                float s = Mathf.Sin(2f * Mathf.PI * baseFreq * t) * 0.6f
                        + Mathf.Sin(2f * Mathf.PI * (baseFreq * 1.5f) * t) * 0.25f
                        + Mathf.Sin(2f * Mathf.PI * (baseFreq * 2f) * t) * 0.15f;

                if (darkPulse)
                {
                    float pulse = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 1.25f * t);
                    s *= pulse;
                }

                // Làm mượt mép đầu/cuối để lặp vòng không bị tiếng "tách"
                float edge = Mathf.Min(1f, i / (SampleRate * 0.08f), (total - 1 - i) / (SampleRate * 0.08f));
                data[i] = s * amp * edge;
            }
            return data;
        }

        private static float[] GenerateRainLoop(float seconds)
        {
            int total = Mathf.RoundToInt(seconds * SampleRate);
            float[] data = new float[total];
            System.Random rng = new System.Random(1103);
            float prev = 0f;

            for (int i = 0; i < total; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                // Lọc thông thấp nhẹ tạo tiếng mưa rào dịu tai
                prev = prev * 0.78f + white * 0.22f;
                float edge = Mathf.Min(1f, i / (SampleRate * 0.1f), (total - 1 - i) / (SampleRate * 0.1f));
                data[i] = prev * 0.45f * edge;
            }
            return data;
        }

        private static float[] GenerateExplosion(float seconds)
        {
            int total = Mathf.RoundToInt(seconds * SampleRate);
            float[] data = new float[total];
            System.Random rng = new System.Random(42);
            float lowPass = 0f;

            for (int i = 0; i < total; i++)
            {
                float u = i / (float)total;
                float env = Mathf.Pow(1f - u, 2.2f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lowPass = lowPass * 0.85f + white * 0.15f;
                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(95f, 32f, u) * (i / (float)SampleRate));
                data[i] = Mathf.Clamp((lowPass * 0.8f + sub * 0.6f) * env * 0.9f, -0.95f, 0.95f);
            }
            return data;
        }

        private static float[] GenerateElectricZap(float seconds)
        {
            int total = Mathf.RoundToInt(seconds * SampleRate);
            float[] data = new float[total];
            System.Random rng = new System.Random(77);

            for (int i = 0; i < total; i++)
            {
                float u = i / (float)total;
                float t = i / (float)SampleRate;
                float env = Mathf.Pow(1f - u, 1.5f);
                float freq = Mathf.Lerp(1400f, 360f, u) + Mathf.Sin(t * 180f) * 240f;
                float saw = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * freq * t)) * 0.4f;
                float crackle = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.35f;
                data[i] = (saw + crackle) * env * 0.65f;
            }
            return data;
        }

        private static float[] GenerateWoodKnock(float seconds, float freq)
        {
            int total = Mathf.RoundToInt(seconds * SampleRate);
            float[] data = new float[total];

            for (int i = 0; i < total; i++)
            {
                float u = i / (float)total;
                float t = i / (float)SampleRate;
                float env = Mathf.Pow(1f - u, 3f);
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.7f
                           + Mathf.Sin(2f * Mathf.PI * freq * 2.4f * t) * 0.3f;
                data[i] = wave * env * 0.75f;
            }
            return data;
        }

        private static float[] GenerateSweep(float seconds, float startFreq, float endFreq, float amp, bool addNoise)
        {
            int total = Mathf.RoundToInt(seconds * SampleRate);
            float[] data = new float[total];
            System.Random rng = new System.Random(99);
            float phase = 0f;

            for (int i = 0; i < total; i++)
            {
                float u = i / (float)total;
                float freq = Mathf.Lerp(startFreq, endFreq, u);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = Mathf.Pow(1f - u, 1.8f);
                float s = Mathf.Sin(phase);
                if (addNoise) s = s * 0.7f + (float)(rng.NextDouble() * 2.0 - 1.0) * 0.3f;
                data[i] = s * env * amp;
            }
            return data;
        }

        private static float[] GenerateNoiseBurst(float seconds, float amp)
        {
            int total = Mathf.RoundToInt(seconds * SampleRate);
            float[] data = new float[total];
            System.Random rng = new System.Random(15);
            float prev = 0f;

            for (int i = 0; i < total; i++)
            {
                float u = i / (float)total;
                float env = Mathf.Sin(Mathf.PI * u);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                prev = prev * 0.6f + white * 0.4f;
                data[i] = prev * env * amp;
            }
            return data;
        }

        private static float[] GenerateArpeggio(float seconds, float[] notes)
        {
            int total = Mathf.RoundToInt(seconds * SampleRate);
            float[] data = new float[total];
            int step = Mathf.Max(1, total / notes.Length);

            for (int i = 0; i < total; i++)
            {
                int idx = Mathf.Min(notes.Length - 1, i / step);
                float localU = (i % step) / (float)step;
                float t = i / (float)SampleRate;
                float env = Mathf.Pow(1f - localU, 1.4f);
                data[i] = Mathf.Sin(2f * Mathf.PI * notes[idx] * t) * env * 0.45f;
            }
            return data;
        }

        private static void CreateWavIfMissing(string assetPath, float[] samples)
        {
            if (File.Exists(assetPath)) return;

            int dataBytes = samples.Length * 2;
            using (FileStream fs = new FileStream(assetPath, FileMode.Create))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                bw.Write(Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + dataBytes);
                bw.Write(Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1);               // PCM
                bw.Write((short)1);               // Mono
                bw.Write(SampleRate);
                bw.Write(SampleRate * 2);         // Byte rate
                bw.Write((short)2);               // Block align
                bw.Write((short)16);              // Bits per sample
                bw.Write(Encoding.ASCII.GetBytes("data"));
                bw.Write(dataBytes);

                for (int i = 0; i < samples.Length; i++)
                {
                    short val = (short)(Mathf.Clamp(samples[i], -1f, 1f) * 32767f);
                    bw.Write(val);
                }
            }
        }

        private static void EnsureFolder(string path)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
                AssetDatabase.Refresh();
            }
        }
    }
}