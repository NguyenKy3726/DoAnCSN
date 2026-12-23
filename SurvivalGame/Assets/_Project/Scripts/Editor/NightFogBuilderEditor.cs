using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Systems.Time;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click thiết lập Hệ thống Sương mù Ban đêm trên 02_Gameplay:
    /// 1) Sinh Sprite nền trắng 4x4 (PPU=4 -> 1x1 đơn vị), Material Mat_NightFogOfWar2D & NightFogConfig_Default.asset.
    /// 2) Gắn NightFogSystem (NightFogController) vào 02_Gameplay.unity và tự nối toàn bộ tham chiếu.
    /// </summary>
    public static class NightFogBuilderEditor
    {
        private const string ConfigFolder = "Assets/_Project/ScriptableObjects/Config";
        private const string MaterialsFolder = "Assets/_Project/Art/Materials";
        private const string VfxArtFolder = "Assets/_Project/Art/VFX";

        private const string ConfigPath = ConfigFolder + "/NightFogConfig_Default.asset";
        private const string MaterialPath = MaterialsFolder + "/Mat_NightFogOfWar2D.mat";
        private const string WhiteSpritePath = VfxArtFolder + "/Spr_FogWhiteUnit.png";
        private const string GameplayScenePath = "Assets/_Project/Scenes/02_Gameplay.unity";
        private const string FogShaderName = "SurvivalGame/NightFogOfWar2D";

        [MenuItem("SurvivalGame/Night Fog Setup/1. Tạo NightFogConfigSO, Material & Gắn Sương mù Ban đêm vào 02_Gameplay")]
        public static void BuildNightFogSystem()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolder(ConfigFolder);
            EnsureFolder(MaterialsFolder);
            EnsureFolder(VfxArtFolder);

            Shader fogShader = Shader.Find(FogShaderName);
            if (fogShader == null)
            {
                Debug.LogError($"[NightFogBuilder] Không tìm thấy Shader '{FogShaderName}'! Hãy kiểm tra file Assets/_Project/Art/Shaders/NightFogOfWar2D.shader.");
                return;
            }

            // 1. Tạo Sprite trắng 4x4 (PPU = 4 => kích thước đúng 1x1 world unit)
            Sprite whiteSprite = EnsureUnitWhiteSprite(WhiteSpritePath);

            // 2. Tạo Material dùng Shader NightFogOfWar2D
            Material fogMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (fogMat == null)
            {
                fogMat = new Material(fogShader);
                AssetDatabase.CreateAsset(fogMat, MaterialPath);
            }
            else if (fogMat.shader != fogShader)
            {
                fogMat.shader = fogShader;
                EditorUtility.SetDirty(fogMat);
            }

            // 3. Tạo NightFogConfig_Default.asset (Zero-Hardcode)
            NightFogConfigSO config = AssetDatabase.LoadAssetAtPath<NightFogConfigSO>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<NightFogConfigSO>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }
            EditorUtility.SetDirty(config);

            // 4. Mở 02_Gameplay và gắn NightFogController
            if (!File.Exists(GameplayScenePath))
            {
                Debug.LogWarning($"[NightFogBuilder] Không tìm thấy {GameplayScenePath}!");
                return;
            }

            string prevScene = SceneManager.GetActiveScene().path;
            Scene gameplay = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            NightFogController fogCtrl = Object.FindFirstObjectByType<NightFogController>();
            if (fogCtrl == null)
            {
                GameObject go = new GameObject("NightFogSystem");
                Undo.RegisterCreatedObjectUndo(go, "Create NightFogSystem");
                fogCtrl = go.AddComponent<NightFogController>();
            }

            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            TimeManager timeMgr = Object.FindFirstObjectByType<TimeManager>();
            Camera mainCam = Camera.main ?? Object.FindFirstObjectByType<Camera>();

            SerializedObject so = new SerializedObject(fogCtrl);
            so.FindProperty("_config").objectReferenceValue = config;
            so.FindProperty("_fogMaterialTemplate").objectReferenceValue = fogMat;
            so.FindProperty("_whitePixelSprite").objectReferenceValue = whiteSprite;
            so.FindProperty("_mainCamera").objectReferenceValue = mainCam;
            so.FindProperty("_playerTransform").objectReferenceValue = player != null ? player.transform : null;
            so.FindProperty("_timeManager").objectReferenceValue = timeMgr;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Chỉnh nhẹ ánh sáng đêm của DayNightLightController để vùng nhìn rõ trong sương không bị quá tối đen
            DayNightLightController lightCtrl = Object.FindFirstObjectByType<DayNightLightController>();
            if (lightCtrl != null)
            {
                SerializedObject lSO = new SerializedObject(lightCtrl);
                lSO.FindProperty("_nightIntensity").floatValue = 0.42f;
                lSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(lightCtrl);
            }

            EditorUtility.SetDirty(fogCtrl);
            EditorSceneManager.SaveScene(gameplay, GameplayScenePath);

            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene) && prevScene != GameplayScenePath)
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = config;
            EditorGUIUtility.PingObject(config);
            Debug.Log("[NightFogBuilder] Hoàn tất! Đã dựng hệ thống Sương mù Ban đêm che tuyệt đối & gắn vào 02_Gameplay!");
        }

        private static Sprite EnsureUnitWhiteSprite(string path)
        {
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            const int s = 4;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply();

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = s;
                imp.filterMode = FilterMode.Point;
                imp.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void EnsureFolder(string path)
        {
            if (!Directory.Exists(path)) { Directory.CreateDirectory(path); AssetDatabase.Refresh(); }
        }
    }
}