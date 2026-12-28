using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Animals;
using SurvivalGame.Gameplay.Resources;
using SurvivalGame.Systems.Grid;
using SurvivalGame.Systems.Save;
using SurvivalGame.Systems.Weather;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click cho Bước 12.5c (Đóng băng 100% logic dự án trước khi chuyển sang Bước 13 Đồ họa):
    /// 1) Đồng bộ thông số tái sinh 70 Động vật sau cơn mưa trong WorldConfig_Default (Zero-Hardcode).
    /// 2) Nạp đầy đủ 13 Prefab Mỏ tài nguyên & 6 Prefab Động vật vào SaveCatalog_Default.asset để Save/Load JSON
    ///    bảo toàn chính xác mỏ đã dọn, cây trồng từ Sapling và trạng thái săn bắt thú hoang.
    /// 3) Nối dây đầy đủ ResourceRespawnManager & GameSaveManager (TerritoryFloodFill, WorldMapPopulationConfig) trên 02_Gameplay.
    /// </summary>
    public static class Step125cEcosystemSaveBuilderEditor
    {
        private const string SoConfig = "Assets/_Project/ScriptableObjects/Config";
        private const string PrefabsWorld = "Assets/_Project/Prefabs/World";
        private const string PrefabsAnimals = "Assets/_Project/Prefabs/Animals";
        private const string GameplayScenePath = "Assets/_Project/Scenes/02_Gameplay.unity";

        [MenuItem("SurvivalGame/Step 12.5c Setup/1. Đồng bộ Tái sinh 70 Động vật sau Mưa & Save-Load Mỏ Tài nguyên (SaveCatalog)")]
        public static void SetupStep125c()
        {
            if (Application.isPlaying)
            {
                Debug.LogWarning("[Step 12.5c] Hãy tắt Play Mode trước khi chạy công cụ cài đặt!");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            // 1. Đồng bộ WorldConfig_Default
            WorldConfigSO worldConfig = EnsureWorldConfig();

            // 2. Đồng bộ SaveCatalog_Default (Items + Buildings + Pets + 13 Resource Prefabs + 6 Animal Prefabs)
            SaveCatalogSO catalog = RefreshFullSaveCatalog(out int resCount, out int aniCount);

            // 3. Nối dây ResourceRespawnManager & GameSaveManager trên 02_Gameplay.unity
            WireGameplaySceneManagers(worldConfig, catalog);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Step 12.5c Builder] HOÀN TẤT KHÓA SỔ 100% LOGIC! Đã đồng bộ Tái sinh 70 Động vật sau Mưa & SaveCatalog_Default ({resCount} Prefab Tài nguyên, {aniCount} Prefab Động vật) cho JSON Save/Load!");
        }

        [MenuItem("SurvivalGame/Step 12.5c Setup/2. Test Nhanh Tạnh Mưa (Nạp đầy Hồ + Mọc lại Tài nguyên + Tái sinh Thú hoang ngay khi Play)")]
        public static void SimulateRainEndedInPlayMode()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[Step 12.5c Test] Hãy bấm Play ở 02_Gameplay, thử chặt vài cây & săn vài con thú rồi bấm lệnh này!");
                return;
            }

            if (LakeWaterManager.Instance != null)
                LakeWaterManager.Instance.RefillAllLakes();

            GameEvents.RaiseRainEnded();
            Debug.Log("[Step 12.5c Test] Đã giả lập sự kiện Tạnh Mưa (OnRainEnded) -> Hồ nước đầy 100%, mỏ tài nguyên & thú đã săn vừa tái sinh ngoài vùng bo kín!");
        }

        // ==================== CHI TIẾT CÀI ĐẶT ====================

        private static WorldConfigSO EnsureWorldConfig()
        {
            WorldConfigSO cfg = AssetDatabase.LoadAssetAtPath<WorldConfigSO>(SoConfig + "/WorldConfig_Default.asset");
            if (cfg == null)
            {
                string[] guids = AssetDatabase.FindAssets("t:WorldConfigSO");
                if (guids.Length > 0)
                    cfg = AssetDatabase.LoadAssetAtPath<WorldConfigSO>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }

            if (cfg != null)
            {
                cfg.animalRespawnMinPlayerDistance = 7.5f;
                cfg.animalRespawnMaxAttempts = 50;
                EditorUtility.SetDirty(cfg);
            }

            return cfg;
        }

        public static SaveCatalogSO RefreshFullSaveCatalog(out int resCount, out int aniCount)
        {
            string path = SoConfig + "/SaveCatalog_Default.asset";
            SaveCatalogSO catalog = AssetDatabase.LoadAssetAtPath<SaveCatalogSO>(path);
            if (catalog == null)
            {
                if (!Directory.Exists(SoConfig))
                    Directory.CreateDirectory(SoConfig);
                catalog = ScriptableObject.CreateInstance<SaveCatalogSO>();
                AssetDatabase.CreateAsset(catalog, path);
            }

            catalog.items = FindAllAssets<ItemDataSO>();
            catalog.buildings = FindAllAssets<BuildingDataSO>();
            catalog.pets = FindAllAssets<PetDataSO>();

            catalog.resourcePrefabs = new List<ResourcePrefabEntry>();
            if (Directory.Exists(PrefabsWorld))
            {
                string[] resFiles = Directory.GetFiles(PrefabsWorld, "Resource_*.prefab", SearchOption.TopDirectoryOnly);
                for (int i = 0; i < resFiles.Length; i++)
                {
                    string assetPath = resFiles[i].Replace("\\", "/");
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                    if (prefab != null &&
                        prefab.TryGetComponent(out ResourceNode rn) &&
                        rn.NodeData != null &&
                        !string.IsNullOrEmpty(rn.NodeData.nodeId))
                    {
                        catalog.resourcePrefabs.Add(new ResourcePrefabEntry
                        {
                            nodeId = rn.NodeData.nodeId,
                            prefab = prefab
                        });
                    }
                }
            }

            catalog.animalPrefabs = new List<AnimalPrefabEntry>();
            if (Directory.Exists(PrefabsAnimals))
            {
                string[] aniFiles = Directory.GetFiles(PrefabsAnimals, "Animal_*.prefab", SearchOption.TopDirectoryOnly);
                for (int i = 0; i < aniFiles.Length; i++)
                {
                    string assetPath = aniFiles[i].Replace("\\", "/");
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                    if (prefab != null &&
                        prefab.TryGetComponent(out BaseAnimal ba) &&
                        ba.Data != null &&
                        !string.IsNullOrEmpty(ba.Data.animalId))
                    {
                        catalog.animalPrefabs.Add(new AnimalPrefabEntry
                        {
                            animalId = ba.Data.animalId,
                            prefab = prefab
                        });
                    }
                }
            }

            resCount = catalog.resourcePrefabs.Count;
            aniCount = catalog.animalPrefabs.Count;

            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static void WireGameplaySceneManagers(WorldConfigSO worldConfig, SaveCatalogSO catalog)
        {
            if (!File.Exists(GameplayScenePath)) return;

            string prevScene = SceneManager.GetActiveScene().path;
            Scene gameplay = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            GridSystem gridSystem = Object.FindFirstObjectByType<GridSystem>();
            TerritoryFloodFill floodFill = Object.FindFirstObjectByType<TerritoryFloodFill>();
            IslandTerrainConfigSO terrainCfg = AssetDatabase.LoadAssetAtPath<IslandTerrainConfigSO>(SoConfig + "/IslandTerrainConfig_Default.asset");
            WorldMapPopulationConfigSO popCfg = AssetDatabase.LoadAssetAtPath<WorldMapPopulationConfigSO>(SoConfig + "/WorldMapPopulationConfig_Default.asset");

            ResourceRespawnManager respawnMgr = Object.FindFirstObjectByType<ResourceRespawnManager>();
            if (respawnMgr != null)
            {
                SerializedObject rSO = new SerializedObject(respawnMgr);
                if (worldConfig != null) rSO.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
                if (terrainCfg != null) rSO.FindProperty("_terrainConfig").objectReferenceValue = terrainCfg;
                if (popCfg != null) rSO.FindProperty("_populationConfig").objectReferenceValue = popCfg;
                if (gridSystem != null) rSO.FindProperty("_gridSystem").objectReferenceValue = gridSystem;
                if (floodFill != null) rSO.FindProperty("_territoryFloodFill").objectReferenceValue = floodFill;
                rSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(respawnMgr);
            }

            GameSaveManager saveMgr = Object.FindFirstObjectByType<GameSaveManager>();
            if (saveMgr != null)
            {
                SerializedObject sSO = new SerializedObject(saveMgr);
                if (catalog != null) sSO.FindProperty("_saveCatalog").objectReferenceValue = catalog;
                if (gridSystem != null) sSO.FindProperty("_gridSystem").objectReferenceValue = gridSystem;
                if (floodFill != null) sSO.FindProperty("_territoryFloodFill").objectReferenceValue = floodFill;
                sSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(saveMgr);
            }

            EditorSceneManager.SaveScene(gameplay, GameplayScenePath);

            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene) && prevScene != GameplayScenePath)
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
        }

        private static List<T> FindAllAssets<T>() where T : Object
        {
            List<T> list = new List<T>();
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            for (int i = 0; i < guids.Length; i++)
            {
                T a = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (a != null) list.Add(a);
            }
            return list;
        }
    }
}

