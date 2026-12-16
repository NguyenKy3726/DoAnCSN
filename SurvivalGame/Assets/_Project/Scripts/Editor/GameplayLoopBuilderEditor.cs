using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Gameplay.Resources;
using SurvivalGame.Gameplay.Survival;
using SurvivalGame.Systems.Grid;
using SurvivalGame.UI;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click cho Bước 11.5:
    /// 1) Sinh bộ SO thực chiến (Items, Tools, ResourceNodes, Door_T1, 4 Trạm T1-T4, BuildingKits, Recipes T0-T4)
    ///    và tự động nối dây WorldConfigSO, Zombie spReward, PlayerHotbarActionController, BuildingPlacementController, Crafting.
    /// 2) Đặt nhanh cụm Tài nguyên + Cửa + 4 Trạm mẫu quanh Player để test thực chiến ngay.
    /// </summary>
    public static class GameplayLoopBuilderEditor
    {
        private const string ItemsFolder = "Assets/_Project/ScriptableObjects/Items";
        private const string ToolsFolder = "Assets/_Project/ScriptableObjects/Items/Tools";
        private const string KitsFolder = "Assets/_Project/ScriptableObjects/Items/BuildingKits";
        private const string ResourcesSoFolder = "Assets/_Project/ScriptableObjects/Resources";
        private const string BuildingsSoFolder = "Assets/_Project/ScriptableObjects/Buildings";
        private const string RecipesFolder = "Assets/_Project/ScriptableObjects/Recipes";

        private const string PrefabsBuildingsFolder = "Assets/_Project/Prefabs/Buildings";
        private const string PrefabsWorldFolder = "Assets/_Project/Prefabs/World";
        private const string ArtItemsFolder = "Assets/_Project/Art/Items";
        private const string ArtBuildingsFolder = "Assets/_Project/Art/Buildings";
        private const string ArtResourcesFolder = "Assets/_Project/Art/Resources";

        [MenuItem("SurvivalGame/Step 11.5 Setup/1. Tạo trọn bộ SO thực chiến, Cửa, 4 Trạm & nối dây Scene")]
        public static void BuildGameplayLoopAssetsAndWireScene()
        {
            EnsureFolder(ItemsFolder);
            EnsureFolder(ToolsFolder);
            EnsureFolder(KitsFolder);
            EnsureFolder(ResourcesSoFolder);
            EnsureFolder(BuildingsSoFolder);
            EnsureFolder(RecipesFolder);
            EnsureFolder(PrefabsBuildingsFolder);
            EnsureFolder(PrefabsWorldFolder);
            EnsureFolder(ArtItemsFolder);
            EnsureFolder(ArtBuildingsFolder);
            EnsureFolder(ArtResourcesFolder);

            WorldConfigSO worldConfig = FindFirstAsset<WorldConfigSO>();
            GameObject itemDropPrefab = FindItemDropPrefab();

            // ==================== 1. TẠO SPRITE TẠM ĐỒNG BỘ ====================
            Sprite sprWood = CreateIconSprite(ArtItemsFolder + "/Spr_Item_Wood.png", new Color(0.58f, 0.36f, 0.16f), new Color(0.35f, 0.2f, 0.08f));
            Sprite sprStone = CreateIconSprite(ArtItemsFolder + "/Spr_Item_Stone.png", new Color(0.62f, 0.65f, 0.7f), new Color(0.36f, 0.38f, 0.42f));
            Sprite sprIron = CreateIconSprite(ArtItemsFolder + "/Spr_Item_IronOre.png", new Color(0.76f, 0.8f, 0.88f), new Color(0.35f, 0.42f, 0.55f));
            Sprite sprRawMeat = CreateIconSprite(ArtItemsFolder + "/Spr_Item_RawMeat.png", new Color(0.86f, 0.28f, 0.3f), new Color(0.96f, 0.76f, 0.76f));
            Sprite sprCookedMeat = CreateIconSprite(ArtItemsFolder + "/Spr_Item_CookedMeat.png", new Color(0.66f, 0.3f, 0.12f), new Color(0.9f, 0.65f, 0.3f));
            Sprite sprDirtyWater = CreateIconSprite(ArtItemsFolder + "/Spr_Item_DirtyWater.png", new Color(0.45f, 0.55f, 0.32f), new Color(0.25f, 0.32f, 0.18f));
            Sprite sprCleanWater = CreateIconSprite(ArtItemsFolder + "/Spr_Item_CleanWater.png", new Color(0.22f, 0.74f, 0.96f), new Color(0.78f, 0.95f, 1f));

            Sprite sprAxe = CreateIconSprite(ArtItemsFolder + "/Spr_Tool_Axe.png", new Color(0.75f, 0.52f, 0.24f), new Color(0.82f, 0.84f, 0.88f));
            Sprite sprPick = CreateIconSprite(ArtItemsFolder + "/Spr_Tool_Pickaxe.png", new Color(0.55f, 0.6f, 0.68f), new Color(0.85f, 0.88f, 0.94f));
            Sprite sprSword = CreateIconSprite(ArtItemsFolder + "/Spr_Tool_Sword.png", new Color(0.84f, 0.88f, 0.95f), new Color(0.35f, 0.45f, 0.65f));
            Sprite sprWrench = CreateIconSprite(ArtItemsFolder + "/Spr_Tool_Wrench.png", new Color(0.92f, 0.68f, 0.18f), new Color(0.42f, 0.32f, 0.12f));
            Sprite sprHammer = CreateIconSprite(ArtItemsFolder + "/Spr_Tool_Hammer.png", new Color(0.78f, 0.36f, 0.22f), new Color(0.42f, 0.22f, 0.12f));

            Sprite sprDoor = CreateBoxSprite(ArtBuildingsFolder + "/Spr_Door_T1_Temp.png", new Color(0.62f, 0.42f, 0.18f), new Color(0.92f, 0.76f, 0.35f));
            Sprite sprWorktable = CreateBoxSprite(ArtBuildingsFolder + "/Spr_Station_Worktable.png", new Color(0.68f, 0.46f, 0.22f), new Color(0.35f, 0.22f, 0.08f));
            Sprite sprFactory = CreateBoxSprite(ArtBuildingsFolder + "/Spr_Station_Factory.png", new Color(0.48f, 0.54f, 0.62f), new Color(0.88f, 0.55f, 0.18f));
            Sprite sprLab = CreateBoxSprite(ArtBuildingsFolder + "/Spr_Station_Laboratory.png", new Color(0.24f, 0.68f, 0.88f), new Color(0.75f, 0.96f, 1f));
            Sprite sprAnvil = CreateBoxSprite(ArtBuildingsFolder + "/Spr_Station_Anvil.png", new Color(0.32f, 0.34f, 0.4f), new Color(0.82f, 0.84f, 0.9f));

            Sprite sprTree = CreateCircleSprite(ArtResourcesFolder + "/Spr_Node_Tree.png", new Color(0.18f, 0.56f, 0.22f), new Color(0.32f, 0.76f, 0.34f));
            Sprite sprRock = CreateCircleSprite(ArtResourcesFolder + "/Spr_Node_Stone.png", new Color(0.46f, 0.48f, 0.52f), new Color(0.68f, 0.7f, 0.74f));
            Sprite sprIronNode = CreateCircleSprite(ArtResourcesFolder + "/Spr_Node_Iron.png", new Color(0.42f, 0.46f, 0.54f), new Color(0.82f, 0.64f, 0.42f));

            // ==================== 2. TẠO BỘ ITEM THỰC CHIẾN ====================
            ItemDataSO itemWood = UpsertItem(ItemsFolder + "/Item_Wood.asset", "wood", "Gỗ", ItemCategory.Resource, sprWood, 99, 0, 0, 0, 0, false, "Nguyên liệu cơ bản thu từ chặt cây.");
            ItemDataSO itemStone = UpsertItem(ItemsFolder + "/Item_Stone.asset", "stone", "Đá", ItemCategory.Resource, sprStone, 99, 0, 0, 0, 0, false, "Khoáng sản cơ bản thu từ đập đá.");
            ItemDataSO itemIron = UpsertItem(ItemsFolder + "/Item_IronOre.asset", "iron_ore", "Quặng Sắt", ItemCategory.Resource, sprIron, 99, 0, 0, 0, 0, false, "Quặng sắt dùng chế công cụ & tháp.");
            ItemDataSO itemRawMeat = UpsertItem(ItemsFolder + "/Item_RawMeat.asset", "raw_meat", "Thịt sống", ItemCategory.Consumable, sprRawMeat, 99, 5f, 20f, 0f, -7.5f, true, "Ăn sống bị -5% MaxHP & Choáng 5s. Nên chế thành Thịt chín.");
            ItemDataSO itemCookedMeat = UpsertItem(ItemsFolder + "/Item_CookedMeat.asset", "cooked_meat", "Thịt chín", ItemCategory.Consumable, sprCookedMeat, 99, 15f, 45f, 0f, -7.5f, false, "Thức ăn chín an toàn, hồi nhiều Đói và HP.");
            ItemDataSO itemDirtyWater = UpsertItem(ItemsFolder + "/Item_DirtyWater.asset", "dirty_water", "Nước bẩn", ItemCategory.Consumable, sprDirtyWater, 99, 0f, 0f, 15f, -7.5f, true, "Nước múc từ hồ. Uống sống bị phạt -5% MaxHP & Choáng 5s.");
            ItemDataSO itemCleanWater = UpsertItem(ItemsFolder + "/Item_CleanWater.asset", "clean_water", "Nước sạch", ItemCategory.Consumable, sprCleanWater, 99, 0f, 0f, 45f, -7.5f, false, "Nước đã lọc an toàn, hồi +45 Khát.");

            // ==================== 3. TẠO BỘ CÔNG CỤ & VŨ KHÍ ====================
            EquipmentDataSO toolWoodAxe = UpsertTool(ToolsFolder + "/Tool_WoodAxe.asset", "wood_axe", "Rìu Gỗ", ItemCategory.Tool, ToolType.Axe, 1, sprAxe, 20f, 80, 0.5f, true);
            EquipmentDataSO toolWoodPick = UpsertTool(ToolsFolder + "/Tool_WoodPickaxe.asset", "wood_pickaxe", "Cuốc Gỗ", ItemCategory.Tool, ToolType.Pickaxe, 1, sprPick, 20f, 80, 0.5f, true);
            EquipmentDataSO toolWoodSword = UpsertTool(ToolsFolder + "/Tool_WoodSword.asset", "wood_sword", "Kiếm Gỗ", ItemCategory.Weapon, ToolType.Sword, 1, sprSword, 25f, 90, 0.5f, true);
            EquipmentDataSO toolIronPick = UpsertTool(ToolsFolder + "/Tool_IronPickaxe.asset", "iron_pickaxe", "Cuốc Sắt", ItemCategory.Tool, ToolType.Pickaxe, 2, sprPick, 40f, 140, 0.45f, true);
            EquipmentDataSO toolIronSword = UpsertTool(ToolsFolder + "/Tool_IronSword.asset", "iron_sword", "Kiếm Sắt", ItemCategory.Weapon, ToolType.Sword, 2, sprSword, 45f, 150, 0.45f, true);
            EquipmentDataSO toolWrench = UpsertTool(ToolsFolder + "/Tool_Wrench.asset", "wrench", "Cờ lê", ItemCategory.Tool, ToolType.Wrench, 1, sprWrench, 0f, 100, 0.5f, false);
            EquipmentDataSO toolHammer = UpsertTool(ToolsFolder + "/Tool_Hammer.asset", "hammer", "Búa thu hồi", ItemCategory.Tool, ToolType.Hammer, 1, sprHammer, 0f, 100, 0.5f, false);

            // ==================== 4. TẠO 3 MỎ TÀI NGUYÊN (SO + PREFAB) ====================
            ResourceNodeDataSO nodeTree = UpsertResourceNode(ResourcesSoFolder + "/Node_Tree.asset", "node_tree", "Cây Gỗ", ResourceType.Wood, 80f, ToolType.Axe, itemWood, 4, null, 0f);
            ResourceNodeDataSO nodeStone = UpsertResourceNode(ResourcesSoFolder + "/Node_Stone.asset", "node_stone", "Mỏ Đá", ResourceType.Stone, 100f, ToolType.Pickaxe, itemStone, 5, null, 0f);
            ResourceNodeDataSO nodeIron = UpsertResourceNode(ResourcesSoFolder + "/Node_IronOre.asset", "node_iron", "Mỏ Quặng Sắt", ResourceType.Iron, 140f, ToolType.Pickaxe, itemIron, 4, itemStone, 0.5f);

            CreateResourceNodePrefab(PrefabsWorldFolder + "/Resource_Tree.prefab", "Resource_Tree", nodeTree, worldConfig, itemDropPrefab, sprTree);
            CreateResourceNodePrefab(PrefabsWorldFolder + "/Resource_Stone.prefab", "Resource_Stone", nodeStone, worldConfig, itemDropPrefab, sprRock);
            CreateResourceNodePrefab(PrefabsWorldFolder + "/Resource_IronOre.prefab", "Resource_IronOre", nodeIron, worldConfig, itemDropPrefab, sprIronNode);

            // ==================== 5. TẠO CỬA TỰ MỞ & 4 TRẠM CHẾ TẠO T1-T4 ====================
            BuildingDataSO doorData = UpsertDoorBuilding(BuildingsSoFolder + "/Building_Door_T1.asset", worldConfig, sprDoor);
            BuildingDataSO worktableData = UpsertStationBuilding(BuildingsSoFolder + "/Building_Worktable.asset", "station_worktable", "Bàn chế tạo (T1)", 1, "Station_Worktable", worldConfig, sprWorktable);
            BuildingDataSO factoryData = UpsertStationBuilding(BuildingsSoFolder + "/Building_Factory.asset", "station_factory", "Nhà máy (T2)", 2, "Station_Factory", worldConfig, sprFactory);
            BuildingDataSO labData = UpsertStationBuilding(BuildingsSoFolder + "/Building_Laboratory.asset", "station_laboratory", "Phòng thí nghiệm (T3)", 3, "Station_Laboratory", worldConfig, sprLab);
            BuildingDataSO anvilData = UpsertStationBuilding(BuildingsSoFolder + "/Building_Anvil.asset", "station_anvil", "Đe rèn (T4)", 4, "Station_Anvil", worldConfig, sprAnvil);

            // Tìm lại các BuildingDataSO có sẵn (Campfire, Toilet, Purifier, Wall, Trap, Towers...)
            BuildingDataSO campfireData = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(BuildingsSoFolder + "/Building_Campfire.asset");
            BuildingDataSO toiletData = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(BuildingsSoFolder + "/Building_Toilet.asset");
            BuildingDataSO purifierData = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(BuildingsSoFolder + "/Building_WaterPurifier.asset");
            BuildingDataSO wallData = FindLowestTierBuildingByCategory(BuildingCategory.Wall);
            BuildingDataSO trapData = FindLowestTierBuildingByCategory(BuildingCategory.Trap);
            BuildingDataSO teslaData = FindLowestTierBuildingByCategory(BuildingCategory.TeslaTower) ?? FindLowestTierBuildingByCategory(BuildingCategory.AttackTower);
            BuildingDataSO cannonData = FindLowestTierBuildingByCategory(BuildingCategory.CannonTower);
            BuildingDataSO powerData = FindLowestTierBuildingByCategory(BuildingCategory.PowerTower);
            BuildingDataSO auraData = FindLowestTierBuildingByCategory(BuildingCategory.AuraTower);

            // ==================== 6. TẠO BỘ BUILDING KIT (ĐÚNG LUẬT STACK 99 / 1) ====================
            ItemDataSO kitDoor = UpsertBuildingKit(KitsFolder + "/Kit_Door_T1.asset", "kit_door_t1", "Bộ xây Cửa Gỗ (T1)", doorData, maxStack: 99);
            ItemDataSO kitWorktable = UpsertBuildingKit(KitsFolder + "/Kit_Worktable.asset", "kit_worktable", "Bàn chế tạo (T1)", worktableData, maxStack: 99);
            ItemDataSO kitFactory = UpsertBuildingKit(KitsFolder + "/Kit_Factory.asset", "kit_factory", "Nhà máy (T2)", factoryData, maxStack: 99);
            ItemDataSO kitLab = UpsertBuildingKit(KitsFolder + "/Kit_Laboratory.asset", "kit_laboratory", "Phòng thí nghiệm (T3)", labData, maxStack: 99);
            ItemDataSO kitAnvil = UpsertBuildingKit(KitsFolder + "/Kit_Anvil.asset", "kit_anvil", "Đe rèn (T4)", anvilData, maxStack: 99);

            ItemDataSO kitCampfire = campfireData != null ? UpsertBuildingKit(KitsFolder + "/Kit_Campfire.asset", "kit_campfire", "Lửa trại", campfireData, maxStack: 99) : null;
            ItemDataSO kitToilet = toiletData != null ? UpsertBuildingKit(KitsFolder + "/Kit_Toilet.asset", "kit_toilet", "Nhà vệ sinh", toiletData, maxStack: 99) : null;
            ItemDataSO kitPurifier = purifierData != null ? UpsertBuildingKit(KitsFolder + "/Kit_WaterPurifier.asset", "kit_water_purifier", "Máy lọc nước", purifierData, maxStack: 99) : null;
            ItemDataSO kitWall = wallData != null ? UpsertBuildingKit(KitsFolder + "/Kit_Wall_T1.asset", "kit_wall_t1", "Bộ xây Tường (T1)", wallData, maxStack: 99) : null;
            ItemDataSO kitTrap = trapData != null ? UpsertBuildingKit(KitsFolder + "/Kit_WoodTrap.asset", "kit_wood_trap", "Bộ xây Bẫy", trapData, maxStack: 99) : null;
            ItemDataSO kitTesla = teslaData != null ? UpsertBuildingKit(KitsFolder + "/Kit_TeslaTower_T1.asset", "kit_tesla_t1", "Bộ xây Tháp Điện (T1)", teslaData, maxStack: 1) : null;
            ItemDataSO kitCannon = cannonData != null ? UpsertBuildingKit(KitsFolder + "/Kit_CannonTower_T1.asset", "kit_cannon_t1", "Bộ xây Tháp Pháo (T1)", cannonData, maxStack: 1) : null;
            ItemDataSO kitPower = powerData != null ? UpsertBuildingKit(KitsFolder + "/Kit_PowerTower.asset", "kit_power_tower", "Tháp Năng Lượng", powerData, maxStack: 1) : null;
            ItemDataSO kitAura = auraData != null ? UpsertBuildingKit(KitsFolder + "/Kit_AuraTower.asset", "kit_aura_tower", "Tháp Hào Quang", auraData, maxStack: 1) : null;

            // ==================== 7. TẠO BỘ CÔNG THỨC CHẾ TẠO T0 -> T4 ====================
            List<RecipeDataSO> allRecipes = new List<RecipeDataSO>();

            // Tier 0 (Tay không)
            AddRecipe(allRecipes, "Recipe_T0_Worktable", 0, kitWorktable, 1, 0, (itemWood, 6));
            if (kitCampfire != null) AddRecipe(allRecipes, "Recipe_T0_Campfire", 0, kitCampfire, 1, 0, (itemWood, 4), (itemStone, 2));
            AddRecipe(allRecipes, "Recipe_T0_WoodAxe", 0, toolWoodAxe, 1, 0, (itemWood, 3));
            AddRecipe(allRecipes, "Recipe_T0_WoodPickaxe", 0, toolWoodPick, 1, 0, (itemWood, 3), (itemStone, 2));
            AddRecipe(allRecipes, "Recipe_T0_CookedMeat", 0, itemCookedMeat, 1, 0, (itemRawMeat, 1), (itemWood, 1));

            // Tier 1 (Bàn chế tạo - Worktable)
            AddRecipe(allRecipes, "Recipe_T1_WoodSword", 1, toolWoodSword, 1, 0, (itemWood, 4), (itemStone, 2));
            AddRecipe(allRecipes, "Recipe_T1_Wrench", 1, toolWrench, 1, 0, (itemStone, 3), (itemIron, 2));
            AddRecipe(allRecipes, "Recipe_T1_Hammer", 1, toolHammer, 1, 0, (itemWood, 3), (itemStone, 3));
            if (kitToilet != null) AddRecipe(allRecipes, "Recipe_T1_Toilet", 1, kitToilet, 1, 0, (itemWood, 6), (itemStone, 4));
            if (kitPurifier != null) AddRecipe(allRecipes, "Recipe_T1_WaterPurifier", 1, kitPurifier, 1, 0, (itemWood, 4), (itemStone, 4), (itemIron, 2));
            AddRecipe(allRecipes, "Recipe_T1_Factory", 1, kitFactory, 1, 0, (itemWood, 8), (itemStone, 6), (itemIron, 4));
            AddRecipe(allRecipes, "Recipe_T1_Anvil", 1, kitAnvil, 1, 0, (itemStone, 6), (itemIron, 6));

            // Tier 2 (Nhà máy - Factory)
            if (kitWall != null) AddRecipe(allRecipes, "Recipe_T2_Wall_T1", 2, kitWall, 1, 0, (itemWood, 4));
            AddRecipe(allRecipes, "Recipe_T2_Door_T1", 2, kitDoor, 1, 0, (itemWood, 5));
            if (kitTrap != null) AddRecipe(allRecipes, "Recipe_T2_WoodTrap", 2, kitTrap, 1, 0, (itemWood, 4), (itemStone, 2));
            if (kitTesla != null) AddRecipe(allRecipes, "Recipe_T2_Tesla_T1", 2, kitTesla, 1, 0, (itemWood, 6), (itemStone, 4), (itemIron, 4));
            if (kitCannon != null) AddRecipe(allRecipes, "Recipe_T2_Cannon_T1", 2, kitCannon, 1, 0, (itemWood, 6), (itemStone, 6), (itemIron, 4));
            if (kitPower != null) AddRecipe(allRecipes, "Recipe_T2_PowerTower", 2, kitPower, 1, 0, (itemWood, 4), (itemStone, 6), (itemIron, 6));
            AddRecipe(allRecipes, "Recipe_T2_Laboratory", 2, kitLab, 1, 0, (itemStone, 6), (itemIron, 8));

            // Tier 3 (Phòng thí nghiệm - Laboratory)
            if (kitAura != null) AddRecipe(allRecipes, "Recipe_T3_AuraTower", 3, kitAura, 1, 30, (itemStone, 8), (itemIron, 6));
            AddRecipe(allRecipes, "Recipe_T3_CleanWaterPack", 3, itemCleanWater, 3, 10, (itemDirtyWater, 2));

            // Tier 4 (Đe rèn - Anvil)
            AddRecipe(allRecipes, "Recipe_T4_IronPickaxe", 4, toolIronPick, 1, 0, (itemWood, 2), (itemIron, 5));
            AddRecipe(allRecipes, "Recipe_T4_IronSword", 4, toolIronSword, 1, 0, (itemWood, 2), (itemIron, 6));

            // ==================== 8. CẬP NHẬT WORLDCONFIG, ZOMBIE SP & NỐI DÂY SCENE ====================
            if (worldConfig != null)
            {
                worldConfig.dirtyWaterItem = itemDirtyWater;
                if (worldConfig.rawFoodHpPenaltyPercent <= 0f) worldConfig.rawFoodHpPenaltyPercent = 0.05f;
                if (worldConfig.rawFoodStunSeconds <= 0f) worldConfig.rawFoodStunSeconds = 5f;
                if (worldConfig.waterScoopRange <= 0f) worldConfig.waterScoopRange = 1.6f;
                if (worldConfig.waterScoopCooldown <= 0f) worldConfig.waterScoopCooldown = 0.5f;
                EditorUtility.SetDirty(worldConfig);
            }

            UpdateEnemySpRewards();
            WireGameplayScene(worldConfig, allRecipes);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Step 11.5 Builder] Hoàn tất! Đã sinh bộ SO thực chiến ({allRecipes.Count} công thức T0-T4), Cửa tự mở, 4 Trạm T1-T4, 3 Mỏ tài nguyên và nối dây xong Scene!");
        }

        [MenuItem("SurvivalGame/Step 11.5 Setup/2. Đặt cụm Tài nguyên, Cửa & 4 Trạm mẫu quanh Player để Test")]
        public static void SpawnStep115TestSamples()
        {
            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            Vector3 origin = player != null ? player.transform.position : Vector3.zero;
            origin.z = 0f;

            Transform buildingsParent = GameObject.Find("BuildingsContainer")?.transform;

            // 4 Trạm chế tạo T1-T4 xếp hàng phía trên Player
            SpawnPrefabAt(PrefabsBuildingsFolder + "/Station_Worktable.prefab", origin + new Vector3(-3f, 2.5f, 0f), buildingsParent);
            SpawnPrefabAt(PrefabsBuildingsFolder + "/Station_Factory.prefab", origin + new Vector3(-1f, 2.5f, 0f), buildingsParent);
            SpawnPrefabAt(PrefabsBuildingsFolder + "/Station_Laboratory.prefab", origin + new Vector3(1f, 2.5f, 0f), buildingsParent);
            SpawnPrefabAt(PrefabsBuildingsFolder + "/Station_Anvil.prefab", origin + new Vector3(3f, 2.5f, 0f), buildingsParent);

            // Cửa tự mở T1 ngay bên phải Player
            SpawnPrefabAt(PrefabsBuildingsFolder + "/Door_T1.prefab", origin + new Vector3(2f, 0f, 0f), buildingsParent);

            // Cụm 3 loại mỏ tài nguyên (Cây / Đá / Sắt) phía dưới Player
            SpawnPrefabAt(PrefabsWorldFolder + "/Resource_Tree.prefab", origin + new Vector3(-2.5f, -2.5f, 0f), null);
            SpawnPrefabAt(PrefabsWorldFolder + "/Resource_Stone.prefab", origin + new Vector3(0f, -2.5f, 0f), null);
            SpawnPrefabAt(PrefabsWorldFolder + "/Resource_IronOre.prefab", origin + new Vector3(2.5f, -2.5f, 0f), null);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[Step 11.5 Builder] Đã đặt 4 Trạm T1-T4, 1 Cửa tự mở và 3 Mỏ tài nguyên mẫu quanh Player (Z = 0)!");
        }

        // ==================== NỐI DÂY SCENE ====================

        private static void WireGameplayScene(WorldConfigSO worldConfig, List<RecipeDataSO> allRecipes)
        {
            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            GridSystem gridSystem = Object.FindFirstObjectByType<GridSystem>();
            BuildingPlacementController placement = Object.FindFirstObjectByType<BuildingPlacementController>();

            if (player != null)
            {
                PlayerInventoryController inv = player.GetComponent<PlayerInventoryController>();
                PlayerSurvivalController survival = player.GetComponent<PlayerSurvivalController>();
                PlayerTargetSelector selector = player.GetComponent<PlayerTargetSelector>();
                PlayerCraftingController crafting = player.GetComponent<PlayerCraftingController>();
                CombatSwing swing = player.GetComponent<CombatSwing>();

                // 1. Gắn & nối PlayerHotbarActionController
                PlayerHotbarActionController hotbarAction = player.GetComponent<PlayerHotbarActionController>();
                if (hotbarAction == null)
                    hotbarAction = Undo.AddComponent<PlayerHotbarActionController>(player.gameObject);

                SerializedObject haSO = new SerializedObject(hotbarAction);
                haSO.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
                haSO.FindProperty("_playerController").objectReferenceValue = player;
                haSO.FindProperty("_playerInventory").objectReferenceValue = inv;
                haSO.FindProperty("_playerSurvival").objectReferenceValue = survival;
                haSO.FindProperty("_targetSelector").objectReferenceValue = selector;
                haSO.FindProperty("_gridSystem").objectReferenceValue = gridSystem;
                haSO.FindProperty("_placementController").objectReferenceValue = placement;
                haSO.FindProperty("_mainCamera").objectReferenceValue = Camera.main;
                haSO.ApplyModifiedPropertiesWithoutUndo();

                // 2. Nối CombatSwing với PlayerController & PlacementController
                if (swing != null)
                {
                    SerializedObject swSO = new SerializedObject(swing);
                    swSO.FindProperty("_playerController").objectReferenceValue = player;
                    swSO.FindProperty("_placementController").objectReferenceValue = placement;
                    swSO.ApplyModifiedPropertiesWithoutUndo();
                }

                // 3. Nạp trọn bộ công thức T0-T4 vào PlayerCraftingController
                if (crafting != null)
                {
                    SerializedObject crSO = new SerializedObject(crafting);
                    SerializedProperty prop = crSO.FindProperty("_allRecipes");
                    prop.arraySize = allRecipes.Count;
                    for (int i = 0; i < allRecipes.Count; i++)
                        prop.GetArrayElementAtIndex(i).objectReferenceValue = allRecipes[i];
                    crSO.ApplyModifiedPropertiesWithoutUndo();
                }

                // 4. Nối BuildingPlacementController với Hotbar & TargetSelector
                if (placement != null)
                {
                    SerializedObject plSO = new SerializedObject(placement);
                    plSO.FindProperty("_playerTransform").objectReferenceValue = player.transform;
                    plSO.FindProperty("_playerInventory").objectReferenceValue = inv;
                    plSO.FindProperty("_targetSelector").objectReferenceValue = selector;
                    plSO.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
                    plSO.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(placement);
                }

                // 5. Nối TargetSelector vào CraftingPresenter để tự đóng khi đi xa khỏi Trạm
                CraftingPresenter craftingPresenter = Object.FindFirstObjectByType<CraftingPresenter>();
                if (craftingPresenter != null)
                {
                    SerializedObject cpSO = new SerializedObject(craftingPresenter);
                    cpSO.FindProperty("_targetSelector").objectReferenceValue = selector;
                    cpSO.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(craftingPresenter);
                }

                EditorUtility.SetDirty(player.gameObject);
                EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
            }
        }

        private static void UpdateEnemySpRewards()
        {
            string[] guids = AssetDatabase.FindAssets("t:EntityStatsSO");
            foreach (string guid in guids)
            {
                EntityStatsSO stats = AssetDatabase.LoadAssetAtPath<EntityStatsSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (stats != null && stats.faction == Faction.Enemy && stats.spReward <= 0)
                {
                    stats.spReward = 15;
                    EditorUtility.SetDirty(stats);
                }
            }
        }

        // ==================== TẠO SO & PREFAB ====================

        private static ItemDataSO UpsertItem(
            string path, string id, string displayName, ItemCategory cat, Sprite icon, int maxStack,
            float hp, float hunger, float thirst, float hygiene, bool rawPenalty, string desc)
        {
            ItemDataSO item = GetOrCreateAsset<ItemDataSO>(path);
            item.itemId = id;
            item.displayName = displayName;
            item.category = cat;
            if (icon != null) item.icon = icon;
            item.maxStack = maxStack;
            item.hpRestore = hp;
            item.hungerRestore = hunger;
            item.thirstRestore = thirst;
            item.hygieneChange = hygiene;
            item.causesRawFoodPenalty = rawPenalty;
            item.description = desc;
            EditorUtility.SetDirty(item);
            return item;
        }

        private static EquipmentDataSO UpsertTool(
            string path, string id, string displayName, ItemCategory cat, ToolType toolType, int tier,
            Sprite icon, float power, int durability, float cooldown, bool repairable)
        {
            EquipmentDataSO eq = GetOrCreateAsset<EquipmentDataSO>(path);
            eq.itemId = id;
            eq.displayName = displayName;
            eq.category = cat;
            eq.slotType = EquipmentSlotType.HandTool;
            eq.toolType = toolType;
            eq.tier = tier;
            if (icon != null) eq.icon = icon;
            eq.maxStack = 1;
            eq.powerOrDefense = power;
            eq.maxDurability = durability;
            eq.cooldown = cooldown;
            eq.canRepairAtAnvil = repairable;
            EditorUtility.SetDirty(eq);
            return eq;
        }

        private static ItemDataSO UpsertBuildingKit(string path, string id, string displayName, BuildingDataSO building, int maxStack)
        {
            ItemDataSO kit = GetOrCreateAsset<ItemDataSO>(path);
            kit.itemId = id;
            kit.displayName = displayName;
            kit.category = ItemCategory.BuildingKit;
            kit.icon = building != null ? building.icon : null;
            kit.maxStack = maxStack;
            kit.buildingToPlace = building;
            kit.description = building != null ? $"Chọn trên Hotbar và Click trái để đặt {building.displayName}." : string.Empty;
            EditorUtility.SetDirty(kit);
            return kit;
        }

        private static ResourceNodeDataSO UpsertResourceNode(
            string path, string id, string displayName, ResourceType type, float maxHp, ToolType preferredTool,
            ItemDataSO primaryDrop, int primaryAmount, ItemDataSO bonusDrop, float bonusChance)
        {
            ResourceNodeDataSO node = GetOrCreateAsset<ResourceNodeDataSO>(path);
            node.nodeId = id;
            node.displayName = displayName;
            node.resourceType = type;
            node.maxHP = maxHp;
            node.preferredTool = preferredTool;
            node.respawnAfterRain = true;
            node.primaryDropItem = primaryDrop;
            node.primaryDropAmount = primaryAmount;
            node.bonusDropItem = bonusDrop;
            node.bonusDropChance = bonusChance;
            EditorUtility.SetDirty(node);
            return node;
        }

        private static void CreateResourceNodePrefab(
            string prefabPath, string objName, ResourceNodeDataSO nodeData,
            WorldConfigSO worldConfig, GameObject itemDropPrefab, Sprite sprite)
        {
            GameObject root = new GameObject(objName);
            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            ApplySortingLayer(sr, "Buildings");

            CircleCollider2D col = root.AddComponent<CircleCollider2D>();
            col.radius = 0.42f;

            ResourceNode node = root.AddComponent<ResourceNode>();
            SerializedObject so = new SerializedObject(node);
            so.FindProperty("_nodeData").objectReferenceValue = nodeData;
            so.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            so.FindProperty("_itemDropPrefab").objectReferenceValue = itemDropPrefab;
            so.FindProperty("_visualTransform").objectReferenceValue = root.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
        }

        private static BuildingDataSO UpsertDoorBuilding(string soPath, WorldConfigSO worldConfig, Sprite sprite)
        {
            BuildingDataSO data = GetOrCreateAsset<BuildingDataSO>(soPath);
            data.buildingId = "door_t1";
            data.displayName = "Cửa Gỗ (T1)";
            data.category = BuildingCategory.Door;
            data.tier = 1;
            data.icon = sprite;
            data.gridSize = Vector2Int.one;
            data.hasHealth = true;
            data.maxHP = 250f;
            data.defenseCapCost = 0;
            data.countsAsBoundary = true;
            data.zombiePassThrough = false;
            data.autoOpenForPlayer = true;
            data.doorOpenRadius = 1.6f;
            data.hammerHitsRequired = 4;

            GameObject root = new GameObject("Door_T1");
            int buildingsLayer = LayerMask.NameToLayer("Buildings");
            if (buildingsLayer >= 0) root.layer = buildingsLayer;

            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            ApplySortingLayer(sr, "Buildings");

            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = new Vector2(0.95f, 0.95f);

            DoorBuilding door = root.AddComponent<DoorBuilding>();
            SerializedObject so = new SerializedObject(door);
            so.FindProperty("_data").objectReferenceValue = data;
            so.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            so.FindProperty("_solidCollider").objectReferenceValue = col;
            so.FindProperty("_visualRenderer").objectReferenceValue = sr;
            so.ApplyModifiedPropertiesWithoutUndo();

            data.prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabsBuildingsFolder + "/Door_T1.prefab");
            Object.DestroyImmediate(root);

            EditorUtility.SetDirty(data);
            return data;
        }

        private static BuildingDataSO UpsertStationBuilding(
            string soPath, string id, string displayName, int tier, string prefabName,
            WorldConfigSO worldConfig, Sprite sprite)
        {
            BuildingDataSO data = GetOrCreateAsset<BuildingDataSO>(soPath);
            data.buildingId = id;
            data.displayName = displayName;
            data.category = BuildingCategory.CraftingStation;
            data.tier = tier;
            data.icon = sprite;
            data.gridSize = Vector2Int.one;
            data.hasHealth = true;
            data.maxHP = 250f;
            data.defenseCapCost = 0;
            data.countsAsBoundary = true;
            data.zombiePassThrough = false;
            data.hammerHitsRequired = 4;

            GameObject root = new GameObject(prefabName);
            int buildingsLayer = LayerMask.NameToLayer("Buildings");
            if (buildingsLayer >= 0) root.layer = buildingsLayer;

            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            ApplySortingLayer(sr, "Buildings");

            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = new Vector2(0.9f, 0.9f);

            CraftingStationBuilding station = root.AddComponent<CraftingStationBuilding>();
            SerializedObject so = new SerializedObject(station);
            so.FindProperty("_data").objectReferenceValue = data;
            so.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            so.ApplyModifiedPropertiesWithoutUndo();

            data.prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsBuildingsFolder}/{prefabName}.prefab");
            Object.DestroyImmediate(root);

            EditorUtility.SetDirty(data);
            return data;
        }

        private static void AddRecipe(
            List<RecipeDataSO> list, string assetName, int tier, ItemDataSO outputItem, int outputAmount,
            int spCost, params (ItemDataSO item, int amount)[] ingredients)
        {
            if (outputItem == null) return;

            RecipeDataSO recipe = GetOrCreateAsset<RecipeDataSO>($"{RecipesFolder}/{assetName}.asset");
            recipe.recipeId = assetName.ToLowerInvariant();
            recipe.requiredStationTier = tier;
            recipe.spCost = spCost;
            recipe.outputItem = outputItem;
            recipe.outputAmount = outputAmount;
            recipe.outputBuilding = outputItem.buildingToPlace;
            recipe.ingredients = new List<RecipeIngredient>();

            foreach (var ing in ingredients)
            {
                if (ing.item != null && ing.amount > 0)
                    recipe.ingredients.Add(new RecipeIngredient { item = ing.item, amount = ing.amount });
            }

            EditorUtility.SetDirty(recipe);
            list.Add(recipe);
        }

        // ==================== TIỆN ÍCH TÌM ASSET & VẼ SPRITE ====================

        private static BuildingDataSO FindLowestTierBuildingByCategory(BuildingCategory category)
        {
            string[] guids = AssetDatabase.FindAssets("t:BuildingDataSO");
            BuildingDataSO best = null;
            foreach (string guid in guids)
            {
                BuildingDataSO b = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (b == null || b.category != category || b.prefab == null) continue;
                if (best == null || b.tier < best.tier) best = b;
            }
            return best;
        }

        private static GameObject FindItemDropPrefab()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab");
            foreach (string guid in guids)
            {
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (go != null && go.GetComponent<ItemDropPickup>() != null)
                    return go;
            }
            return null;
        }

        private static void SpawnPrefabAt(string prefabPath, Vector3 pos, Transform parent)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return;

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.position = pos;
            Undo.RegisterCreatedObjectUndo(instance, "Spawn Step 11.5 Sample");
        }

        private static void ApplySortingLayer(SpriteRenderer sr, string layerName)
        {
            int id = SortingLayer.NameToID(layerName);
            if (SortingLayer.IsValid(id)) sr.sortingLayerName = layerName;
        }

        private static T GetOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static T FindFirstAsset<T>() where T : Object
        {
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            if (guids.Length == 0) return null;
            return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        private static Sprite CreateIconSprite(string path, Color fill, Color border) => CreateBoxSprite(path, fill, border);

        private static Sprite CreateBoxSprite(string path, Color fillColor, Color borderColor)
        {
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            const int size = 64;
            const int border = 6;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isEdge = x < border || x >= size - border || y < border || y >= size - border;
                    tex.SetPixel(x, y, isEdge ? borderColor : fillColor);
                }
            }
            tex.Apply();
            return SaveSprite(tex, path);
        }

        private static Sprite CreateCircleSprite(string path, Color outerColor, Color innerColor)
        {
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center) / (size * 0.5f);
                    if (d > 0.92f) tex.SetPixel(x, y, Color.clear);
                    else if (d < 0.48f) tex.SetPixel(x, y, innerColor);
                    else tex.SetPixel(x, y, outerColor);
                }
            }
            tex.Apply();
            return SaveSprite(tex, path);
        }

        private static Sprite SaveSprite(Texture2D tex, string path)
        {
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 64f;
                importer.filterMode = FilterMode.Point;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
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