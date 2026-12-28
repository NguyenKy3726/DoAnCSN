using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SurvivalGame.Data;
using SurvivalGame.Gameplay;
using SurvivalGame.Gameplay.Animals;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Enemies;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Gameplay.Resources;
using SurvivalGame.UI;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click cho Bước 12.5a:
    /// 1) Đồng bộ WorldConfig_Default: Choáng giảm 40% tốc độ (chạy, đánh, tương tác, đặt công trình) & Thanh HP hiện 4 giây.
    /// 2) Nối WorldConfigSO cho Player.prefab, Zombie_Normal.prefab, 6 Prefab Động vật & toàn bộ thú trên 02_Gameplay.
    /// 3) Đảm bảo ResourceNode tuyệt đối KHÔNG gắn WorldHealthBar2D (chỉ Công trình có máu, Thú và Zombie hiện thanh HP 4s khi bị đánh).
    /// 4) Mở rộng nhẹ khung UpgradePanel (488x360, tọa độ chẵn 1080p) trên 02_Gameplay để hiển thị trọn vẹn 3 dòng chỉ số chiến đấu T1->T6.
    /// </summary>
    public static class Step125aCombatHpBarUpgradeBuilderEditor
    {
        private const string SoConfig = "Assets/_Project/ScriptableObjects/Config";
        private const string SoItems = "Assets/_Project/ScriptableObjects/Items";
        private const string SoTools = SoItems + "/Tools";
        private const string SoKits = SoItems + "/BuildingKits";
        private const string PrefabsAnimals = "Assets/_Project/Prefabs/Animals";
        private const string PrefabsBuildings = "Assets/_Project/Prefabs/Buildings";
        private const string PrefabsEntities = "Assets/_Project/Prefabs/Entities";
        private const string PrefabsWorld = "Assets/_Project/Prefabs/World";
        private const string GameplayScenePath = "Assets/_Project/Scenes/02_Gameplay.unity";

        [MenuItem("SurvivalGame/Step 12.5a Setup/1. Đồng bộ Choáng Giảm 40% Tốc, Thanh HP 4s (Công trình-Thú-Zombie) & Bảng Nâng cấp")]
        public static void SetupStep125a()
        {
            if (Application.isPlaying)
            {
                Debug.LogWarning("[Step 12.5a] Hãy tắt Play Mode trước khi chạy công cụ cài đặt!");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            // 1. Đồng bộ WorldConfig_Default (Zero-Hardcode)
            WorldConfigSO worldConfig = EnsureWorldConfig();

            // 2. Nối Player, Zombie, 6 Prefab Động vật & Prefab Công trình có máu
            WirePlayerPrefab(worldConfig);
            WireZombiePrefab(worldConfig);
            int animalPrefabsWired = WireAllAnimalPrefabs(worldConfig);
            int buildingPrefabsChecked = EnsureHealthBuildingsConfigured(worldConfig);
            EnsureNoHealthBarOnResourcePrefabs();

            // 3. Cập nhật Scene 02_Gameplay (70 thú trên đảo + Player + khung UpgradePanel 488x360 chẵn)
            int sceneAnimalsWired = WireGameplayScene(worldConfig);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[Step 12.5a Builder] HOÀN TẤT! Choáng giảm 40% tốc (chạy/đánh/tương tác/xây), Thanh HP 4s trên đầu (6 Prefab Thú={animalPrefabsWired}, Thú trên map={sceneAnimalsWired}, Công trình={buildingPrefabsChecked}, Zombie=OK; ResourceNode=0) & nâng cấp khung UpgradePanel 488x360!");
        }

        [MenuItem("SurvivalGame/Step 12.5a Setup/2. Cấp bộ đồ Test 12.5a (Thịt sống test Choáng 40%, Kiếm, Cờ lê, Tháp T1 & Khoáng sản) khi Play")]
        public static void GrantStep125aTestKitInPlayMode()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[Step 12.5a Test] Hãy bấm Play ở 02_Gameplay trước rồi mới bấm lệnh này!");
                return;
            }

            PlayerInventoryController inv = Object.FindFirstObjectByType<PlayerInventoryController>();
            if (inv == null || inv.Model == null) return;

            AddItem(inv.Model, SoItems + "/Item_RawMeat.asset", 5);
            AddItem(inv.Model, SoItems + "/Item_DirtyWater.asset", 3);
            AddItem(inv.Model, SoItems + "/Item_Bandage.asset", 5);
            AddItem(inv.Model, SoTools + "/Tool_IronSword.asset", 1);
            AddItem(inv.Model, SoTools + "/Tool_IronAxe.asset", 1);
            AddItem(inv.Model, SoTools + "/Tool_Wrench.asset", 1);
            AddItem(inv.Model, SoKits + "/Kit_Wall_T1.asset", 4);
            AddItem(inv.Model, SoKits + "/Kit_TeslaTower_T1.asset", 2);
            AddItem(inv.Model, SoKits + "/Kit_CannonTower_T1.asset", 2);
            AddItem(inv.Model, SoKits + "/Kit_PowerTower_P1.asset", 2);
            AddItem(inv.Model, SoItems + "/Item_Stone.asset", 30);
            AddItem(inv.Model, SoItems + "/Item_Coal.asset", 40);
            AddItem(inv.Model, SoItems + "/Item_IronOre.asset", 40);
            AddItem(inv.Model, SoItems + "/Item_SilverOre.asset", 40);
            AddItem(inv.Model, SoItems + "/Item_GoldOre.asset", 40);
            AddItem(inv.Model, SoItems + "/Item_Diamond.asset", 30);

            Debug.Log("[Step 12.5a Test] Đã cấp Thịt sống / Nước bẩn (test Choáng giảm 40% tốc), Kiếm/Rìu/Cờ lê, Tường/Tháp T1 & nguyên liệu nâng cấp!");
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
                cfg.stunSlowPercent = 0.40f;
                cfg.entityHpBarVisibleSeconds = 4.0f;
                EditorUtility.SetDirty(cfg);
            }

            return cfg;
        }

        private static void WirePlayerPrefab(WorldConfigSO worldConfig)
        {
            string path = PrefabsEntities + "/Player.prefab";
            if (!File.Exists(path)) return;

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) return;

            try
            {
                if (root.TryGetComponent(out PlayerController pc))
                {
                    WirePlayerController(pc, worldConfig);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WirePlayerController(PlayerController pc, WorldConfigSO worldConfig)
        {
            if (pc == null) return;

            SerializedObject so = new SerializedObject(pc);
            if (worldConfig != null)
                so.FindProperty("_worldConfig").objectReferenceValue = worldConfig;

            Transform visualRoot = so.FindProperty("_visualRoot").objectReferenceValue as Transform;
            if (visualRoot == null)
                visualRoot = pc.transform.Find("VisualRoot");

            if (visualRoot != null)
            {
                so.FindProperty("_visualRoot").objectReferenceValue = visualRoot;
                Transform leftHand = visualRoot.Find("LeftHand");
                Transform rightHand = visualRoot.Find("RightHand");
                Transform bodyVis = visualRoot.Find("BodyVisual");

                if (leftHand != null) so.FindProperty("_leftHand").objectReferenceValue = leftHand;
                if (rightHand != null) so.FindProperty("_rightHand").objectReferenceValue = rightHand;
                if (bodyVis != null && bodyVis.TryGetComponent(out SpriteRenderer bodySr))
                    so.FindProperty("_bodyRenderer").objectReferenceValue = bodySr;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pc);
        }

        private static void WireZombiePrefab(WorldConfigSO worldConfig)
        {
            string path = PrefabsEntities + "/Zombie_Normal.prefab";
            if (!File.Exists(path) || worldConfig == null) return;

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) return;

            try
            {
                if (root.TryGetComponent(out BaseZombie z))
                {
                    SerializedObject so = new SerializedObject(z);
                    so.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static int WireAllAnimalPrefabs(WorldConfigSO worldConfig)
        {
            if (!Directory.Exists(PrefabsAnimals) || worldConfig == null) return 0;

            string[] files = Directory.GetFiles(PrefabsAnimals, "*.prefab", SearchOption.TopDirectoryOnly);
            int count = 0;

            for (int i = 0; i < files.Length; i++)
            {
                string path = files[i].Replace("\\", "/");
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;

                try
                {
                    if (root.TryGetComponent(out BaseAnimal animal))
                    {
                        SerializedObject so = new SerializedObject(animal);
                        so.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        count++;
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            return count;
        }

        private static int EnsureHealthBuildingsConfigured(WorldConfigSO worldConfig)
        {
            if (!Directory.Exists(PrefabsBuildings) || worldConfig == null) return 0;

            string[] files = Directory.GetFiles(PrefabsBuildings, "*.prefab", SearchOption.TopDirectoryOnly);
            int count = 0;

            for (int i = 0; i < files.Length; i++)
            {
                string path = files[i].Replace("\\", "/");
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;

                try
                {
                    if (root.TryGetComponent(out BaseBuilding building))
                    {
                        SerializedObject so = new SerializedObject(building);
                        if (so.FindProperty("_worldConfig").objectReferenceValue == null)
                        {
                            so.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
                            so.ApplyModifiedPropertiesWithoutUndo();
                            PrefabUtility.SaveAsPrefabAsset(root, path);
                        }
                        count++;
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            return count;
        }

        private static void EnsureNoHealthBarOnResourcePrefabs()
        {
            if (!Directory.Exists(PrefabsWorld)) return;

            string[] files = Directory.GetFiles(PrefabsWorld, "Resource_*.prefab", SearchOption.TopDirectoryOnly);
            for (int i = 0; i < files.Length; i++)
            {
                string path = files[i].Replace("\\", "/");
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;

                try
                {
                    if (root.TryGetComponent(out WorldHealthBar2D strayBar))
                    {
                        Object.DestroyImmediate(strayBar, true);
                        Transform barChild = root.transform.Find("WorldHpBarRoot");
                        if (barChild != null) Object.DestroyImmediate(barChild.gameObject, true);
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        private static int WireGameplayScene(WorldConfigSO worldConfig)
        {
            if (!File.Exists(GameplayScenePath)) return 0;

            string prevScene = SceneManager.GetActiveScene().path;
            Scene gameplay = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            PlayerController scenePlayer = Object.FindFirstObjectByType<PlayerController>();
            if (scenePlayer != null)
                WirePlayerController(scenePlayer, worldConfig);

            BaseAnimal[] sceneAnimals = Object.FindObjectsByType<BaseAnimal>(FindObjectsSortMode.None);
            int animalCount = 0;
            for (int i = 0; i < sceneAnimals.Length; i++)
            {
                if (sceneAnimals[i] == null) continue;
                SerializedObject so = new SerializedObject(sceneAnimals[i]);
                so.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(sceneAnimals[i]);
                animalCount++;
            }

            // Đảm bảo các mỏ tài nguyên trên đảo tuyệt đối không gắn thanh HP
            ResourceNode[] nodes = Object.FindObjectsByType<ResourceNode>(FindObjectsSortMode.None);
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] != null && nodes[i].TryGetComponent(out WorldHealthBar2D stray))
                {
                    Object.DestroyImmediate(stray);
                    Transform barChild = nodes[i].transform.Find("WorldHpBarRoot");
                    if (barChild != null) Object.DestroyImmediate(barChild.gameObject);
                }
            }

            // Mở rộng nhẹ khung UpgradePanel (488x360 — số nguyên chẵn 1080p) để chứa thoáng 3 dòng so sánh chỉ số T1->T6
            UpgradePanelView upgView = Object.FindFirstObjectByType<UpgradePanelView>();
            if (upgView != null)
            {
                SerializedObject vSO = new SerializedObject(upgView);
                GameObject panelRoot = vSO.FindProperty("_panelRoot").objectReferenceValue as GameObject;
                TMP_Text statsText = vSO.FindProperty("_statsCompareText").objectReferenceValue as TMP_Text;

                if (panelRoot != null && panelRoot.TryGetComponent(out RectTransform panelRt))
                {
                    panelRt.sizeDelta = new Vector2(488f, 360f);

                    if (statsText != null)
                    {
                        statsText.fontSize = 15f;
                        RectTransform stRt = statsText.rectTransform;
                        stRt.anchorMin = new Vector2(0f, 1f);
                        stRt.anchorMax = new Vector2(1f, 1f);
                        stRt.pivot = new Vector2(0.5f, 1f);
                        stRt.offsetMin = new Vector2(18f, -144f);
                        stRt.offsetMax = new Vector2(-18f, -52f);
                    }

                    Transform matBox = panelRoot.transform.Find("MaterialsBox");
                    if (matBox != null && matBox.TryGetComponent(out RectTransform matRt))
                    {
                        matRt.anchorMin = Vector2.zero;
                        matRt.anchorMax = Vector2.one;
                        matRt.offsetMin = new Vector2(18f, 74f);
                        matRt.offsetMax = new Vector2(-18f, -152f);
                    }

                    Transform btnRow = panelRoot.transform.Find("ButtonsRow");
                    if (btnRow != null && btnRow.TryGetComponent(out RectTransform btnRt))
                    {
                        btnRt.sizeDelta = new Vector2(452f, 44f);
                        btnRt.anchoredPosition = new Vector2(0f, 16f);
                    }

                    EditorUtility.SetDirty(panelRoot);
                }

                EditorUtility.SetDirty(upgView);
            }

            EditorSceneManager.SaveScene(gameplay, GameplayScenePath);

            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene) && prevScene != GameplayScenePath)
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);

            return animalCount;
        }

        private static void AddItem(InventoryModel model, string path, int qty)
        {
            ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(path);
            if (item != null) model.AddItem(item, qty);
        }
    }
}

