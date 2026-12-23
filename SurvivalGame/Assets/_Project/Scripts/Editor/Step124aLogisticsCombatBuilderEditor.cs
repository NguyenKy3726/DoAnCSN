using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Survival;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click cho Bước 12.4a:
    /// 1) Nối dữ liệu Flyweight cho Building_Toilet (+1 Item_Poo), Building_Campfire (7 ngày, 1 Gỗ, Thịt sống -> Thịt chín),
    ///    Building_Torch (cháy vĩnh viễn) và Item_Bandage (+5% MaxHP động).
    /// 2) Gắn _itemDropPrefab vào Prefab Campfire/Toilet & các instance sẵn có trong 02_Gameplay.unity.
    /// 3) Cấp nhanh bộ vật phẩm Test 12.4a khi đang Play.
    /// </summary>
    public static class Step124aLogisticsCombatBuilderEditor
    {
        private const string SoItems = "Assets/_Project/ScriptableObjects/Items";
        private const string SoTools = SoItems + "/Tools";
        private const string SoEquip = SoItems + "/Equipment";
        private const string SoKits = SoItems + "/BuildingKits";
        private const string SoBuildings = "Assets/_Project/ScriptableObjects/Buildings";
        private const string PrefabsBuildings = "Assets/_Project/Prefabs/Buildings";
        private const string GameplayScenePath = "Assets/_Project/Scenes/02_Gameplay.unity";

        [MenuItem("SurvivalGame/Step 12.4a Setup/1. Cấu hình SO & Prefab (Toilet Poo, Campfire 7 ngày, Torch, Bandage 5%)")]
        public static void ConfigureStep124aAssets()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            ItemDataSO wood = FindItemByPathOrId(SoItems + "/Item_Wood.asset", "wood");
            ItemDataSO poo = FindItemByPathOrId(SoItems + "/Item_Poo.asset", "poo");
            ItemDataSO rawMeat = FindItemByPathOrId(SoItems + "/Item_RawMeat.asset", "raw_meat");
            ItemDataSO cookedMeat = FindItemByPathOrId(SoItems + "/Item_CookedMeat.asset", "cooked_meat");
            ItemDataSO bandage = FindItemByPathOrId(SoItems + "/Item_Bandage.asset", "bandage");

            BuildingDataSO toiletData = FindBuildingByPathOrId(SoBuildings + "/Building_Toilet.asset", "toilet");
            BuildingDataSO campfireData = FindBuildingByPathOrId(SoBuildings + "/Building_Campfire.asset", "campfire");
            BuildingDataSO torchData = FindBuildingByPathOrId(SoBuildings + "/Building_Torch.asset", "torch");
            GameObject itemDropPrefab = FindItemDropPrefab();

            // 1. Cấu hình Building_Toilet -> thưởng +1 Item_Poo sau 1s sử dụng
            if (toiletData != null)
            {
                toiletData.hygieneRestoreAmount = 150f;
                toiletData.toiletUseDurationSeconds = 1f;
                toiletData.toiletRewardItem = poo;
                toiletData.toiletRewardAmount = 1;
                EditorUtility.SetDirty(toiletData);
            }
            else
            {
                Debug.LogWarning("[Step 12.4a] Không tìm thấy Building_Toilet.asset!");
            }

            // 2. Cấu hình Building_Campfire -> cháy 7 ngày, bán kính 5m, nạp 1 Gỗ, nướng Thịt sống -> Thịt chín 0s
            if (campfireData != null)
            {
                campfireData.heatRadius = 5f;
                campfireData.isPermanentLight = false;
                campfireData.campfireMaxBurnDays = 7f;
                campfireData.campfireFuelItem = wood;
                campfireData.campfireFuelCost = 1;
                campfireData.campfireRawFoodItem = rawMeat;
                campfireData.campfireCookedFoodItem = cookedMeat;
                campfireData.campfireCookDropScatter = 0.35f;
                campfireData.hammerHitsRequired = 4;
                EditorUtility.SetDirty(campfireData);
            }
            else
            {
                Debug.LogWarning("[Step 12.4a] Không tìm thấy Building_Campfire.asset!");
            }

            // 3. Cấu hình Building_Torch -> cháy vĩnh viễn, bán kính 2m, tháo 1 nhát
            if (torchData != null)
            {
                torchData.heatRadius = 2f;
                torchData.isPermanentLight = true;
                torchData.campfireMaxBurnDays = 0f;
                torchData.hammerHitsRequired = 1;
                EditorUtility.SetDirty(torchData);
            }

            // 4. Cấu hình Item_Bandage -> hồi động +5% MaxHP (bỏ số 7.5 cứng cũ)
            if (bandage != null)
            {
                bandage.hpRestore = 0f;
                bandage.hpRestoreMaxHpPercent = 0.05f;
                bandage.description = "Băng gạc y tế. Hồi ngay +5% Máu tối đa (tự tăng theo Áo giáp đang mặc).";
                EditorUtility.SetDirty(bandage);
            }
            else
            {
                Debug.LogWarning("[Step 12.4a] Không tìm thấy Item_Bandage.asset!");
            }

            // 5. Gắn _itemDropPrefab vào Prefab Campfire.prefab & Toilet.prefab
            if (itemDropPrefab != null)
            {
                WireItemDropOnPrefab<CampfireBuilding>(PrefabsBuildings + "/Campfire.prefab", itemDropPrefab);
                WireItemDropOnPrefab<ToiletBuilding>(PrefabsBuildings + "/Toilet.prefab", itemDropPrefab);
                WireItemDropInGameplayScene(itemDropPrefab);
            }
            else
            {
                Debug.LogWarning("[Step 12.4a] Không tìm thấy Prefab nào gắn ItemDropPickup!");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Step 12.4a Builder] Hoàn tất! Đã cấu hình Toilet (+1 Poo), Campfire (7 ngày + nạp 1 Gỗ + nướng 0s), Torch (vĩnh viễn), Bandage (+5% MaxHP) và nối ItemDropPrefab!");
        }

        [MenuItem("SurvivalGame/Step 12.4a Setup/2. Cấp bộ đồ Test nhanh 12.4a (Chỉ dùng khi đang Play)")]
        public static void GrantStep124aTestKitInPlayMode()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[Step 12.4a Test] Hãy bấm Play tại Scene 02_Gameplay trước!");
                return;
            }

            PlayerInventoryController inv = Object.FindFirstObjectByType<PlayerInventoryController>();
            PlayerSurvivalController survival = Object.FindFirstObjectByType<PlayerSurvivalController>();
            if (inv == null || inv.Model == null) return;

            AddItem(inv.Model, SoItems + "/Item_Wood.asset", "wood", 10);
            AddItem(inv.Model, SoItems + "/Item_RawMeat.asset", "raw_meat", 5);
            AddItem(inv.Model, SoItems + "/Item_Bandage.asset", "bandage", 5);
            AddItem(inv.Model, SoItems + "/Item_Sapling.asset", "sapling", 2);
            AddItem(inv.Model, SoTools + "/Tool_IronSword.asset", "iron_sword", 1);
            AddItem(inv.Model, SoTools + "/Tool_IronAxe.asset", "iron_axe", 1);
            AddItem(inv.Model, SoEquip + "/Equip_Armor_Diamond.asset", "armor_diamond", 1);
            AddItem(inv.Model, SoKits + "/Kit_Campfire.asset", "kit_campfire", 1);
            AddItem(inv.Model, SoKits + "/Kit_Torch.asset", "kit_torch", 1);
            AddItem(inv.Model, SoKits + "/Kit_Toilet.asset", "kit_toilet", 1);
            AddItem(inv.Model, SoKits + "/Kit_Wall_T1.asset", "kit_wall_t1", 2);

            // Tạo sẵn +30 Nhu cầu Vệ sinh & -60 HP để test ngay Toilet (+1 Poo) và Bandage (+5% MaxHP)
            if (survival != null && survival.Model != null)
            {
                survival.Model.ModifyHygiene(30f);
                survival.Model.TakeDamage(60f);
            }

            Debug.Log("[Step 12.4a Test] Đã cấp Gỗ, Thịt sống, Băng gạc, Mầm cây, Kiếm Sắt, Rìu Sắt, Giáp Kim Cương, Kit Campfire/Torch/Toilet/Wall (+30 Vệ sinh & -60 HP)!");
        }

        private static void WireItemDropOnPrefab<T>(string prefabPath, GameObject itemDropPrefab) where T : Component
        {
            if (!File.Exists(prefabPath)) return;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return;

            try
            {
                if (root.TryGetComponent(out T comp))
                {
                    SerializedObject so = new SerializedObject(comp);
                    SerializedProperty prop = so.FindProperty("_itemDropPrefab");
                    if (prop != null)
                    {
                        prop.objectReferenceValue = itemDropPrefab;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    }
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WireItemDropInGameplayScene(GameObject itemDropPrefab)
        {
            if (!File.Exists(GameplayScenePath)) return;

            string prevScene = SceneManager.GetActiveScene().path;
            Scene gameplay = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
            bool dirty = false;

            CampfireBuilding[] campfires = Object.FindObjectsByType<CampfireBuilding>(FindObjectsSortMode.None);
            for (int i = 0; i < campfires.Length; i++)
            {
                if (campfires[i] == null) continue;
                SerializedObject so = new SerializedObject(campfires[i]);
                SerializedProperty prop = so.FindProperty("_itemDropPrefab");
                if (prop != null)
                {
                    prop.objectReferenceValue = itemDropPrefab;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(campfires[i]);
                    dirty = true;
                }
            }

            ToiletBuilding[] toilets = Object.FindObjectsByType<ToiletBuilding>(FindObjectsSortMode.None);
            for (int i = 0; i < toilets.Length; i++)
            {
                if (toilets[i] == null) continue;
                SerializedObject so = new SerializedObject(toilets[i]);
                SerializedProperty prop = so.FindProperty("_itemDropPrefab");
                if (prop != null)
                {
                    prop.objectReferenceValue = itemDropPrefab;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(toilets[i]);
                    dirty = true;
                }
            }

            if (dirty)
                EditorSceneManager.SaveScene(gameplay, GameplayScenePath);

            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene) && prevScene != GameplayScenePath)
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
        }

        private static void AddItem(InventoryModel model, string path, string fallbackId, int qty)
        {
            ItemDataSO item = FindItemByPathOrId(path, fallbackId);
            if (item != null) model.AddItem(item, qty);
        }

        private static ItemDataSO FindItemByPathOrId(string assetPath, string itemId)
        {
            ItemDataSO direct = AssetDatabase.LoadAssetAtPath<ItemDataSO>(assetPath);
            if (direct != null) return direct;

            string[] guids = AssetDatabase.FindAssets("t:ItemDataSO");
            for (int i = 0; i < guids.Length; i++)
            {
                ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (item != null && item.itemId == itemId) return item;
            }
            return null;
        }

        private static BuildingDataSO FindBuildingByPathOrId(string assetPath, string buildingId)
        {
            BuildingDataSO direct = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(assetPath);
            if (direct != null) return direct;

            string[] guids = AssetDatabase.FindAssets("t:BuildingDataSO");
            for (int i = 0; i < guids.Length; i++)
            {
                BuildingDataSO b = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (b != null && b.buildingId == buildingId) return b;
            }
            return null;
        }

        private static GameObject FindItemDropPrefab()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab");
            for (int i = 0; i < guids.Length; i++)
            {
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (go != null && go.TryGetComponent(out ItemDropPickup _))
                    return go;
            }
            return null;
        }
    }
}