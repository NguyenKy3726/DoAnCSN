using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Animals;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Gameplay.Resources;
using SurvivalGame.Gameplay.Towers;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click tổng hợp sinh toàn bộ Prefab & ScriptableObject chuẩn cho SurvivalGame:
    /// 1) Vật phẩm (Tài nguyên, Chiến lợi phẩm, Thực phẩm, Công cụ/Vũ khí Gỗ->Kim Cương, BuildingKit).
    /// 2) 13 Mỏ Tài nguyên trên map (Cây, Đá, Than, Cát, Sắt, Bạc, Vàng, Kim Cương, 3 Đá Ma Pháp, Cỏ, Hoa trắng).
    /// 3) 18 Công trình (Tiện ích, 4 Trạm T1-T4, Tường T1-T2, Cửa chữ nhật, Bẫy Gỗ/Sắt, Tháp Điện, Pháo + Đạn, Power Tower, 3 Tháp Đá Hào Quang).
    /// 4) 6 Loài Động vật hoang dã (Gà, Thỏ, Hươu, Lợn rừng, Sói, Gấu) kèm AI 3 tính cách.
    /// Toàn bộ Prefab đặt gọn trong lưới 1m x 1m (riêng Cửa dạng chữ nhật 1.0m x 0.31m) & tự nối 2 chiều BuildingKit <-> returnItemOnDismantle.
    /// </summary>
    public static class MasterPrefabBuilderEditor
    {
        private const string SoItems = "Assets/_Project/ScriptableObjects/Items";
        private const string SoTools = "Assets/_Project/ScriptableObjects/Items/Tools";
        private const string SoKits = "Assets/_Project/ScriptableObjects/Items/BuildingKits";
        private const string SoResources = "Assets/_Project/ScriptableObjects/Resources";
        private const string SoBuildings = "Assets/_Project/ScriptableObjects/Buildings";
        private const string SoAnimals = "Assets/_Project/ScriptableObjects/Animals";

        private const string PrefabsWorld = "Assets/_Project/Prefabs/World";
        private const string PrefabsBuildings = "Assets/_Project/Prefabs/Buildings";
        private const string PrefabsProjectiles = "Assets/_Project/Prefabs/Projectiles";
        private const string PrefabsAnimals = "Assets/_Project/Prefabs/Animals";

        private const string ArtRoot = "Assets/_Project/Art/GeneratedPrefabs";

        [MenuItem("SurvivalGame/Master Prefab Generator/1. Tạo trọn bộ Prefab & SO (Vật phẩm, Tài nguyên, Công trình, 6 Động vật)")]
        public static void GenerateAllPrefabsAndData()
        {
            EnsureFolders(
                SoItems, SoTools, SoKits, SoResources, SoBuildings, SoAnimals,
                PrefabsWorld, PrefabsBuildings, PrefabsProjectiles, PrefabsAnimals, ArtRoot);

            WorldConfigSO worldConfig = FindFirstAsset<WorldConfigSO>();
            GameObject itemDropPrefab = EnsureItemDropPrefab();
            CannonProjectile cannonBallPrefab = EnsureCannonBallPrefab();

            // ==================== NHÓM 1: VẬT PHẨM & CÔNG CỤ ====================
            ItemDataSO wood = UpsertItem("Item_Wood", "wood", "Gỗ", ItemCategory.Resource, 99, new Color(0.58f, 0.36f, 0.16f));
            ItemDataSO stone = UpsertItem("Item_Stone", "stone", "Đá", ItemCategory.Resource, 99, new Color(0.60f, 0.62f, 0.66f));
            ItemDataSO coal = UpsertItem("Item_Coal", "coal", "Than", ItemCategory.Resource, 99, new Color(0.20f, 0.20f, 0.22f));
            ItemDataSO sand = UpsertItem("Item_Sand", "sand", "Cát", ItemCategory.Resource, 99, new Color(0.92f, 0.84f, 0.52f));
            ItemDataSO iron = UpsertItem("Item_IronOre", "iron_ore", "Quặng Sắt", ItemCategory.Resource, 99, new Color(0.76f, 0.78f, 0.84f));
            ItemDataSO silver = UpsertItem("Item_SilverOre", "silver_ore", "Quặng Bạc", ItemCategory.Resource, 99, new Color(0.88f, 0.92f, 0.98f));
            ItemDataSO gold = UpsertItem("Item_GoldOre", "gold_ore", "Quặng Vàng", ItemCategory.Resource, 99, new Color(0.98f, 0.80f, 0.18f));
            ItemDataSO diamond = UpsertItem("Item_Diamond", "diamond", "Kim Cương", ItemCategory.Resource, 99, new Color(0.28f, 0.88f, 0.98f));
            ItemDataSO magicBlue = UpsertItem("Item_MagicBlue", "magic_blue", "Đá Ma Pháp Xanh", ItemCategory.Resource, 99, new Color(0.20f, 0.56f, 0.98f));
            ItemDataSO magicRed = UpsertItem("Item_MagicRed", "magic_red", "Đá Ma Pháp Đỏ", ItemCategory.Resource, 99, new Color(0.92f, 0.22f, 0.26f));
            ItemDataSO magicYellow = UpsertItem("Item_MagicYellow", "magic_yellow", "Đá Ma Pháp Vàng", ItemCategory.Resource, 99, new Color(0.98f, 0.86f, 0.22f));
            ItemDataSO grass = UpsertItem("Item_Grass", "grass", "Cỏ", ItemCategory.Resource, 99, new Color(0.32f, 0.76f, 0.26f));
            ItemDataSO flower = UpsertItem("Item_WhiteFlower", "white_flower", "Hoa trắng", ItemCategory.Resource, 99, new Color(0.96f, 0.96f, 0.92f));
            ItemDataSO sapling = UpsertItem("Item_Sapling", "sapling", "Mầm cây", ItemCategory.Special, 99, new Color(0.42f, 0.82f, 0.28f));
            ItemDataSO bone = UpsertItem("Item_Bone", "bone", "Xương (Bone)", ItemCategory.Resource, 99, new Color(0.94f, 0.92f, 0.85f));
            ItemDataSO leather = UpsertItem("Item_Leather", "leather", "Da thú", ItemCategory.Resource, 99, new Color(0.56f, 0.32f, 0.18f));
            ItemDataSO poo = UpsertItem("Item_Poo", "poo", "Phân bón (Poo)", ItemCategory.Special, 99, new Color(0.46f, 0.30f, 0.14f));

            // Thực phẩm & Y tế (thang Vệ sinh 0 -> 150 nên ăn/uống tăng +7.5)
            ItemDataSO rawMeat = UpsertConsumable("Item_RawMeat", "raw_meat", "Thịt sống", new Color(0.86f, 0.28f, 0.30f), hp: 0f, hunger: 22.5f, thirst: 0f, hygiene: 7.5f, rawPenalty: true);
            UpsertConsumable("Item_CookedMeat", "cooked_meat", "Thịt chín", new Color(0.64f, 0.30f, 0.12f), hp: 10f, hunger: 30f, thirst: 0f, hygiene: 7.5f, rawPenalty: false);
            ItemDataSO dirtyWater = UpsertConsumable("Item_DirtyWater", "dirty_water", "Nước bẩn", new Color(0.46f, 0.56f, 0.30f), hp: 0f, hunger: 0f, thirst: 15f, hygiene: 7.5f, rawPenalty: true);
            ItemDataSO cleanWater = UpsertConsumable("Item_CleanWater", "clean_water", "Nước sạch", new Color(0.22f, 0.76f, 0.98f), hp: 0f, hunger: 0f, thirst: 45f, hygiene: 7.5f, rawPenalty: false);
            UpsertConsumable("Item_Bandage", "bandage", "Băng gạc", new Color(0.96f, 0.96f, 0.98f), hp: 7.5f, hunger: 0f, thirst: 0f, hygiene: 0f, rawPenalty: false);

            // Công cụ & Vũ khí (6 bậc Gỗ -> Kim Cương + Cờ lê + Búa)
            CreateToolTierSet("Wood", "Gỗ", 1, new Color(0.66f, 0.44f, 0.20f), 15f, 80);
            CreateToolTierSet("Stone", "Đá", 2, new Color(0.62f, 0.64f, 0.68f), 25f, 110);
            CreateToolTierSet("Iron", "Sắt", 3, new Color(0.78f, 0.82f, 0.88f), 40f, 150);
            CreateToolTierSet("Silver", "Bạc", 4, new Color(0.90f, 0.94f, 1.0f), 55f, 190);
            CreateToolTierSet("Gold", "Vàng", 5, new Color(0.98f, 0.82f, 0.20f), 70f, 230);
            CreateToolTierSet("Diamond", "Kim Cương", 6, new Color(0.28f, 0.90f, 0.98f), 95f, 300);
            UpsertTool("Tool_Wrench", "wrench", "Cờ lê", ItemCategory.Tool, ToolType.Wrench, 1, new Color(0.92f, 0.68f, 0.16f), 0f, 120, false);
            UpsertTool("Tool_Hammer", "hammer", "Búa thu hồi", ItemCategory.Tool, ToolType.Hammer, 1, new Color(0.78f, 0.34f, 0.20f), 0f, 120, false);

            // ==================== NHÓM 2: 13 MỎ TÀI NGUYÊN (PREFAB 1x1) ====================
            CreateResourcePrefab("Resource_Tree", "node_tree", "Cây Gỗ", ResourceType.Wood, 80f, ToolType.Axe, wood, 4, sapling, 0.25f, new Color(0.18f, 0.58f, 0.22f), new Color(0.34f, 0.78f, 0.34f), worldConfig, itemDropPrefab);
            CreateResourcePrefab("Resource_Stone", "node_stone", "Mỏ Đá", ResourceType.Stone, 100f, ToolType.Pickaxe, stone, 5, null, 0f, new Color(0.46f, 0.48f, 0.52f), new Color(0.70f, 0.72f, 0.76f), worldConfig, itemDropPrefab);
            CreateResourcePrefab("Resource_Coal", "node_coal", "Mỏ Than", ResourceType.Coal, 110f, ToolType.Pickaxe, coal, 4, stone, 1f, new Color(0.24f, 0.24f, 0.26f), new Color(0.44f, 0.44f, 0.48f), worldConfig, itemDropPrefab);
            CreateResourcePrefab("Resource_Sand", "node_sand", "Bãi Cát", ResourceType.Sand, 80f, ToolType.Pickaxe, sand, 4, null, 0f, new Color(0.84f, 0.74f, 0.40f), new Color(0.96f, 0.88f, 0.58f), worldConfig, itemDropPrefab);
            CreateResourcePrefab("Resource_IronOre", "node_iron", "Mỏ Quặng Sắt", ResourceType.Iron, 160f, ToolType.Pickaxe, iron, 4, stone, 1f, new Color(0.44f, 0.48f, 0.54f), new Color(0.82f, 0.72f, 0.62f), worldConfig, itemDropPrefab);
            CreateResourcePrefab("Resource_SilverOre", "node_silver", "Mỏ Quặng Bạc", ResourceType.Silver, 220f, ToolType.Pickaxe, silver, 4, stone, 1f, new Color(0.56f, 0.62f, 0.70f), new Color(0.92f, 0.96f, 1.0f), worldConfig, itemDropPrefab);
            CreateResourcePrefab("Resource_GoldOre", "node_gold", "Mỏ Quặng Vàng", ResourceType.Gold, 300f, ToolType.Pickaxe, gold, 4, stone, 1f, new Color(0.56f, 0.50f, 0.34f), new Color(1.0f, 0.84f, 0.18f), worldConfig, itemDropPrefab);
            CreateResourcePrefab("Resource_DiamondOre", "node_diamond", "Mỏ Kim Cương", ResourceType.Diamond, 420f, ToolType.Pickaxe, diamond, 4, stone, 1f, new Color(0.32f, 0.50f, 0.60f), new Color(0.30f, 0.94f, 1.0f), worldConfig, itemDropPrefab);
            CreateResourcePrefab("Resource_MagicBlue", "node_magic_blue", "Đá Ma Pháp Xanh", ResourceType.MagicStone, 1020f, ToolType.Pickaxe, magicBlue, 2, null, 0f, new Color(0.16f, 0.34f, 0.72f), new Color(0.38f, 0.74f, 1.0f), worldConfig, itemDropPrefab);
            CreateResourcePrefab("Resource_MagicRed", "node_magic_red", "Đá Ma Pháp Đỏ", ResourceType.MagicStone, 1020f, ToolType.Pickaxe, magicRed, 2, null, 0f, new Color(0.68f, 0.16f, 0.18f), new Color(1.0f, 0.40f, 0.40f), worldConfig, itemDropPrefab);
            CreateResourcePrefab("Resource_MagicYellow", "node_magic_yellow", "Đá Ma Pháp Vàng", ResourceType.MagicStone, 1020f, ToolType.Pickaxe, magicYellow, 2, null, 0f, new Color(0.72f, 0.56f, 0.12f), new Color(1.0f, 0.92f, 0.34f), worldConfig, itemDropPrefab);
            CreateResourcePrefab("Resource_Grass", "node_grass", "Bụi Cỏ", ResourceType.Plant, 20f, ToolType.Unarmed, grass, 1, null, 0f, new Color(0.24f, 0.66f, 0.20f), new Color(0.46f, 0.86f, 0.34f), worldConfig, itemDropPrefab);
            CreateResourcePrefab("Resource_WhiteFlower", "node_flower", "Hoa trắng", ResourceType.Plant, 20f, ToolType.Unarmed, flower, 1, null, 0f, new Color(0.32f, 0.70f, 0.28f), new Color(0.98f, 0.98f, 0.96f), worldConfig, itemDropPrefab);

            // ==================== NHÓM 3: 18 CÔNG TRÌNH + BUILDING KIT ====================
            // Tiện ích
            CreateLightUtilityPrefab("Campfire", "campfire", "Lửa trại", heatRadius: 5f, hammerHits: 4, new Color(1f, 0.45f, 0.12f), new Color(1f, 0.88f, 0.24f), worldConfig, kitStack: 99);
            CreateLightUtilityPrefab("Torch", "torch", "Đuốc", heatRadius: 2f, hammerHits: 1, new Color(0.62f, 0.38f, 0.14f), new Color(1f, 0.90f, 0.32f), worldConfig, kitStack: 99);
            CreateToiletPrefab(worldConfig);
            CreateWaterPurifierPrefab(worldConfig, dirtyWater, cleanWater);
            CreateBasicBuildingPrefab("Tent", "tent", "Lều (Tent)", BuildingCategory.Utility, 1, 150f, new Color(0.76f, 0.64f, 0.40f), new Color(0.48f, 0.36f, 0.18f), worldConfig, kitStack: 99);
            CreateBasicBuildingPrefab("Storage", "storage", "Rương đồ (20 ô)", BuildingCategory.Utility, 1, 150f, new Color(0.62f, 0.40f, 0.18f), new Color(0.90f, 0.74f, 0.28f), worldConfig, kitStack: 99);

            // 4 Trạm chế tạo T1 - T4
            CreateStationPrefab("Station_Worktable", "station_worktable", "Bàn chế tạo (T1)", 1, new Color(0.68f, 0.46f, 0.22f), new Color(0.36f, 0.22f, 0.08f), worldConfig);
            CreateStationPrefab("Station_Factory", "station_factory", "Nhà máy (T2)", 2, new Color(0.48f, 0.54f, 0.62f), new Color(0.88f, 0.55f, 0.18f), worldConfig);
            CreateStationPrefab("Station_Laboratory", "station_laboratory", "Phòng thí nghiệm (T3)", 3, new Color(0.24f, 0.68f, 0.88f), new Color(0.76f, 0.96f, 1.0f), worldConfig);
            CreateStationPrefab("Station_Anvil", "station_anvil", "Đe rèn (T4)", 4, new Color(0.32f, 0.34f, 0.40f), new Color(0.82f, 0.84f, 0.90f), worldConfig);

            // Tường (T1 -> T2) & Cửa chữ nhật tự mở & Bẫy Gỗ / Sắt
            BuildingDataSO wallT2 = CreateBasicBuildingPrefab("Wall_T2", "wall_t2", "Tường Đá (T2)", BuildingCategory.Wall, 2, 600f, new Color(0.54f, 0.56f, 0.60f), new Color(0.32f, 0.34f, 0.38f), worldConfig, kitStack: 99);
            BuildingDataSO wallT1 = CreateBasicBuildingPrefab("Wall_T1", "wall_t1", "Tường Gỗ (T1)", BuildingCategory.Wall, 1, 300f, new Color(0.62f, 0.42f, 0.20f), new Color(0.38f, 0.24f, 0.10f), worldConfig, kitStack: 99);
            wallT1.nextUpgrade = wallT2;
            wallT1.upgradeIngredients = new List<RecipeIngredient> { new RecipeIngredient { item = stone, amount = 4 } };
            EditorUtility.SetDirty(wallT1);

            CreateDoorRectPrefab("Door_T1", "door_t1", "Cửa Gỗ (T1)", 1, 300f, new Color(0.68f, 0.44f, 0.18f), new Color(0.95f, 0.78f, 0.32f), worldConfig);
            CreateTrapPrefab("WoodTrap", "trap_wood", "Bẫy Gỗ", 1, 225f, reflectDmg: 15f, new Color(0.56f, 0.36f, 0.16f), new Color(0.86f, 0.72f, 0.40f), worldConfig);
            CreateTrapPrefab("IronTrap", "trap_iron", "Bẫy Sắt", 2, 450f, reflectDmg: 30f, new Color(0.52f, 0.56f, 0.64f), new Color(0.88f, 0.92f, 0.96f), worldConfig);

            // Tháp phòng thủ (stack 1 theo luật dự án)
            CreatePowerTowerPrefab("PowerTower_P1", "power_tower_p1", "Tháp Năng Lượng (P1)", 1, 225f, 120, worldConfig);
            CreateTeslaTowerPrefab("TeslaTower_T1", "tesla_t1", "Tháp Điện (T1)", 1, 225f, capCost: 15, dmg: 20f, range: 6f, chainRadius: 2.5f, interval: 1.2f, maxTargets: 2, worldConfig);
            CreateCannonTowerPrefab("CannonTower_T1", "cannon_t1", "Tháp Pháo (T1)", 1, 225f, capCost: 20, dmg: 45f, range: 8f, aoeRadius: 1.5f, interval: 2.5f, cannonBallPrefab, worldConfig);

            // 3 Tháp Đá Hào Quang (750 HP, 0 điểm trần — FS-33)
            CreateAuraTowerPrefab("AuraTower_SpeedDown", "aura_speed_down", "Tháp Đá Xanh (Làm chậm)", AuraType.SpeedDown, range: 7f, effectVal: 0.35f, new Color(0.20f, 0.58f, 0.96f), worldConfig);
            CreateAuraTowerPrefab("AuraTower_PowerDown", "aura_power_down", "Tháp Đá Đỏ (Giảm công)", AuraType.PowerDown, range: 7f, effectVal: 0.30f, new Color(0.90f, 0.24f, 0.28f), worldConfig);
            CreateAuraTowerPrefab("AuraTower_Healing", "aura_healing", "Tháp Đá Vàng (Hồi phục)", AuraType.Healing, range: 6f, effectVal: 0.05f, new Color(0.96f, 0.82f, 0.20f), worldConfig);

            // ==================== NHÓM 4: 6 LOÀI ĐỘNG VẬT HOANG DÃ (FS-20 / FS-21) ====================
            CreateAnimalPrefab("Animal_Chicken", "animal_chicken", "Gà rừng", AnimalTemperament.Passive, hp: 40f, walk: 1.4f, run: 3.6f, dmg: 0f, meat: rawMeat, meatAmt: 1, leather: null, leatherAmt: 0, bone: bone, boneAmt: 1, scale: 0.60f, bodyColor: new Color(0.96f, 0.94f, 0.88f), accentColor: new Color(0.92f, 0.28f, 0.20f), itemDropPrefab);
            CreateAnimalPrefab("Animal_Rabbit", "animal_rabbit", "Thỏ trắng", AnimalTemperament.Passive, hp: 45f, walk: 1.6f, run: 4.0f, dmg: 0f, meat: rawMeat, meatAmt: 1, leather: null, leatherAmt: 0, bone: bone, boneAmt: 1, scale: 0.58f, bodyColor: new Color(0.92f, 0.92f, 0.95f), accentColor: new Color(0.95f, 0.72f, 0.78f), itemDropPrefab);
            CreateAnimalPrefab("Animal_Deer", "animal_deer", "Hươu", AnimalTemperament.Neutral, hp: 100f, walk: 1.8f, run: 3.8f, dmg: 10f, meat: rawMeat, meatAmt: 2, leather: leather, leatherAmt: 1, bone: bone, boneAmt: 2, scale: 0.82f, bodyColor: new Color(0.76f, 0.52f, 0.28f), accentColor: new Color(0.45f, 0.28f, 0.14f), itemDropPrefab);
            CreateAnimalPrefab("Animal_Boar", "animal_boar", "Lợn rừng", AnimalTemperament.Neutral, hp: 120f, walk: 1.7f, run: 3.5f, dmg: 14f, meat: rawMeat, meatAmt: 2, leather: leather, leatherAmt: 1, bone: bone, boneAmt: 2, scale: 0.80f, bodyColor: new Color(0.48f, 0.34f, 0.26f), accentColor: new Color(0.86f, 0.82f, 0.72f), itemDropPrefab);
            CreateAnimalPrefab("Animal_Wolf", "animal_wolf", "Sói hoang", AnimalTemperament.Aggressive, hp: 140f, walk: 2.0f, run: 4.1f, dmg: 18f, meat: rawMeat, meatAmt: 2, leather: leather, leatherAmt: 2, bone: bone, boneAmt: 2, scale: 0.82f, bodyColor: new Color(0.44f, 0.46f, 0.52f), accentColor: new Color(0.22f, 0.24f, 0.28f), itemDropPrefab);
            CreateAnimalPrefab("Animal_Bear", "animal_bear", "Gấu nâu", AnimalTemperament.Aggressive, hp: 220f, walk: 1.6f, run: 3.4f, dmg: 26f, meat: rawMeat, meatAmt: 3, leather: leather, leatherAmt: 2, bone: bone, boneAmt: 2, scale: 0.96f, bodyColor: new Color(0.38f, 0.24f, 0.14f), accentColor: new Color(0.22f, 0.14f, 0.08f), itemDropPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MasterPrefabBuilder] Hoàn tất! Đã tạo trọn bộ Prefab & SO: Tài nguyên (13), Công trình (18), Động vật (6), Đạn/Drop & toàn bộ Vật phẩm/Công cụ/BuildingKit!");
        }

        [MenuItem("SurvivalGame/Master Prefab Generator/2. Thả thử 6 Động vật hoang dã quanh Player để Test")]
        public static void SpawnSixAnimalsNearPlayer()
        {
            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            Vector3 o = player != null ? player.transform.position : Vector3.zero;
            o.z = 0f;

            string[] animals = { "Animal_Chicken", "Animal_Rabbit", "Animal_Deer", "Animal_Boar", "Animal_Wolf", "Animal_Bear" };
            Vector3[] offsets =
            {
                new Vector3(-4f, 2f, 0f), new Vector3(-2f, 3f, 0f),
                new Vector3(2f, 3f, 0f), new Vector3(4f, 2f, 0f),
                new Vector3(-4f, -3f, 0f), new Vector3(4f, -3f, 0f)
            };

            for (int i = 0; i < animals.Length; i++)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsAnimals}/{animals[i]}.prefab");
                if (prefab == null) continue;
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.transform.position = o + offsets[i];
                Undo.RegisterCreatedObjectUndo(inst, "Spawn Test Animal");
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[MasterPrefabBuilder] Đã thả 6 loài động vật (Gà, Thỏ, Hươu, Lợn rừng, Sói, Gấu) quanh Player!");
        }

        // ==================== HELPERS: ITEMS & TOOLS ====================

        private static ItemDataSO UpsertItem(string assetName, string id, string displayName, ItemCategory cat, int stack, Color color)
        {
            ItemDataSO item = GetOrCreateSO<ItemDataSO>($"{SoItems}/{assetName}.asset");
            item.itemId = id;
            item.displayName = displayName;
            item.category = cat;
            item.maxStack = stack;
            if (item.icon == null) item.icon = CreateBoxSprite($"{ArtRoot}/Spr_{assetName}.png", color, color * 0.6f);
            EditorUtility.SetDirty(item);
            return item;
        }

        private static ItemDataSO UpsertConsumable(string assetName, string id, string displayName, Color color, float hp, float hunger, float thirst, float hygiene, bool rawPenalty)
        {
            ItemDataSO item = UpsertItem(assetName, id, displayName, ItemCategory.Consumable, 99, color);
            item.hpRestore = hp;
            item.hungerRestore = hunger;
            item.thirstRestore = thirst;
            item.hygieneChange = hygiene;
            item.causesRawFoodPenalty = rawPenalty;
            EditorUtility.SetDirty(item);
            return item;
        }

        private static void CreateToolTierSet(string keyPrefix, string vnName, int tier, Color color, float power, int durability)
        {
            UpsertTool($"Tool_{keyPrefix}Axe", $"{keyPrefix.ToLowerInvariant()}_axe", $"Rìu {vnName}", ItemCategory.Tool, ToolType.Axe, tier, color, power, durability, true);
            UpsertTool($"Tool_{keyPrefix}Pickaxe", $"{keyPrefix.ToLowerInvariant()}_pickaxe", $"Cuốc {vnName}", ItemCategory.Tool, ToolType.Pickaxe, tier, color, power, durability, true);
            UpsertTool($"Tool_{keyPrefix}Sword", $"{keyPrefix.ToLowerInvariant()}_sword", $"Kiếm {vnName}", ItemCategory.Weapon, ToolType.Sword, tier, color, power + 5f, durability, true);
        }

        private static EquipmentDataSO UpsertTool(string assetName, string id, string displayName, ItemCategory cat, ToolType toolType, int tier, Color color, float power, int durability, bool repairable)
        {
            EquipmentDataSO eq = GetOrCreateSO<EquipmentDataSO>($"{SoTools}/{assetName}.asset");
            eq.itemId = id;
            eq.displayName = displayName;
            eq.category = cat;
            eq.slotType = EquipmentSlotType.HandTool;
            eq.toolType = toolType;
            eq.tier = tier;
            eq.maxStack = 1;
            eq.powerOrDefense = power;
            eq.maxDurability = durability;
            eq.cooldown = 0.5f;
            eq.canRepairAtAnvil = repairable;
            if (eq.icon == null) eq.icon = CreateBoxSprite($"{ArtRoot}/Spr_{assetName}.png", color, color * 0.55f);
            EditorUtility.SetDirty(eq);
            return eq;
        }

        private static ItemDataSO LinkBuildingKit(BuildingDataSO building, string kitAssetName, int maxStack)
        {
            ItemDataSO kit = GetOrCreateSO<ItemDataSO>($"{SoKits}/{kitAssetName}.asset");
            kit.itemId = $"kit_{building.buildingId}";
            kit.displayName = building.displayName;
            kit.category = ItemCategory.BuildingKit;
            kit.icon = building.icon;
            kit.maxStack = maxStack;
            kit.buildingToPlace = building;
            kit.description = $"Chọn trên Hotbar và Click trái để đặt {building.displayName}.";
            EditorUtility.SetDirty(kit);

            // Tự nối 2 chiều để khi tháo dỡ luôn hoàn trả đúng vật phẩm
            building.returnItemOnDismantle = kit;
            EditorUtility.SetDirty(building);
            return kit;
        }

        // ==================== HELPERS: RESOURCE PREFABS (1x1) ====================

        private static void CreateResourcePrefab(
            string name, string id, string displayName, ResourceType resType, float maxHp, ToolType tool,
            ItemDataSO primaryDrop, int primaryAmt, ItemDataSO bonusDrop, float bonusChance,
            Color outer, Color inner, WorldConfigSO worldConfig, GameObject itemDropPrefab)
        {
            ResourceNodeDataSO so = GetOrCreateSO<ResourceNodeDataSO>($"{SoResources}/{name}.asset");
            so.nodeId = id;
            so.displayName = displayName;
            so.resourceType = resType;
            so.maxHP = maxHp;
            so.preferredTool = tool;
            so.respawnAfterRain = true;
            so.primaryDropItem = primaryDrop;
            so.primaryDropAmount = primaryAmt;
            so.bonusDropItem = bonusDrop;
            so.bonusDropChance = bonusChance;
            EditorUtility.SetDirty(so);

            Sprite spr = CreateCircleSprite($"{ArtRoot}/Spr_{name}.png", outer, inner);

            GameObject root = new GameObject(name);
            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            ApplySortingLayer(sr, "Buildings");

            CircleCollider2D col = root.AddComponent<CircleCollider2D>();
            col.radius = 0.44f; // Gọn trong ô lưới 1m x 1m

            ResourceNode node = root.AddComponent<ResourceNode>();
            SerializedObject sObj = new SerializedObject(node);
            sObj.FindProperty("_nodeData").objectReferenceValue = so;
            sObj.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            sObj.FindProperty("_itemDropPrefab").objectReferenceValue = itemDropPrefab;
            sObj.FindProperty("_visualTransform").objectReferenceValue = root.transform;
            sObj.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsWorld}/{name}.prefab");
            Object.DestroyImmediate(root);
        }

        // ==================== HELPERS: BUILDING PREFABS (1x1) ====================

        private static BuildingDataSO CreateBasicBuildingPrefab(
            string name, string id, string displayName, BuildingCategory cat, int tier, float hp,
            Color fill, Color border, WorldConfigSO worldConfig, int kitStack)
        {
            BuildingDataSO data = GetOrCreateSO<BuildingDataSO>($"{SoBuildings}/Building_{name}.asset");
            Sprite spr = CreateBoxSprite($"{ArtRoot}/Spr_Bld_{name}.png", fill, border);
            FillCommonBuildingData(data, id, displayName, cat, tier, hp, spr, hasHealth: true, capCost: 0, boundary: true, passThrough: false, hammerHits: 4);

            GameObject root = CreateBuildingRoot(name, spr, isTrigger: false);
            BaseBuilding comp = root.AddComponent<BaseBuilding>();
            WireBaseBuilding(comp, data, worldConfig);

            data.prefab = SavePrefabAndDestroy(root, $"{PrefabsBuildings}/{name}.prefab");
            LinkBuildingKit(data, $"Kit_{name}", kitStack);
            return data;
        }

        private static void CreateLightUtilityPrefab(string name, string id, string displayName, float heatRadius, int hammerHits, Color outer, Color inner, WorldConfigSO worldConfig, int kitStack)
        {
            BuildingDataSO data = GetOrCreateSO<BuildingDataSO>($"{SoBuildings}/Building_{name}.asset");
            Sprite spr = CreateCircleSprite($"{ArtRoot}/Spr_Bld_{name}.png", outer, inner);
            FillCommonBuildingData(data, id, displayName, BuildingCategory.Utility, 1, 100f, spr, hasHealth: false, capCost: 0, boundary: false, passThrough: true, hammerHits: hammerHits);
            data.heatRadius = heatRadius;

            GameObject root = CreateBuildingRoot(name, spr, isTrigger: true);
            GameObject lightObj = new GameObject("FireLight");
            lightObj.transform.SetParent(root.transform, false);
            Light2D fireLight = lightObj.AddComponent<Light2D>();
            fireLight.lightType = Light2D.LightType.Point;
            fireLight.color = new Color(1f, 0.64f, 0.22f);
            fireLight.intensity = 1.25f;
            fireLight.pointLightInnerRadius = heatRadius * 0.35f;
            fireLight.pointLightOuterRadius = heatRadius;

            CampfireBuilding comp = root.AddComponent<CampfireBuilding>();
            SerializedObject sObj = new SerializedObject(comp);
            sObj.FindProperty("_data").objectReferenceValue = data;
            sObj.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            sObj.FindProperty("_fireLight").objectReferenceValue = fireLight;
            sObj.FindProperty("_visualRenderer").objectReferenceValue = root.GetComponent<SpriteRenderer>();
            sObj.FindProperty("_startLit").boolValue = true;
            sObj.ApplyModifiedPropertiesWithoutUndo();

            data.prefab = SavePrefabAndDestroy(root, $"{PrefabsBuildings}/{name}.prefab");
            LinkBuildingKit(data, $"Kit_{name}", kitStack);
        }

        private static void CreateToiletPrefab(WorldConfigSO worldConfig)
        {
            BuildingDataSO data = GetOrCreateSO<BuildingDataSO>($"{SoBuildings}/Building_Toilet.asset");
            Sprite spr = CreateBoxSprite($"{ArtRoot}/Spr_Bld_Toilet.png", new Color(0.90f, 0.94f, 0.98f), new Color(0.36f, 0.64f, 0.86f));
            FillCommonBuildingData(data, "toilet", "Nhà vệ sinh", BuildingCategory.Utility, 1, 150f, spr, true, 0, true, false, 4);
            data.hygieneRestoreAmount = 150f;
            data.utilityCooldownSeconds = 3f;
            data.toiletUseDurationSeconds = 1f;

            GameObject root = CreateBuildingRoot("Toilet", spr, isTrigger: false);
            ToiletBuilding comp = root.AddComponent<ToiletBuilding>();
            WireBaseBuilding(comp, data, worldConfig);

            data.prefab = SavePrefabAndDestroy(root, $"{PrefabsBuildings}/Toilet.prefab");
            LinkBuildingKit(data, "Kit_Toilet", 99);
        }

        private static void CreateWaterPurifierPrefab(WorldConfigSO worldConfig, ItemDataSO dirtyWater, ItemDataSO cleanWater)
        {
            BuildingDataSO data = GetOrCreateSO<BuildingDataSO>($"{SoBuildings}/Building_WaterPurifier.asset");
            Sprite spr = CreateBoxSprite($"{ArtRoot}/Spr_Bld_WaterPurifier.png", new Color(0.18f, 0.58f, 0.88f), new Color(0.72f, 0.94f, 1.0f));
            FillCommonBuildingData(data, "water_purifier", "Máy lọc nước", BuildingCategory.Utility, 1, 150f, spr, true, 0, true, false, 4);
            data.purifierInputItem = dirtyWater;
            data.purifierOutputItem = cleanWater;
            data.purifierMaxQueue = 5;
            data.purifierDurationSeconds = 4f;
            data.purifierDirectThirstRestore = 45f;

            GameObject root = CreateBuildingRoot("WaterPurifier", spr, isTrigger: false);
            WaterPurifierBuilding comp = root.AddComponent<WaterPurifierBuilding>();
            WireBaseBuilding(comp, data, worldConfig);

            data.prefab = SavePrefabAndDestroy(root, $"{PrefabsBuildings}/WaterPurifier.prefab");
            LinkBuildingKit(data, "Kit_WaterPurifier", 99);
        }

        private static void CreateStationPrefab(string name, string id, string displayName, int tier, Color fill, Color border, WorldConfigSO worldConfig)
        {
            BuildingDataSO data = GetOrCreateSO<BuildingDataSO>($"{SoBuildings}/Building_{name}.asset");
            Sprite spr = CreateBoxSprite($"{ArtRoot}/Spr_Bld_{name}.png", fill, border);
            FillCommonBuildingData(data, id, displayName, BuildingCategory.CraftingStation, tier, 150f, spr, true, 0, true, false, 4);

            GameObject root = CreateBuildingRoot(name, spr, isTrigger: false);
            CraftingStationBuilding comp = root.AddComponent<CraftingStationBuilding>();
            WireBaseBuilding(comp, data, worldConfig);

            data.prefab = SavePrefabAndDestroy(root, $"{PrefabsBuildings}/{name}.prefab");
            LinkBuildingKit(data, $"Kit_{name}", 99);
        }

        private static void CreateDoorRectPrefab(string name, string id, string displayName, int tier, float hp, Color fill, Color border, WorldConfigSO worldConfig)
        {
            BuildingDataSO data = GetOrCreateSO<BuildingDataSO>($"{SoBuildings}/Building_{name}.asset");
            Sprite spr = CreateRectSprite($"{ArtRoot}/Spr_Bld_{name}.png", 64, 20, fill, border);
            FillCommonBuildingData(data, id, displayName, BuildingCategory.Door, tier, hp, spr, true, 0, true, false, 4);
            data.autoOpenForPlayer = true;
            data.doorOpenRadius = 1.6f;

            GameObject root = new GameObject(name);
            ApplyBuildingLayer(root);
            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.96f, 0.42f);

            GameObject vis = new GameObject("DoorVisual");
            vis.transform.SetParent(root.transform, false);
            SpriteRenderer sr = vis.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            ApplySortingLayer(sr, "Buildings");

            DoorBuilding comp = root.AddComponent<DoorBuilding>();
            SerializedObject sObj = new SerializedObject(comp);
            sObj.FindProperty("_data").objectReferenceValue = data;
            sObj.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            sObj.FindProperty("_solidCollider").objectReferenceValue = col;
            sObj.FindProperty("_visualRenderer").objectReferenceValue = sr;
            sObj.ApplyModifiedPropertiesWithoutUndo();

            data.prefab = SavePrefabAndDestroy(root, $"{PrefabsBuildings}/{name}.prefab");
            LinkBuildingKit(data, $"Kit_{name}", 99);
        }

        private static void CreateTrapPrefab(string name, string id, string displayName, int tier, float hp, float reflectDmg, Color fill, Color border, WorldConfigSO worldConfig)
        {
            BuildingDataSO data = GetOrCreateSO<BuildingDataSO>($"{SoBuildings}/Building_{name}.asset");
            Sprite spr = CreateBoxSprite($"{ArtRoot}/Spr_Bld_{name}.png", fill, border);
            FillCommonBuildingData(data, id, displayName, BuildingCategory.Trap, tier, hp, spr, true, 0, true, false, 2);
            data.reflectDamage = reflectDmg;

            GameObject root = CreateBuildingRoot(name, spr, isTrigger: false);
            TrapBuilding comp = root.AddComponent<TrapBuilding>();
            SerializedObject sObj = new SerializedObject(comp);
            sObj.FindProperty("_data").objectReferenceValue = data;
            sObj.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            sObj.FindProperty("_enemyLayerMask").intValue = LayerMask.GetMask("Enemy");
            sObj.ApplyModifiedPropertiesWithoutUndo();

            data.prefab = SavePrefabAndDestroy(root, $"{PrefabsBuildings}/{name}.prefab");
            LinkBuildingKit(data, $"Kit_{name}", 99);
        }

        private static void CreatePowerTowerPrefab(string name, string id, string displayName, int tier, float hp, int capBonus, WorldConfigSO worldConfig)
        {
            BuildingDataSO data = GetOrCreateSO<BuildingDataSO>($"{SoBuildings}/Building_{name}.asset");
            Sprite spr = CreateBoxSprite($"{ArtRoot}/Spr_Bld_{name}.png", new Color(0.24f, 0.44f, 0.78f), new Color(1f, 0.88f, 0.25f));
            FillCommonBuildingData(data, id, displayName, BuildingCategory.PowerTower, tier, hp, spr, true, 0, true, false, 4);
            data.defenseCapBonus = capBonus;

            GameObject root = CreateBuildingRoot(name, spr, isTrigger: false);
            PowerTower comp = root.AddComponent<PowerTower>();
            WireBaseBuilding(comp, data, worldConfig);

            data.prefab = SavePrefabAndDestroy(root, $"{PrefabsBuildings}/{name}.prefab");
            LinkBuildingKit(data, $"Kit_{name}", 1);
        }

        private static void CreateTeslaTowerPrefab(string name, string id, string displayName, int tier, float hp, int capCost, float dmg, float range, float chainRadius, float interval, int maxTargets, WorldConfigSO worldConfig)
        {
            BuildingDataSO data = GetOrCreateSO<BuildingDataSO>($"{SoBuildings}/Building_{name}.asset");
            Sprite spr = CreateBoxSprite($"{ArtRoot}/Spr_Bld_{name}.png", new Color(0.24f, 0.62f, 0.88f), new Color(0.84f, 0.96f, 1.0f));
            FillCommonBuildingData(data, id, displayName, BuildingCategory.TeslaTower, tier, hp, spr, true, capCost, true, false, 4);
            data.attackDamage = dmg;
            data.attackRange = range;
            data.aoeRadius = chainRadius;
            data.attackInterval = interval;
            data.maxChainTargets = maxTargets;

            GameObject root = CreateBuildingRoot(name, spr, isTrigger: false);
            Transform firePoint = CreateTurretAndFirePoint(root.transform, out Transform turretHead);

            LineRenderer lr = root.AddComponent<LineRenderer>();
            lr.startWidth = 0.08f;
            lr.endWidth = 0.04f;
            lr.startColor = new Color(0.45f, 0.92f, 1f);
            lr.endColor = Color.white;
            lr.enabled = false;

            ChainLightningStrategy strat = root.AddComponent<ChainLightningStrategy>();
            SerializedObject stSO = new SerializedObject(strat);
            stSO.FindProperty("_lineRenderer").objectReferenceValue = lr;
            stSO.ApplyModifiedPropertiesWithoutUndo();

            BaseTower tower = root.AddComponent<BaseTower>();
            SerializedObject tSO = new SerializedObject(tower);
            tSO.FindProperty("_data").objectReferenceValue = data;
            tSO.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            tSO.FindProperty("_turretHead").objectReferenceValue = turretHead;
            tSO.FindProperty("_firePoint").objectReferenceValue = firePoint;
            tSO.FindProperty("_enemyLayerMask").intValue = LayerMask.GetMask("Enemy");
            tSO.ApplyModifiedPropertiesWithoutUndo();

            data.prefab = SavePrefabAndDestroy(root, $"{PrefabsBuildings}/{name}.prefab");
            LinkBuildingKit(data, $"Kit_{name}", 1);
        }

        private static void CreateCannonTowerPrefab(string name, string id, string displayName, int tier, float hp, int capCost, float dmg, float range, float aoeRadius, float interval, CannonProjectile projectilePrefab, WorldConfigSO worldConfig)
        {
            BuildingDataSO data = GetOrCreateSO<BuildingDataSO>($"{SoBuildings}/Building_{name}.asset");
            Sprite spr = CreateBoxSprite($"{ArtRoot}/Spr_Bld_{name}.png", new Color(0.42f, 0.40f, 0.38f), new Color(0.88f, 0.50f, 0.16f));
            FillCommonBuildingData(data, id, displayName, BuildingCategory.CannonTower, tier, hp, spr, true, capCost, true, false, 4);
            data.attackDamage = dmg;
            data.attackRange = range;
            data.aoeRadius = aoeRadius;
            data.attackInterval = interval;

            GameObject root = CreateBuildingRoot(name, spr, isTrigger: false);
            Transform firePoint = CreateTurretAndFirePoint(root.transform, out Transform turretHead);

            ArcAoEStrategy strat = root.AddComponent<ArcAoEStrategy>();
            SerializedObject stSO = new SerializedObject(strat);
            stSO.FindProperty("_projectilePrefab").objectReferenceValue = projectilePrefab;
            stSO.FindProperty("_poolKey").stringValue = "CannonBall";
            stSO.ApplyModifiedPropertiesWithoutUndo();

            BaseTower tower = root.AddComponent<BaseTower>();
            SerializedObject tSO = new SerializedObject(tower);
            tSO.FindProperty("_data").objectReferenceValue = data;
            tSO.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            tSO.FindProperty("_turretHead").objectReferenceValue = turretHead;
            tSO.FindProperty("_firePoint").objectReferenceValue = firePoint;
            tSO.FindProperty("_enemyLayerMask").intValue = LayerMask.GetMask("Enemy");
            tSO.ApplyModifiedPropertiesWithoutUndo();

            data.prefab = SavePrefabAndDestroy(root, $"{PrefabsBuildings}/{name}.prefab");
            LinkBuildingKit(data, $"Kit_{name}", 1);
        }

        private static void CreateAuraTowerPrefab(string name, string id, string displayName, AuraType auraType, float range, float effectVal, Color mainColor, WorldConfigSO worldConfig)
        {
            BuildingDataSO data = GetOrCreateSO<BuildingDataSO>($"{SoBuildings}/Building_{name}.asset");
            Sprite spr = CreateCircleSprite($"{ArtRoot}/Spr_Bld_{name}.png", mainColor * 0.65f, mainColor);
            FillCommonBuildingData(data, id, displayName, BuildingCategory.AuraTower, 1, 750f, spr, true, capCost: 0, boundary: true, passThrough: false, hammerHits: 4);
            data.auraType = auraType;
            data.attackRange = range;
            data.attackInterval = 1f;
            data.auraEffectValue = effectVal;

            GameObject root = CreateBuildingRoot(name, spr, isTrigger: false);
            AuraTower comp = root.AddComponent<AuraTower>();
            SerializedObject sObj = new SerializedObject(comp);
            sObj.FindProperty("_data").objectReferenceValue = data;
            sObj.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            sObj.FindProperty("_enemyLayerMask").intValue = LayerMask.GetMask("Enemy");
            sObj.ApplyModifiedPropertiesWithoutUndo();

            data.prefab = SavePrefabAndDestroy(root, $"{PrefabsBuildings}/{name}.prefab");
            LinkBuildingKit(data, $"Kit_{name}", 1);
        }

        // ==================== HELPERS: 6 ANIMAL PREFABS ====================

        private static void CreateAnimalPrefab(
            string name, string id, string displayName, AnimalTemperament temperament,
            float hp, float walk, float run, float dmg,
            ItemDataSO meat, int meatAmt, ItemDataSO leather, int leatherAmt, ItemDataSO bone, int boneAmt,
            float scale, Color bodyColor, Color accentColor, GameObject itemDropPrefab)
        {
            AnimalDataSO data = GetOrCreateSO<AnimalDataSO>($"{SoAnimals}/{name}.asset");
            Sprite spr = CreateChibiAnimalSprite($"{ArtRoot}/Spr_{name}.png", bodyColor, accentColor);
            data.animalId = id;
            data.displayName = displayName;
            data.temperament = temperament;
            data.icon = spr;
            data.maxHP = hp;
            data.walkSpeed = walk;
            data.runSpeed = run;
            data.attackDamage = dmg;
            data.meatDropItem = meat;
            data.meatDropAmount = meatAmt;
            data.leatherDropItem = leather;
            data.leatherDropAmount = leatherAmt;
            data.boneDropItem = bone;
            data.boneDropAmount = boneAmt;
            EditorUtility.SetDirty(data);

            GameObject root = new GameObject(name);
            root.transform.localScale = new Vector3(scale, scale, 1f);

            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            ApplySortingLayer(sr, "Entities");

            CircleCollider2D col = root.AddComponent<CircleCollider2D>();
            col.radius = 0.40f;

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            BaseAnimal comp = root.AddComponent<BaseAnimal>();
            SerializedObject sObj = new SerializedObject(comp);
            sObj.FindProperty("_data").objectReferenceValue = data;
            sObj.FindProperty("_itemDropPrefab").objectReferenceValue = itemDropPrefab;
            sObj.FindProperty("_spriteRenderer").objectReferenceValue = sr;
            sObj.ApplyModifiedPropertiesWithoutUndo();

            SavePrefabAndDestroy(root, $"{PrefabsAnimals}/{name}.prefab");
        }

        // ==================== INFRASTRUCTURE PREFABS & SPRITES ====================

        private static GameObject EnsureItemDropPrefab()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab");
            foreach (string g in guids)
            {
                GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
                if (p != null && p.GetComponent<ItemDropPickup>() != null) return p;
            }

            GameObject root = new GameObject("ItemDrop");
            root.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            ApplySortingLayer(sr, "Entities");
            CircleCollider2D col = root.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.5f;

            ItemDropPickup pickup = root.AddComponent<ItemDropPickup>();
            SerializedObject so = new SerializedObject(pickup);
            so.FindProperty("_iconRenderer").objectReferenceValue = sr;
            so.ApplyModifiedPropertiesWithoutUndo();

            return SavePrefabAndDestroy(root, $"{PrefabsWorld}/ItemDrop.prefab");
        }

        private static CannonProjectile EnsureCannonBallPrefab()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab");
            foreach (string g in guids)
            {
                GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
                if (p != null && p.TryGetComponent(out CannonProjectile cp)) return cp;
            }

            Sprite spr = CreateCircleSprite($"{ArtRoot}/Spr_CannonBall.png", new Color(0.15f, 0.15f, 0.18f), new Color(0.38f, 0.38f, 0.42f));
            GameObject root = new GameObject("CannonBall");
            root.transform.localScale = new Vector3(0.35f, 0.35f, 1f);
            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            ApplySortingLayer(sr, "Entities");
            sr.sortingOrder = 20;
            root.AddComponent<CannonProjectile>();

            GameObject saved = SavePrefabAndDestroy(root, $"{PrefabsProjectiles}/CannonBall.prefab");
            return saved.GetComponent<CannonProjectile>();
        }

        private static GameObject CreateBuildingRoot(string name, Sprite spr, bool isTrigger)
        {
            GameObject root = new GameObject(name);
            ApplyBuildingLayer(root);
            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            ApplySortingLayer(sr, "Buildings");

            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = isTrigger;
            col.size = new Vector2(0.92f, 0.92f);
            return root;
        }

        private static Transform CreateTurretAndFirePoint(Transform parent, out Transform turretHead)
        {
            GameObject head = new GameObject("TurretHead");
            head.transform.SetParent(parent, false);
            turretHead = head.transform;

            GameObject fp = new GameObject("FirePoint");
            fp.transform.SetParent(head.transform, false);
            fp.transform.localPosition = new Vector3(0.45f, 0f, 0f);
            return fp.transform;
        }

        private static void FillCommonBuildingData(
            BuildingDataSO data, string id, string displayName, BuildingCategory cat, int tier, float hp, Sprite spr,
            bool hasHealth, int capCost, bool boundary, bool passThrough, int hammerHits)
        {
            data.buildingId = id;
            data.displayName = displayName;
            data.category = cat;
            data.tier = tier;
            data.icon = spr;
            data.gridSize = Vector2Int.one;
            data.hasHealth = hasHealth;
            data.maxHP = hp;
            data.defenseCapCost = capCost;
            data.countsAsBoundary = boundary;
            data.zombiePassThrough = passThrough;
            data.hammerHitsRequired = hammerHits;
        }

        private static void WireBaseBuilding(BaseBuilding comp, BuildingDataSO data, WorldConfigSO worldConfig)
        {
            SerializedObject sObj = new SerializedObject(comp);
            sObj.FindProperty("_data").objectReferenceValue = data;
            sObj.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            sObj.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject SavePrefabAndDestroy(GameObject root, string path)
        {
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static void ApplyBuildingLayer(GameObject go)
        {
            int layer = LayerMask.NameToLayer("Buildings");
            if (layer >= 0) go.layer = layer;
        }

        private static void ApplySortingLayer(SpriteRenderer sr, string layerName)
        {
            int id = SortingLayer.NameToID(layerName);
            if (SortingLayer.IsValid(id)) sr.sortingLayerName = layerName;
        }

        private static T GetOrCreateSO<T>(string path) where T : ScriptableObject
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
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        private static void EnsureFolders(params string[] paths)
        {
            foreach (string p in paths)
                if (!Directory.Exists(p)) Directory.CreateDirectory(p);
            AssetDatabase.Refresh();
        }

        private static Sprite CreateBoxSprite(string path, Color fill, Color border) => CreateRectSprite(path, 64, 64, fill, border);

        private static Sprite CreateRectSprite(string path, int w, int h, Color fill, Color border)
        {
            const int b = 5;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, (x < b || x >= w - b || y < b || y >= h - b) ? border : fill);
            tex.Apply();
            return SaveSprite(tex, path);
        }

        private static Sprite CreateCircleSprite(string path, Color outer, Color inner)
        {
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c) / (s * 0.5f);
                    tex.SetPixel(x, y, d > 0.92f ? Color.clear : (d < 0.52f ? inner : outer));
                }
            }
            tex.Apply();
            return SaveSprite(tex, path);
        }

        private static Sprite CreateChibiAnimalSprite(string path, Color bodyColor, Color accentColor)
        {
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Vector2 body = new Vector2(32f, 28f);
            Vector2 earL = new Vector2(18f, 48f);
            Vector2 earR = new Vector2(46f, 48f);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x, y);
                    float db = Vector2.Distance(p, body);
                    bool ear = Vector2.Distance(p, earL) <= 8f || Vector2.Distance(p, earR) <= 8f;
                    bool eye = Vector2.Distance(p, new Vector2(26f, 31f)) <= 2.4f || Vector2.Distance(p, new Vector2(38f, 31f)) <= 2.4f;
                    if (db <= 20f) tex.SetPixel(x, y, eye ? Color.black : (db > 17f ? accentColor : bodyColor));
                    else if (ear) tex.SetPixel(x, y, accentColor);
                    else tex.SetPixel(x, y, Color.clear);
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
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 64f;
                imp.filterMode = FilterMode.Point;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}