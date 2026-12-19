using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Survival;
using SurvivalGame.Systems.Factories;
using SurvivalGame.Systems.Grid;
using SurvivalGame.Systems.Save;
using SurvivalGame.Systems.Time;
using SurvivalGame.Systems.Weather;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click cho Bước 12.2:
    /// 1) Quét toàn bộ ItemDataSO, BuildingDataSO, PetDataSO vào SaveCatalog_Default.asset.
    /// 2) Gắn và nối dây đầy đủ GameSaveManager vào Scene 02_Gameplay.unity.
    /// </summary>
    public static class SaveSystemBuilderEditor
    {
        private const string ConfigFolder = "Assets/_Project/ScriptableObjects/Config";
        private const string CatalogPath = ConfigFolder + "/SaveCatalog_Default.asset";
        private const string GameplayScenePath = "Assets/_Project/Scenes/02_Gameplay.unity";

        [MenuItem("SurvivalGame/Step 12.2 Setup/1. Tạo SaveCatalogSO & Gắn GameSaveManager vào 02_Gameplay")]
        public static void SetupSaveSystem()
        {
            if (!Directory.Exists(ConfigFolder))
            {
                Directory.CreateDirectory(ConfigFolder);
                AssetDatabase.Refresh();
            }

            // 1. Tạo & nạp toàn bộ SO vào SaveCatalog_Default
            SaveCatalogSO catalog = AssetDatabase.LoadAssetAtPath<SaveCatalogSO>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<SaveCatalogSO>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            catalog.items = FindAllAssets<ItemDataSO>();
            catalog.buildings = FindAllAssets<BuildingDataSO>();
            catalog.pets = FindAllAssets<PetDataSO>();
            EditorUtility.SetDirty(catalog);

            // 2. Mở 02_Gameplay và gắn + nối GameSaveManager
            if (!File.Exists(GameplayScenePath))
            {
                Debug.LogWarning($"[Step 12.2 Builder] Không tìm thấy {GameplayScenePath}!");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            string prevScene = SceneManager.GetActiveScene().path;
            Scene gameplay = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            GameSaveManager saveMgr = Object.FindFirstObjectByType<GameSaveManager>();
            if (saveMgr == null)
            {
                GameObject go = new GameObject("GameSaveManager");
                Undo.RegisterCreatedObjectUndo(go, "Create GameSaveManager");
                saveMgr = go.AddComponent<GameSaveManager>();
            }

            SerializedObject so = new SerializedObject(saveMgr);
            so.FindProperty("_saveCatalog").objectReferenceValue = catalog;
            so.FindProperty("_timeManager").objectReferenceValue = Object.FindFirstObjectByType<TimeManager>();
            so.FindProperty("_weatherManager").objectReferenceValue = Object.FindFirstObjectByType<WeatherManager>();
            so.FindProperty("_gridSystem").objectReferenceValue = Object.FindFirstObjectByType<GridSystem>();
            so.FindProperty("_buildingFactory").objectReferenceValue = Object.FindFirstObjectByType<BuildingFactory>();
            so.FindProperty("_playerSurvival").objectReferenceValue = Object.FindFirstObjectByType<PlayerSurvivalController>();
            so.FindProperty("_playerInventory").objectReferenceValue = Object.FindFirstObjectByType<PlayerInventoryController>();
            so.FindProperty("_playerCrafting").objectReferenceValue = Object.FindFirstObjectByType<PlayerCraftingController>();
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(saveMgr);
            EditorSceneManager.SaveScene(gameplay, GameplayScenePath);

            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene) && prevScene != GameplayScenePath)
            {
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Step 12.2 Builder] Hoàn tất! SaveCatalog_Default đã nạp {catalog.items.Count} Items, {catalog.buildings.Count} Buildings, {catalog.pets.Count} Pets và gắn GameSaveManager vào 02_Gameplay!");
        }

        [MenuItem("SurvivalGame/Step 12.2 Setup/2. Mở thư mục chứa file Save JSON (persistentDataPath)")]
        public static void OpenSaveFolder()
        {
            EditorUtility.RevealInFinder(Application.persistentDataPath);
        }

        private static List<T> FindAllAssets<T>() where T : Object
        {
            List<T> list = new List<T>();
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            foreach (string guid in guids)
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) list.Add(asset);
            }
            return list;
        }
    }
}