using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Systems.Vfx;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click cho Bước 11.2:
    /// Tạo Texture & Material hạt 2D, 6 VFX Prefab chuẩn ParticleSystem + PooledVfx,
    /// tạo VfxConfig_Default.asset và gắn sẵn VfxManager vào Scene hiện tại.
    /// </summary>
    public static class VfxSystemBuilderEditor
    {
        private const string ArtVfxFolder = "Assets/_Project/Art/VFX";
        private const string PrefabsVfxFolder = "Assets/_Project/Prefabs/VFX";
        private const string ConfigFolder = "Assets/_Project/ScriptableObjects/Config";

        private const string ParticleTexPath = ArtVfxFolder + "/VFX_SoftCircle.png";
        private const string ParticleMatPath = ArtVfxFolder + "/Mat_VfxParticle.mat";
        private const string VfxConfigPath = ConfigFolder + "/VfxConfig_Default.asset";

        private struct VfxBuildSpec
        {
            public VfxType Type;
            public string PoolKey;
            public string PrefabName;
            public Color ColorMin;
            public Color ColorMax;
            public int BurstCount;
            public float SpeedMin;
            public float SpeedMax;
            public float SizeMin;
            public float SizeMax;
            public float LifetimeMin;
            public float LifetimeMax;
            public float EmitRadius;
            public int PrewarmCount;
        }

        [MenuItem("SurvivalGame/Step 11.2 Setup/Tạo đủ VfxConfigSO, 6 VFX Prefab & VfxManager")]
        public static void BuildVfxSystem()
        {
            EnsureFolder(ArtVfxFolder);
            EnsureFolder(PrefabsVfxFolder);
            EnsureFolder(ConfigFolder);

            Material particleMat = GetOrCreateParticleMaterial();

            VfxBuildSpec[] specs =
            {
                new VfxBuildSpec
                {
                    Type = VfxType.CannonExplosion,
                    PoolKey = "VFX_CannonExplosion",
                    PrefabName = "VFX_CannonExplosion",
                    ColorMin = new Color(1f, 0.35f, 0.08f, 1f),
                    ColorMax = new Color(1f, 0.88f, 0.25f, 1f),
                    BurstCount = 28,
                    SpeedMin = 1.6f, SpeedMax = 4.2f,
                    SizeMin = 0.25f, SizeMax = 0.55f,
                    LifetimeMin = 0.25f, LifetimeMax = 0.55f,
                    EmitRadius = 0.2f,
                    PrewarmCount = 8
                },
                new VfxBuildSpec
                {
                    Type = VfxType.ElectricSpark,
                    PoolKey = "VFX_ElectricSpark",
                    PrefabName = "VFX_ElectricSpark",
                    ColorMin = new Color(0.35f, 0.85f, 1f, 1f),
                    ColorMax = new Color(0.9f, 0.98f, 1f, 1f),
                    BurstCount = 18,
                    SpeedMin = 2.2f, SpeedMax = 5.0f,
                    SizeMin = 0.12f, SizeMax = 0.28f,
                    LifetimeMin = 0.14f, LifetimeMax = 0.3f,
                    EmitRadius = 0.12f,
                    PrewarmCount = 12
                },
                new VfxBuildSpec
                {
                    Type = VfxType.ResourceHit,
                    PoolKey = "VFX_ResourceHit",
                    PrefabName = "VFX_ResourceHit",
                    ColorMin = new Color(0.62f, 0.44f, 0.24f, 1f),
                    ColorMax = new Color(0.86f, 0.72f, 0.45f, 1f),
                    BurstCount = 10,
                    SpeedMin = 1.2f, SpeedMax = 2.8f,
                    SizeMin = 0.12f, SizeMax = 0.24f,
                    LifetimeMin = 0.18f, LifetimeMax = 0.38f,
                    EmitRadius = 0.15f,
                    PrewarmCount = 10
                },
                new VfxBuildSpec
                {
                    Type = VfxType.ResourceDepleted,
                    PoolKey = "VFX_ResourceDepleted",
                    PrefabName = "VFX_ResourceDepleted",
                    ColorMin = new Color(0.55f, 0.38f, 0.2f, 1f),
                    ColorMax = new Color(0.82f, 0.78f, 0.55f, 1f),
                    BurstCount = 22,
                    SpeedMin = 1.5f, SpeedMax = 3.6f,
                    SizeMin = 0.18f, SizeMax = 0.36f,
                    LifetimeMin = 0.25f, LifetimeMax = 0.55f,
                    EmitRadius = 0.25f,
                    PrewarmCount = 6
                },
                new VfxBuildSpec
                {
                    Type = VfxType.ZombieHit,
                    PoolKey = "VFX_ZombieHit",
                    PrefabName = "VFX_ZombieHit",
                    ColorMin = new Color(0.35f, 0.85f, 0.28f, 1f),
                    ColorMax = new Color(0.85f, 0.22f, 0.22f, 1f),
                    BurstCount = 12,
                    SpeedMin = 1.4f, SpeedMax = 3.2f,
                    SizeMin = 0.12f, SizeMax = 0.25f,
                    LifetimeMin = 0.16f, LifetimeMax = 0.32f,
                    EmitRadius = 0.12f,
                    PrewarmCount = 16
                },
                new VfxBuildSpec
                {
                    Type = VfxType.ZombieDeath,
                    PoolKey = "VFX_ZombieDeath",
                    PrefabName = "VFX_ZombieDeath",
                    ColorMin = new Color(0.28f, 0.75f, 0.35f, 1f),
                    ColorMax = new Color(0.58f, 0.25f, 0.78f, 1f),
                    BurstCount = 26,
                    SpeedMin = 1.5f, SpeedMax = 3.8f,
                    SizeMin = 0.2f, SizeMax = 0.42f,
                    LifetimeMin = 0.28f, LifetimeMax = 0.6f,
                    EmitRadius = 0.2f,
                    PrewarmCount = 10
                }
            };

            VfxConfigSO config = AssetDatabase.LoadAssetAtPath<VfxConfigSO>(VfxConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<VfxConfigSO>();
                AssetDatabase.CreateAsset(config, VfxConfigPath);
            }

            config.entries = new List<VfxEntry>();

            foreach (VfxBuildSpec spec in specs)
            {
                string prefabPath = $"{PrefabsVfxFolder}/{spec.PrefabName}.prefab";
                GameObject prefab = CreateVfxPrefab(prefabPath, spec, particleMat);

                config.entries.Add(new VfxEntry
                {
                    type = spec.Type,
                    poolKey = spec.PoolKey,
                    prefab = prefab,
                    fallbackLifetime = spec.LifetimeMax + 0.15f,
                    prewarmCount = spec.PrewarmCount
                });
            }

            EditorUtility.SetDirty(config);
            WireVfxManagerInScene(config);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Step 11.2 Builder] Đã tạo xong VfxConfig_Default, 6 VFX Prefab và nối VfxManager vào Scene!");
        }

        private static GameObject CreateVfxPrefab(string prefabPath, VfxBuildSpec spec, Material mat)
        {
            GameObject root = new GameObject(spec.PrefabName);
            ParticleSystem ps = root.AddComponent<ParticleSystem>();
            root.AddComponent<PooledVfx>();

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = Mathf.Max(0.2f, spec.LifetimeMax);
            main.startLifetime = new ParticleSystem.MinMaxCurve(spec.LifetimeMin, spec.LifetimeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(spec.SpeedMin, spec.SpeedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(spec.SizeMin, spec.SizeMax);
            main.startColor = new ParticleSystem.MinMaxGradient(spec.ColorMin, spec.ColorMax);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = Mathf.Max(50, spec.BurstCount * 2);

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)spec.BurstCount) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = spec.EmitRadius;

            // Thu nhỏ mượt về 0 trước khi biến mất
            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            // Mờ dần alpha về 0
            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient fadeGrad = new Gradient();
            fadeGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.55f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(fadeGrad);

            // Chỉnh lớp hiển thị luôn nằm trên vật thể 2D
            ParticleSystemRenderer psr = root.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            psr.sharedMaterial = mat;
            psr.sortingOrder = 50;
            if (SortingLayer.IsValid(SortingLayer.NameToID("VFX")))
                psr.sortingLayerName = "VFX";
            else if (SortingLayer.IsValid(SortingLayer.NameToID("Entities")))
                psr.sortingLayerName = "Entities";

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static void WireVfxManagerInScene(VfxConfigSO config)
        {
            VfxManager mgr = Object.FindFirstObjectByType<VfxManager>();
            if (mgr == null)
            {
                GameObject go = new GameObject("VfxManager");
                Undo.RegisterCreatedObjectUndo(go, "Create VfxManager");
                mgr = go.AddComponent<VfxManager>();
            }

            SerializedObject so = new SerializedObject(mgr);
            so.FindProperty("_vfxConfig").objectReferenceValue = config;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(mgr);
            EditorSceneManager.MarkSceneDirty(mgr.gameObject.scene);
        }

        private static Material GetOrCreateParticleMaterial()
        {
            Texture2D tex = GetOrCreateSoftCircleTexture();

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ParticleMatPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                mat = new Material(shader);
                mat.mainTexture = tex;
                AssetDatabase.CreateAsset(mat, ParticleMatPath);
            }
            else if (mat.mainTexture == null)
            {
                mat.mainTexture = tex;
                EditorUtility.SetDirty(mat);
            }

            return mat;
        }

        private static Texture2D GetOrCreateSoftCircleTexture()
        {
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticleTexPath);
            if (existing != null) return existing;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float maxR = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center) / maxR;
                    float alpha = Mathf.Clamp01(1f - dist * dist);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();

            File.WriteAllBytes(ParticleTexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(ParticleTexPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(ParticleTexPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(ParticleTexPath);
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