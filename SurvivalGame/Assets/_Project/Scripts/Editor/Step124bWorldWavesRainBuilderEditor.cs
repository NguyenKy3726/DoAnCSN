using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SurvivalGame.Data;
using SurvivalGame.Systems.Time;
using SurvivalGame.Systems.Vfx;
using SurvivalGame.Systems.Wave;
using SurvivalGame.Systems.Weather;
using SurvivalGame.UI;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click cho Bước 12.4b:
    /// 1) Cập nhật WorldConfig_Default (mốc pha D-15 & Nhiệt độ D-17), WaveConfig_Default (3 đợt 22:00/00:30/03:00),
    ///    NightFogConfig_Default (3 bậc Hoàng hôn) & VfxConfig_Default (hạt mưa 2D).
    /// 2) Sinh Sprite UI_FrostVignette.png, Spr_RainStreak.png & Mat_RainParticle.mat (URP 2D unlit).
    /// 3) Gắn FrostVignette vào GameplayCanvas (sibling 0, raycastTarget=false), nối DayNightLightController & tạo RainVfxSystem.
    /// </summary>
    public static class Step124bWorldWavesRainBuilderEditor
    {
        private const string ConfigFolder = "Assets/_Project/ScriptableObjects/Config";
        private const string UiArtFolder = "Assets/_Project/Art/UI/MineStyle";
        private const string VfxArtFolder = "Assets/_Project/Art/VFX";
        private const string MaterialsFolder = "Assets/_Project/Art/Materials";

        private const string FrostSpritePath = UiArtFolder + "/UI_FrostVignette.png";
        private const string RainStreakPath = VfxArtFolder + "/Spr_RainStreak.png";
        private const string RainMatPath = MaterialsFolder + "/Mat_RainParticle.mat";
        private const string GameplayScenePath = "Assets/_Project/Scenes/02_Gameplay.unity";

        [MenuItem("SurvivalGame/Step 12.4b Setup/1. Cấu hình Pha D-15, Nhiệt độ D-17 (+Frost HUD), Sóng 3 đợt & Hạt mưa 2D")]
        public static void SetupStep124b()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolder(UiArtFolder);
            EnsureFolder(VfxArtFolder);
            EnsureFolder(MaterialsFolder);

            // 1. Cập nhật WorldConfig_Default
            WorldConfigSO worldConfig = FindFirstAsset<WorldConfigSO>();
            if (worldConfig != null)
            {
                worldConfig.dawnHour = 5;
                worldConfig.dayHour = 6;
                worldConfig.duskHour = 17.5f;
                worldConfig.duskStage2Hour = 18.5f;
                worldConfig.duskStage3Hour = 20f;
                worldConfig.nightHour = 22;

                worldConfig.tempChangePerMin = 6.25f;
                worldConfig.tempDayDrainPerMin = 6.25f;
                worldConfig.tempNightDrainPerMin = 12.5f;
                worldConfig.tempHeatRegenPerMin = 18.75f;
                EditorUtility.SetDirty(worldConfig);
            }

            // 2. Cập nhật WaveConfig_Default
            WaveConfigSO waveConfig = FindFirstAsset<WaveConfigSO>();
            if (waveConfig != null)
            {
                waveConfig.useScheduledNightWaves = true;
                waveConfig.waveBaseCount = 2;
                waveConfig.waveCountIncreasePerDay = 2;
                waveConfig.maxSubWavesPerNight = 3;
                waveConfig.subWaveHours = new[] { 22f, 0.5f, 3f };
                waveConfig.dawnCleanupMode = DawnCleanupMode.InstantSunlightKill;
                EditorUtility.SetDirty(waveConfig);
            }

            // 3. Cập nhật NightFogConfig_Default
            NightFogConfigSO fogConfig = AssetDatabase.LoadAssetAtPath<NightFogConfigSO>(ConfigFolder + "/NightFogConfig_Default.asset")
                                      ?? FindFirstAsset<NightFogConfigSO>();
            if (fogConfig != null)
            {
                fogConfig.duskFogOpacity = 0.22f;
                fogConfig.duskStage2FogOpacity = 0.42f;
                fogConfig.duskStage3FogOpacity = 0.68f;
                fogConfig.nightFogOpacity = 1f;
                EditorUtility.SetDirty(fogConfig);
            }

            // 4. Cập nhật VfxConfig_Default
            VfxConfigSO vfxConfig = FindFirstAsset<VfxConfigSO>();
            if (vfxConfig != null)
            {
                vfxConfig.rainEmissionRate = 180f;
                vfxConfig.rainMaxParticles = 450;
                vfxConfig.rainFallSpeed = 16f;
                vfxConfig.rainHorizontalDrift = -3.2f;
                vfxConfig.rainDropSize = new Vector2(0.08f, 0.55f);
                vfxConfig.rainDropColor = new Color(0.76f, 0.89f, 1f, 0.55f);
                vfxConfig.rainSortingOrder = 510;
                EditorUtility.SetDirty(vfxConfig);
            }

            // 5. Sinh Sprite viền sương giá HUD, tia mưa & Material URP 2D
            Sprite frostSprite = EnsureFrostVignetteSprite(FrostSpritePath);
            Sprite rainSprite = EnsureRainStreakSprite(RainStreakPath);
            Material rainMat = EnsureRainMaterial(RainMatPath);

            // 6. Gắn & nối dây trong 02_Gameplay.unity
            if (File.Exists(GameplayScenePath))
            {
                string prevScene = SceneManager.GetActiveScene().path;
                Scene gameplay = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

                TimeManager timeMgr = Object.FindFirstObjectByType<TimeManager>();
                WeatherManager weatherMgr = Object.FindFirstObjectByType<WeatherManager>();
                Camera mainCam = Camera.main ?? Object.FindFirstObjectByType<Camera>();

                // 6.1 Nối TimeManager vào DayNightLightController
                DayNightLightController lightCtrl = Object.FindFirstObjectByType<DayNightLightController>();
                if (lightCtrl != null)
                {
                    SerializedObject lSO = new SerializedObject(lightCtrl);
                    lSO.FindProperty("_timeManager").objectReferenceValue = timeMgr;
                    lSO.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(lightCtrl);
                }

                // 6.2 Tạo/gắn FrostVignette vào sau cùng GameplayCanvas & nối vào SurvivalHudView
                SurvivalHudView hudView = Object.FindFirstObjectByType<SurvivalHudView>();
                Canvas canvas = hudView != null ? hudView.GetComponentInParent<Canvas>() : Object.FindFirstObjectByType<Canvas>();
                if (canvas != null && hudView != null)
                {
                    Image frostImg = EnsureFrostOverlayOnCanvas(canvas, frostSprite);
                    SerializedObject hSO = new SerializedObject(hudView);
                    hSO.FindProperty("_frostOverlayImage").objectReferenceValue = frostImg;
                    hSO.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(hudView);
                }

                // 6.3 Tạo/gắn RainVfxSystem
                RainVfxController rainCtrl = Object.FindFirstObjectByType<RainVfxController>();
                if (rainCtrl == null)
                {
                    GameObject go = new GameObject("RainVfxSystem");
                    Undo.RegisterCreatedObjectUndo(go, "Create RainVfxSystem");
                    rainCtrl = go.AddComponent<RainVfxController>();
                }

                SerializedObject rSO = new SerializedObject(rainCtrl);
                rSO.FindProperty("_vfxConfig").objectReferenceValue = vfxConfig;
                rSO.FindProperty("_rainMaterial").objectReferenceValue = rainMat;
                rSO.FindProperty("_rainStreakSprite").objectReferenceValue = rainSprite;
                rSO.FindProperty("_mainCamera").objectReferenceValue = mainCam;
                rSO.FindProperty("_weatherManager").objectReferenceValue = weatherMgr;
                rSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(rainCtrl);

                EditorSceneManager.SaveScene(gameplay, GameplayScenePath);

                if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene) && prevScene != GameplayScenePath)
                    EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Step 12.4b Builder] Hoàn tất! Đã đồng bộ Pha D-15 (3 bậc Hoàng hôn), Nhiệt độ D-17 (+viền sương giá HUD), Sóng 3 đợt (22:00/00:30/03:00) & RainVfxSystem!");
        }

        [MenuItem("SurvivalGame/Step 12.4b Setup/2. In bảng kiểm chứng số lượng Zombie Đêm 1 - 7")]
        public static void PrintWaveFormulaCheck()
        {
            WaveConfigSO cfg = FindFirstAsset<WaveConfigSO>();
            if (cfg == null)
            {
                Debug.LogWarning("[Step 12.4b] Chưa tìm thấy WaveConfigSO!");
                return;
            }

            for (int day = 1; day <= 7; day++)
            {
                int total = cfg.GetTotalZombiesForDay(day);
                int[] waves = cfg.GetSubWaveCountsForDay(day);
                Debug.Log($"[Wave Check] Ngày {day}: N={total}, W={waves.Length} -> [{string.Join(", ", waves)}]");
            }
        }

        private static Image EnsureFrostOverlayOnCanvas(Canvas canvas, Sprite frostSprite)
        {
            Transform existing = canvas.transform.Find("FrostVignette");
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject("FrostVignette", typeof(RectTransform));
                go.layer = LayerMask.NameToLayer("UI");
                go.transform.SetParent(canvas.transform, false);
                Undo.RegisterCreatedObjectUndo(go, "Create FrostVignette");
            }

            // Đặt sau cùng (dưới HUD & các bảng) để không bao giờ che mờ nút bấm
            go.transform.SetAsFirstSibling();

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            if (!go.TryGetComponent(out Image img))
                img = go.AddComponent<Image>();

            img.sprite = frostSprite;
            img.type = Image.Type.Simple;
            img.color = new Color(0.68f, 0.88f, 1f, 0f);
            img.raycastTarget = false;
            img.enabled = false;
            EditorUtility.SetDirty(go);
            return img;
        }

        private static Sprite EnsureFrostVignetteSprite(string path)
        {
            const int w = 256;
            const int h = 144;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);

            for (int y = 0; y < h; y++)
            {
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx * 0.9f + ny * ny * 1.1f);
                    float edge = Mathf.Clamp01((dist - 0.62f) / 0.72f);
                    float frostNoise = 0.82f + 0.18f * Mathf.PerlinNoise(x * 0.09f, y * 0.09f);
                    float alpha = Mathf.Pow(edge, 1.8f) * frostNoise;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha)));
                }
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.filterMode = FilterMode.Bilinear;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite EnsureRainStreakSprite(string path)
        {
            const int w = 8;
            const int h = 32;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                float verticalFade = Mathf.Sin(v * Mathf.PI);
                for (int x = 0; x < w; x++)
                {
                    float centerDist = Mathf.Abs(x - (w - 1) * 0.5f) / (w * 0.5f);
                    float alpha = Mathf.Clamp01(1f - centerDist) * verticalFade;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.filterMode = FilterMode.Bilinear;
                imp.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Material EnsureRainMaterial(string path)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                         ?? Shader.Find("Sprites/Default");

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
            }

            return mat;
        }

        private static T FindFirstAsset<T>() where T : Object
        {
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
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