using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Systems.Grid;
using SurvivalGame.Systems.Weather;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click gắn và nối dây đầy đủ ResourceRespawnManager vào Scene 02_Gameplay.unity.
    /// </summary>
    public static class ResourceRespawnBuilderEditor
    {
        private const string ConfigFolder = "Assets/_Project/ScriptableObjects/Config";
        private const string GameplayScenePath = "Assets/_Project/Scenes/02_Gameplay.unity";

        [MenuItem("SurvivalGame/Step 12.3c Setup/4. Gắn & Nối dây ResourceRespawnManager (Mọc ngẫu nhiên ngoài vùng bo kín)")]
        public static void SetupResourceRespawnManager()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (!File.Exists(GameplayScenePath))
            {
                Debug.LogWarning($"[ResourceRespawnBuilder] Không tìm thấy {GameplayScenePath}!");
                return;
            }

            string prevScene = SceneManager.GetActiveScene().path;
            Scene gameplay = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            ResourceRespawnManager mgr = Object.FindFirstObjectByType<ResourceRespawnManager>();
            if (mgr == null)
            {
                GameObject go = new GameObject("ResourceRespawnManager");
                Undo.RegisterCreatedObjectUndo(go, "Create ResourceRespawnManager");
                mgr = go.AddComponent<ResourceRespawnManager>();
            }

            WorldConfigSO worldConfig = FindFirstAsset<WorldConfigSO>();
            IslandTerrainConfigSO terrainConfig = AssetDatabase.LoadAssetAtPath<IslandTerrainConfigSO>(ConfigFolder + "/IslandTerrainConfig_Default.asset")
                                               ?? FindFirstAsset<IslandTerrainConfigSO>();
            WorldMapPopulationConfigSO popConfig = AssetDatabase.LoadAssetAtPath<WorldMapPopulationConfigSO>(ConfigFolder + "/WorldMapPopulationConfig_Default.asset")
                                                ?? FindFirstAsset<WorldMapPopulationConfigSO>();

            GridSystem gridSystem = Object.FindFirstObjectByType<GridSystem>();
            TerritoryFloodFill floodFill = Object.FindFirstObjectByType<TerritoryFloodFill>();
            PlayerController player = Object.FindFirstObjectByType<PlayerController>();

            Tilemap groundTm = null;
            UnityEngine.Grid grid = Object.FindFirstObjectByType<UnityEngine.Grid>();
            if (grid != null)
            {
                Transform tr = grid.transform.Find("GroundTilemap");
                if (tr != null) groundTm = tr.GetComponent<Tilemap>();
            }

            SerializedObject so = new SerializedObject(mgr);
            so.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            so.FindProperty("_terrainConfig").objectReferenceValue = terrainConfig;
            so.FindProperty("_populationConfig").objectReferenceValue = popConfig;
            so.FindProperty("_gridSystem").objectReferenceValue = gridSystem;
            so.FindProperty("_territoryFloodFill").objectReferenceValue = floodFill;
            so.FindProperty("_groundTilemap").objectReferenceValue = groundTm;
            so.FindProperty("_playerTransform").objectReferenceValue = player != null ? player.transform : null;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(mgr);
            EditorSceneManager.SaveScene(gameplay, GameplayScenePath);

            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene) && prevScene != GameplayScenePath)
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);

            AssetDatabase.SaveAssets();
            Debug.Log("[ResourceRespawnBuilder] Hoàn tất! Đã gắn & nối dây ResourceRespawnManager vào 02_Gameplay.unity.");
        }

        private static T FindFirstAsset<T>() where T : Object
        {
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }
    }
}