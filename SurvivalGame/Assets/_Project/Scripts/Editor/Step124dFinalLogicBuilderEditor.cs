using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Enemies;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Gameplay.Towers;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click cho Bước 12.4d (Đóng băng 100% logic trước khi chuyển sang Bước 13 Đồ họa):
    /// 1) Mở rộng chuỗi nâng cấp thực địa T4–T6 (Bạc -> Vàng -> Kim Cương) cho Wall, Door, PowerTower (P4–P6), TeslaTower, CannonTower.
    /// 2) Đồng bộ 3 Tháp Đá Nguyên Tố (AuraTower: Healing +3 HP/s Player & +15 HP/s Công trình; SpeedDown -35% tốc chạy/đánh; PowerDown -30% DMG; giá 200 SP).
    /// 3) Áp bảng thời gian nhấn giữ đặt công trình (buildDurationSeconds: 1.0s -> 10.0s) lên toàn bộ BuildingDataSO & cập nhật mô tả Kit.
    /// 4) Nối dây WorldConfig / 2 tay vẩy lắp ráp cho Player + Zombie_Normal + dựng sẵn thanh ngang BuildProgressBar trên 02_Gameplay.
    /// 5) Đồng bộ SaveCatalog_Default.asset cho JSON Save/Load.
    /// </summary>
    public static class Step124dFinalLogicBuilderEditor
    {
        private const string SoItems = "Assets/_Project/ScriptableObjects/Items";
        private const string SoTools = SoItems + "/Tools";
        private const string SoKits = SoItems + "/BuildingKits";
        private const string SoBuildings = "Assets/_Project/ScriptableObjects/Buildings";
        private const string SoRecipes = "Assets/_Project/ScriptableObjects/Recipes";
        private const string SoConfig = "Assets/_Project/ScriptableObjects/Config";

        private const string PrefabsBuildings = "Assets/_Project/Prefabs/Buildings";
        private const string PrefabsEntities = "Assets/_Project/Prefabs/Entities";
        private const string PrefabsProjectiles = "Assets/_Project/Prefabs/Projectiles";
        private const string ArtRoot = "Assets/_Project/Art/GeneratedPrefabs";
        private const string UiArtRoot = "Assets/_Project/Art/UI";
        private const string GameplayScenePath = "Assets/_Project/Scenes/02_Gameplay.unity";

        // Bảng thời gian nhấn giữ đặt công trình chuẩn (1.0s -> 10.0s, Zero-Hardcode lưu trong BuildingDataSO)
        private static readonly Dictionary<string, float> BuildDurationTable = new Dictionary<string, float>
        {
            // Nhóm siêu nhẹ (1.0s - 1.5s)
            { "sapling", 1.0f },
            { "torch", 1.5f },

            // Nhóm đơn giản / cơ bản (2.0s - 3.0s)
            { "trap_wood", 2.0f },
            { "wood_trap", 2.0f },
            { "wall_t1", 2.0f },
            { "campfire", 2.5f },
            { "door_t1", 2.5f },
            { "trap_iron", 3.0f },
            { "iron_trap", 3.0f },
            { "station_worktable", 3.0f },
            { "worktable", 3.0f },

            // Nhóm tiện ích trung cấp & Tường/Cửa T2-T3 (3.5s - 5.0s)
            { "wall_t2", 3.5f },
            { "door_t2", 3.5f },
            { "tent", 4.0f },
            { "storage", 4.0f },
            { "toilet", 4.0f },
            { "wall_t3", 4.5f },
            { "door_t3", 4.5f },
            { "water_purifier", 5.0f },

            // Nhóm Trạm lớn, Tường/Cửa T4-T6 & Tháp T1-T3 (5.5s - 8.0s)
            { "wall_t4", 5.5f },
            { "door_t4", 5.5f },
            { "station_factory", 6.0f },
            { "factory", 6.0f },
            { "station_anvil", 6.0f },
            { "anvil", 6.0f },
            { "power_tower_p1", 6.0f },
            { "tesla_t1", 6.0f },
            { "wall_t5", 6.2f },
            { "door_t5", 6.2f },
            { "cannon_t1", 6.5f },
            { "power_tower_p2", 6.5f },
            { "tesla_t2", 6.8f },
            { "wall_t6", 7.0f },
            { "door_t6", 7.0f },
            { "power_tower_p3", 7.0f },
            { "cannon_t2", 7.2f },
            { "tesla_t3", 7.5f },
            { "cannon_t3", 8.0f },

            // Nhóm công trình cao cấp / cuối game (8.0s - 10.0s)
            { "station_laboratory", 8.0f },
            { "laboratory", 8.0f },
            { "power_tower_p4", 8.5f },
            { "tesla_t4", 8.5f },
            { "cannon_t4", 8.5f },
            { "aura_speed_down", 9.0f },
            { "aura_power_down", 9.0f },
            { "aura_healing", 9.0f },
            { "power_tower_p5", 9.2f },
            { "tesla_t5", 9.2f },
            { "cannon_t5", 9.2f },
            { "power_tower_p6", 10.0f },
            { "tesla_t6", 10.0f },
            { "cannon_t6", 10.0f }
        };

        [MenuItem("SurvivalGame/Step 12.4d Setup/1. Tạo Chuỗi Nâng cấp T4-T6, Bảng Thời gian Xây, 3 Tháp Đá 200SP & Đồng bộ SaveCatalog")]
        public static void SetupStep124d()
        {
            if (Application.isPlaying)
            {
                Debug.LogWarning("[Step 12.4d] Hãy tắt Play Mode trước khi chạy công cụ cài đặt!");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolders(SoKits, SoBuildings, PrefabsBuildings, ArtRoot);

            // 1. Đồng bộ cấu hình WorldConfigSO
            WorldConfigSO worldConfig = EnsureWorldConfigDefaults();
            CannonProjectile cannonBallPrefab = FindCannonBallPrefab();

            // 2. Lấy nguyên liệu khoáng sản cho công thức nâng cấp T4 -> T6
            ItemDataSO coal = AssetDatabase.LoadAssetAtPath<ItemDataSO>(SoItems + "/Item_Coal.asset");
            ItemDataSO iron = AssetDatabase.LoadAssetAtPath<ItemDataSO>(SoItems + "/Item_IronOre.asset");
            ItemDataSO silver = AssetDatabase.LoadAssetAtPath<ItemDataSO>(SoItems + "/Item_SilverOre.asset");
            ItemDataSO gold = AssetDatabase.LoadAssetAtPath<ItemDataSO>(SoItems + "/Item_GoldOre.asset");
            ItemDataSO diamond = AssetDatabase.LoadAssetAtPath<ItemDataSO>(SoItems + "/Item_Diamond.asset");

            // 3. Sinh trọn bộ 15 công trình T4 - T6 (Bạc -> Vàng -> Kim Cương) & nối tiếp sau T3/P3
            BuildT4ToT6UpgradeChains(worldConfig, cannonBallPrefab, coal, iron, silver, gold, diamond);

            // 4. Chuẩn hóa 3 Tháp Đá Nguyên Tố (AuraTower) & nâng giá công thức Laboratory lên 200 SP
            ConfigureAuraTowersAndRecipes(worldConfig);

            // 5. Áp bảng thời gian đặt công trình (buildDurationSeconds: 1.0s -> 10.0s) cho toàn bộ BuildingDataSO & mô tả Kit
            int updatedDurations = ApplyBuildDurationTableToAllBuildings();

            // 6. Nối dây Player.prefab (2 tay vẩy lắp ráp) & Zombie_Normal.prefab (WorldConfigSO)
            WirePlayerPrefab(worldConfig);
            WireZombiePrefab(worldConfig);

            // 7. Mở 02_Gameplay.unity để dựng thanh ngang BuildProgressBar & đồng bộ tham chiếu Scene
            WireGameplayScenePlacementBar(worldConfig);

            // 8. Đồng bộ toàn bộ Item/Building/Pet vào SaveCatalog_Default.asset
            RefreshSaveCatalog();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Step 12.4d Builder] HOÀN TẤT 100% LOGIC! Đã tạo 15 công trình T4-T6, đồng bộ 3 Tháp Đá (200 SP, +3/+15 HP/s), áp thời gian đặt cho {updatedDurations} BuildingDataSO, dựng thanh tiến trình xây & đồng bộ SaveCatalog_Default!");
        }

        [MenuItem("SurvivalGame/Step 12.4d Setup/2. Cấp bộ đồ Test 12.4d (T3-T6, 3 Tháp Đá, Công cụ & +1000 SP) khi Play")]
        public static void GrantStep124dTestKitInPlayMode()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[Step 12.4d Test] Hãy bấm Play tại 02_Gameplay trước rồi mới bấm lệnh này!");
                return;
            }

            PlayerInventoryController inv = Object.FindFirstObjectByType<PlayerInventoryController>();
            PlayerCraftingController crafting = Object.FindFirstObjectByType<PlayerCraftingController>();
            if (inv == null || inv.Model == null) return;

            // Các công trình từ siêu nhẹ (1.0s - 2.5s) đến tháp lớn (6.0s - 9.0s) để test thanh giữ chuột xây & nâng cấp T1->T6
            AddAsset(inv.Model, SoItems + "/Item_Sapling.asset", 3);
            AddAsset(inv.Model, SoKits + "/Kit_Torch.asset", 3);
            AddAsset(inv.Model, SoKits + "/Kit_Wall_T1.asset", 4);
            AddAsset(inv.Model, SoKits + "/Kit_Door_T1.asset", 2);
            AddAsset(inv.Model, SoKits + "/Kit_PowerTower_P1.asset", 2);
            AddAsset(inv.Model, SoKits + "/Kit_TeslaTower_T1.asset", 2);
            AddAsset(inv.Model, SoKits + "/Kit_CannonTower_T1.asset", 2);
            AddAsset(inv.Model, SoKits + "/Kit_AuraTower_Healing.asset", 2);
            AddAsset(inv.Model, SoKits + "/Kit_AuraTower_SpeedDown.asset", 2);
            AddAsset(inv.Model, SoKits + "/Kit_AuraTower_PowerDown.asset", 1);
            AddAsset(inv.Model, SoKits + "/Kit_Station_Laboratory.asset", 1);

            // Công cụ & Nguyên liệu nâng cấp lên tới T6 (Kim Cương)
            AddAsset(inv.Model, SoTools + "/Tool_Hammer.asset", 1);
            AddAsset(inv.Model, SoTools + "/Tool_Wrench.asset", 1);
            AddAsset(inv.Model, SoTools + "/Tool_IronSword.asset", 1);
            AddAsset(inv.Model, SoItems + "/Item_Stone.asset", 40);
            AddAsset(inv.Model, SoItems + "/Item_Coal.asset", 60);
            AddAsset(inv.Model, SoItems + "/Item_IronOre.asset", 50);
            AddAsset(inv.Model, SoItems + "/Item_SilverOre.asset", 60);
            AddAsset(inv.Model, SoItems + "/Item_GoldOre.asset", 60);
            AddAsset(inv.Model, SoItems + "/Item_Diamond.asset", 40);
            AddAsset(inv.Model, SoItems + "/Item_MagicBlue.asset", 10);
            AddAsset(inv.Model, SoItems + "/Item_MagicRed.asset", 10);
            AddAsset(inv.Model, SoItems + "/Item_MagicYellow.asset", 10);

            if (crafting != null && crafting.Wallet != null)
                crafting.Wallet.AddSP(1000);

            Debug.Log("[Step 12.4d Test] Đã cấp Phôi T1, 3 Tháp Đá, Phòng thí nghiệm, Búa/Cờ lê/Kiếm, khoáng sản T2->T6 & +1.000 SP!");
        }

        // ==================== 1. WORLD CONFIG ====================

        private static WorldConfigSO EnsureWorldConfigDefaults()
        {
            WorldConfigSO cfg = AssetDatabase.LoadAssetAtPath<WorldConfigSO>(SoConfig + "/WorldConfig_Default.asset");
            if (cfg == null) cfg = FindFirstAsset<WorldConfigSO>();
            if (cfg == null) return null;

            cfg.zombieBuildingSwitchDistRatio = 0.5f;
            cfg.zombieNearbyBuildingScanRadius = 8f;
            cfg.buildHandWaveFrequency = 14f;
            cfg.buildHandWaveAmplitude = 0.14f;
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        // ==================== 2. CHUỖI NÂNG CẤP T4 -> T6 ====================

        private static void BuildT4ToT6UpgradeChains(
            WorldConfigSO worldConfig,
            CannonProjectile cannonBallPrefab,
            ItemDataSO coal,
            ItemDataSO iron,
            ItemDataSO silver,
            ItemDataSO gold,
            ItemDataSO diamond)
        {
            Color silverFill = new Color(0.86f, 0.90f, 0.96f);
            Color silverRim = new Color(0.46f, 0.54f, 0.66f);
            Color goldFill = new Color(0.98f, 0.80f, 0.22f);
            Color goldRim = new Color(0.62f, 0.44f, 0.08f);
            Color diaFill = new Color(0.30f, 0.90f, 0.98f);
            Color diaRim = new Color(0.10f, 0.48f, 0.64f);

            // 2.1 Wall T4 - T6 (1200 / 1500 / 1800 HP — FS-16 & D-13)
            BuildingDataSO wallT3 = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(SoBuildings + "/Building_Wall_T3.asset");
            BuildingDataSO wallT4 = CreateWallTier("Wall_T4", "wall_t4", "Tường Bạc (T4)", 4, 1200f, silverFill, silverRim, worldConfig);
            BuildingDataSO wallT5 = CreateWallTier("Wall_T5", "wall_t5", "Tường Vàng (T5)", 5, 1500f, goldFill, goldRim, worldConfig);
            BuildingDataSO wallT6 = CreateWallTier("Wall_T6", "wall_t6", "Tường Kim Cương (T6)", 6, 1800f, diaFill, diaRim, worldConfig);

            LinkUpgrade(wallT3, wallT4, (silver, 4), (iron, 2));
            LinkUpgrade(wallT4, wallT5, (gold, 4), (silver, 2));
            LinkUpgrade(wallT5, wallT6, (diamond, 4), (gold, 2));
            ClearUpgrade(wallT6);

            // 2.2 Door T4 - T6 (1200 / 1500 / 1800 HP, 0.96x0.42m — FS-15 & FS-16)
            BuildingDataSO doorT3 = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(SoBuildings + "/Building_Door_T3.asset");
            BuildingDataSO doorT4 = CreateDoorTier("Door_T4", "door_t4", "Cửa Bạc (T4)", 4, 1200f, silverFill, silverRim, worldConfig);
            BuildingDataSO doorT5 = CreateDoorTier("Door_T5", "door_t5", "Cửa Vàng (T5)", 5, 1500f, goldFill, goldRim, worldConfig);
            BuildingDataSO doorT6 = CreateDoorTier("Door_T6", "door_t6", "Cửa Kim Cương (T6)", 6, 1800f, diaFill, diaRim, worldConfig);

            LinkUpgrade(doorT3, doorT4, (silver, 4), (iron, 2));
            LinkUpgrade(doorT4, doorT5, (gold, 4), (silver, 2));
            LinkUpgrade(doorT5, doorT6, (diamond, 4), (gold, 2));
            ClearUpgrade(doorT6);

            // 2.3 Power Tower P4 - P6 (900 / 1125 / 1350 HP; +480 / +600 / +720 Cap — FS-33 & D-18)
            BuildingDataSO powerP3 = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(SoBuildings + "/Building_PowerTower_P3.asset");
            BuildingDataSO powerP4 = CreatePowerTier("PowerTower_P4", "power_tower_p4", "Tháp Năng Lượng (P4)", 4, 900f, 480, new Color(0.72f, 0.84f, 0.98f), worldConfig);
            BuildingDataSO powerP5 = CreatePowerTier("PowerTower_P5", "power_tower_p5", "Tháp Năng Lượng (P5)", 5, 1125f, 600, new Color(0.98f, 0.82f, 0.28f), worldConfig);
            BuildingDataSO powerP6 = CreatePowerTier("PowerTower_P6", "power_tower_p6", "Tháp Năng Lượng (P6)", 6, 1350f, 720, new Color(0.24f, 0.94f, 0.98f), worldConfig);

            LinkUpgrade(powerP3, powerP4, (silver, 8), (gold, 4), (coal, 6));
            LinkUpgrade(powerP4, powerP5, (gold, 8), (diamond, 2), (coal, 8));
            LinkUpgrade(powerP5, powerP6, (diamond, 6), (gold, 4), (coal, 10));
            ClearUpgrade(powerP6);

            // 2.4 Tesla Tower T4 - T6 (900 / 1125 / 1350 HP; Cap 45/55/65; tới 90 DMG, 8.5m, 0.8s, 4 mục tiêu, lan 3.5m — D-17)
            BuildingDataSO teslaT3 = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(SoBuildings + "/Building_TeslaTower_T3.asset");
            BuildingDataSO teslaT4 = CreateTeslaTier("TeslaTower_T4", "tesla_t4", "Tháp Điện Bạc (T4)", 4, 900f, capCost: 45, dmg: 64f, range: 7.5f, chainR: 3.20f, interval: 0.95f, targets: 3, new Color(0.68f, 0.88f, 1.0f), worldConfig);
            BuildingDataSO teslaT5 = CreateTeslaTier("TeslaTower_T5", "tesla_t5", "Tháp Điện Vàng (T5)", 5, 1125f, capCost: 55, dmg: 77f, range: 8.0f, chainR: 3.35f, interval: 0.88f, targets: 4, new Color(0.98f, 0.86f, 0.34f), worldConfig);
            BuildingDataSO teslaT6 = CreateTeslaTier("TeslaTower_T6", "tesla_t6", "Tháp Điện Kim Cương (T6)", 6, 1350f, capCost: 65, dmg: 90f, range: 8.5f, chainR: 3.50f, interval: 0.80f, targets: 4, new Color(0.20f, 0.96f, 1.0f), worldConfig);

            LinkUpgrade(teslaT3, teslaT4, (silver, 8), (gold, 3), (coal, 4));
            LinkUpgrade(teslaT4, teslaT5, (gold, 8), (diamond, 2), (coal, 6));
            LinkUpgrade(teslaT5, teslaT6, (diamond, 6), (gold, 4), (coal, 8));
            ClearUpgrade(teslaT6);

            // 2.5 Cannon Tower T4 - T6 (900 / 1125 / 1350 HP; Cap 50/60/70; tới 190 DMG, 10.5m, 2.0s, AoE 2.8m — D-17)
            BuildingDataSO cannonT3 = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(SoBuildings + "/Building_CannonTower_T3.asset");
            BuildingDataSO cannonT4 = CreateCannonTier("CannonTower_T4", "cannon_t4", "Tháp Pháo Bạc (T4)", 4, 900f, capCost: 50, dmg: 135f, range: 9.5f, aoeR: 2.35f, interval: 2.20f, new Color(0.70f, 0.74f, 0.80f), cannonBallPrefab, worldConfig);
            BuildingDataSO cannonT5 = CreateCannonTier("CannonTower_T5", "cannon_t5", "Tháp Pháo Vàng (T5)", 5, 1125f, capCost: 60, dmg: 162f, range: 10.0f, aoeR: 2.60f, interval: 2.10f, new Color(0.86f, 0.68f, 0.22f), cannonBallPrefab, worldConfig);
            BuildingDataSO cannonT6 = CreateCannonTier("CannonTower_T6", "cannon_t6", "Tháp Pháo Kim Cương (T6)", 6, 1350f, capCost: 70, dmg: 190f, range: 10.5f, aoeR: 2.80f, interval: 2.00f, new Color(0.24f, 0.78f, 0.90f), cannonBallPrefab, worldConfig);

            LinkUpgrade(cannonT3, cannonT4, (silver, 8), (iron, 6), (coal, 6));
            LinkUpgrade(cannonT4, cannonT5, (gold, 8), (diamond, 2), (coal, 8));
            LinkUpgrade(cannonT5, cannonT6, (diamond, 6), (gold, 4), (coal, 10));
            ClearUpgrade(cannonT6);
        }

        // ==================== 3. ĐỒNG BỘ 3 THÁP ĐÁ (200 SP & CHỈ SỐ CHUẨN FS-33) ====================

        private static void ConfigureAuraTowersAndRecipes(WorldConfigSO worldConfig)
        {
            ConfigureSingleAuraSO(SoBuildings + "/Building_AuraTower_SpeedDown.asset", AuraType.SpeedDown, range: 7f, effectPct: 0.35f, playerHeal: 0f, buildingHeal: 0f);
            ConfigureSingleAuraSO(SoBuildings + "/SpeedDownTower_Data.asset", AuraType.SpeedDown, range: 7f, effectPct: 0.35f, playerHeal: 0f, buildingHeal: 0f);

            ConfigureSingleAuraSO(SoBuildings + "/Building_AuraTower_PowerDown.asset", AuraType.PowerDown, range: 7f, effectPct: 0.30f, playerHeal: 0f, buildingHeal: 0f);
            ConfigureSingleAuraSO(SoBuildings + "/PowerDownTower_Data.asset", AuraType.PowerDown, range: 7f, effectPct: 0.30f, playerHeal: 0f, buildingHeal: 0f);

            ConfigureSingleAuraSO(SoBuildings + "/Building_AuraTower_Healing.asset", AuraType.Healing, range: 6f, effectPct: 0.05f, playerHeal: 3f, buildingHeal: 15f);
            ConfigureSingleAuraSO(SoBuildings + "/HealingTower_Data.asset", AuraType.Healing, range: 6f, effectPct: 0.05f, playerHeal: 3f, buildingHeal: 15f);

            WireAuraPrefab(PrefabsBuildings + "/AuraTower_SpeedDown.prefab", worldConfig, isHealing: false);
            WireAuraPrefab(PrefabsBuildings + "/AuraTower_PowerDown.prefab", worldConfig, isHealing: false);
            WireAuraPrefab(PrefabsBuildings + "/AuraTower_Healing.prefab", worldConfig, isHealing: true);

            SetRecipeSpCost(SoRecipes + "/Rec_T3_01_Aura_SpeedDown.asset", 200);
            SetRecipeSpCost(SoRecipes + "/Rec_T3_02_Aura_PowerDown.asset", 200);
            SetRecipeSpCost(SoRecipes + "/Rec_T3_03_Aura_Healing.asset", 200);
        }

        private static void ConfigureSingleAuraSO(
            string path,
            AuraType auraType,
            float range,
            float effectPct,
            float playerHeal,
            float buildingHeal)
        {
            BuildingDataSO data = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(path);
            if (data == null) return;

            data.hasHealth = true;
            data.maxHP = 750f;
            data.defenseCapCost = 0;
            data.countsAsBoundary = true;
            data.zombiePassThrough = false;
            data.attackRange = range;
            data.attackInterval = 1f;
            data.auraType = auraType;
            data.auraEffectValue = effectPct;
            data.auraPlayerHealPerPulse = playerHeal;
            data.auraBuildingFlatHealPerPulse = buildingHeal;
            data.buildDurationSeconds = 9.0f;
            EditorUtility.SetDirty(data);
        }

        private static void WireAuraPrefab(string prefabPath, WorldConfigSO worldConfig, bool isHealing)
        {
            if (!File.Exists(prefabPath)) return;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return;

            try
            {
                if (root.TryGetComponent(out AuraTower aura))
                {
                    SerializedObject so = new SerializedObject(aura);
                    if (worldConfig != null)
                        so.FindProperty("_worldConfig").objectReferenceValue = worldConfig;

                    int enemyMask = LayerMask.GetMask("Enemy");
                    if (enemyMask != 0)
                        so.FindProperty("_enemyLayerMask").intValue = enemyMask;

                    if (isHealing)
                        so.FindProperty("_allyLayerMask").intValue = ~0;

                    so.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void SetRecipeSpCost(string recipePath, int spCost)
        {
            RecipeDataSO rec = AssetDatabase.LoadAssetAtPath<RecipeDataSO>(recipePath);
            if (rec == null) return;

            rec.spCost = spCost;
            EditorUtility.SetDirty(rec);
        }

        // ==================== 4. ÁP BẢNG THỜI GIAN ĐẶT CÔNG TRÌNH (1.0s -> 10.0s) ====================

        private static int ApplyBuildDurationTableToAllBuildings()
        {
            List<BuildingDataSO> allBuildings = FindAllAssets<BuildingDataSO>();
            int count = 0;

            for (int i = 0; i < allBuildings.Count; i++)
            {
                BuildingDataSO b = allBuildings[i];
                if (b == null) continue;

                b.buildDurationSeconds = ResolveBuildDuration(b);
                EditorUtility.SetDirty(b);
                count++;

                if (b.returnItemOnDismantle != null && b.returnItemOnDismantle.category == ItemCategory.BuildingKit)
                {
                    ItemDataSO kit = b.returnItemOnDismantle;
                    kit.description = $"Chọn trên Hotbar và nhấn giữ Chuột trái ({b.buildDurationSeconds:F1}s) để đặt {b.displayName}.";
                    EditorUtility.SetDirty(kit);
                }
            }

            // Đồng bộ thêm các Kit có thể chưa trỏ ngược trong returnItemOnDismantle
            List<ItemDataSO> allItems = FindAllAssets<ItemDataSO>();
            for (int i = 0; i < allItems.Count; i++)
            {
                ItemDataSO item = allItems[i];
                if (item == null || item.category != ItemCategory.BuildingKit || item.buildingToPlace == null)
                    continue;

                float dur = item.buildingToPlace.buildDurationSeconds;
                item.description = $"Chọn trên Hotbar và nhấn giữ Chuột trái ({dur:F1}s) để đặt {item.buildingToPlace.displayName}.";
                EditorUtility.SetDirty(item);
            }

            return count;
        }

        private static float ResolveBuildDuration(BuildingDataSO data)
        {
            if (data == null) return 2.5f;

            if (!string.IsNullOrEmpty(data.buildingId) &&
                BuildDurationTable.TryGetValue(data.buildingId.Trim().ToLowerInvariant(), out float mapped))
            {
                return mapped;
            }

            // Fallback theo Category & Tier để không bao giờ sót SO phụ
            return data.category switch
            {
                BuildingCategory.AuraTower => 9.0f,
                BuildingCategory.PowerTower => Mathf.Clamp(5.5f + data.tier * 0.75f, 6.0f, 10.0f),
                BuildingCategory.TeslaTower => Mathf.Clamp(5.2f + data.tier * 0.80f, 6.0f, 10.0f),
                BuildingCategory.CannonTower => Mathf.Clamp(5.7f + data.tier * 0.72f, 6.5f, 10.0f),
                BuildingCategory.Wall => Mathf.Clamp(1.2f + data.tier * 0.95f, 2.0f, 7.0f),
                BuildingCategory.Door => Mathf.Clamp(1.6f + data.tier * 0.90f, 2.5f, 7.0f),
                BuildingCategory.Trap => data.tier <= 1 ? 2.0f : 3.0f,
                BuildingCategory.CraftingStation => data.tier <= 1 ? 3.0f : (data.tier == 3 ? 8.0f : 6.0f),
                _ => 3.5f
            };
        }

        // ==================== 5. NỐI DÂY PREFAB & SCENE (02_GAMEPLAY) ====================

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
                    WirePlayerControllerFields(pc, worldConfig);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WirePlayerControllerFields(PlayerController pc, WorldConfigSO worldConfig)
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
                if (leftHand != null) so.FindProperty("_leftHand").objectReferenceValue = leftHand;
                if (rightHand != null) so.FindProperty("_rightHand").objectReferenceValue = rightHand;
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
                if (root.TryGetComponent(out BaseZombie zombie))
                {
                    SerializedObject so = new SerializedObject(zombie);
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

        private static void WireGameplayScenePlacementBar(WorldConfigSO worldConfig)
        {
            if (!File.Exists(GameplayScenePath)) return;

            string prevScene = SceneManager.GetActiveScene().path;
            Scene gameplay = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            PlayerController scenePlayer = Object.FindFirstObjectByType<PlayerController>();
            if (scenePlayer != null)
                WirePlayerControllerFields(scenePlayer, worldConfig);

            BuildingPlacementController placement = Object.FindFirstObjectByType<BuildingPlacementController>();
            if (placement != null)
            {
                Sprite unitBarSpr = EnsureUnitWhiteBarSprite(ArtRoot + "/Spr_BuildProgressUnit.png");

                SerializedObject pSO = new SerializedObject(placement);
                if (worldConfig != null)
                    pSO.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
                if (scenePlayer != null)
                    pSO.FindProperty("_playerController").objectReferenceValue = scenePlayer;

                SpriteRenderer ghost = pSO.FindProperty("_ghostRenderer").objectReferenceValue as SpriteRenderer;
                int sortingLayerId = ghost != null ? ghost.sortingLayerID : 0;
                int baseOrder = ghost != null ? ghost.sortingOrder + 25 : 60;

                Transform barRoot = placement.transform.Find("BuildProgressBarRoot");
                if (barRoot == null)
                {
                    GameObject barObj = new GameObject("BuildProgressBarRoot");
                    barObj.transform.SetParent(placement.transform, false);
                    barRoot = barObj.transform;
                }
                barRoot.localPosition = Vector3.zero;
                barRoot.localScale = Vector3.one;

                SpriteRenderer bgSr = EnsureSceneBarPart(barRoot, "ProgressBg", unitBarSpr, new Color(0.08f, 0.06f, 0.05f, 0.92f), sortingLayerId, baseOrder, new Vector3(0.81f, 0.15f, 1f));
                SpriteRenderer trackSr = EnsureSceneBarPart(barRoot, "ProgressTrack", unitBarSpr, new Color(0.22f, 0.20f, 0.18f, 0.92f), sortingLayerId, baseOrder + 1, new Vector3(0.76f, 0.10f, 1f));
                SpriteRenderer fillSr = EnsureSceneBarPart(barRoot, "ProgressFill", unitBarSpr, new Color(0.30f, 0.96f, 0.38f, 0.96f), sortingLayerId, baseOrder + 2, new Vector3(0f, 0.10f, 1f));

                barRoot.gameObject.SetActive(false);

                pSO.FindProperty("_progressBarRoot").objectReferenceValue = barRoot;
                pSO.FindProperty("_progressBgRenderer").objectReferenceValue = bgSr;
                pSO.FindProperty("_progressTrackRenderer").objectReferenceValue = trackSr;
                pSO.FindProperty("_progressFillRenderer").objectReferenceValue = fillSr;
                pSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(placement);
            }

            EditorSceneManager.SaveScene(gameplay, GameplayScenePath);

            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene) && prevScene != GameplayScenePath)
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
        }

        private static SpriteRenderer EnsureSceneBarPart(
            Transform parent,
            string childName,
            Sprite spr,
            Color col,
            int sortingLayerId,
            int sortingOrder,
            Vector3 initialScale)
        {
            Transform tr = parent.Find(childName);
            GameObject go;
            if (tr != null)
            {
                go = tr.gameObject;
            }
            else
            {
                go = new GameObject(childName);
                go.transform.SetParent(parent, false);
            }

            go.transform.localPosition = Vector3.zero;
            go.transform.localScale = initialScale;

            SpriteRenderer sr = GetOrAddComponent<SpriteRenderer>(go);
            sr.sprite = spr;
            sr.color = col;
            sr.sortingLayerID = sortingLayerId;
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        // ==================== HELPERS SINH PREFAB & SO T4-T6 ====================

        private static BuildingDataSO CreateWallTier(
            string name, string id, string displayName, int tier, float hp,
            Color fill, Color border, WorldConfigSO worldConfig)
        {
            BuildingDataSO data = GetOrCreateSO<BuildingDataSO>($"{SoBuildings}/Building_{name}.asset");
            Sprite spr = CreateBoxSprite($"{ArtRoot}/Spr_Bld_{name}.png", fill, border);
            FillCommonBuildingData(data, id, displayName, BuildingCategory.Wall, tier, hp, spr, capCost: 0);

            GameObject root = CreateBuildingRoot(name, spr);
            BaseBuilding comp = root.AddComponent<BaseBuilding>();
            WireBase(comp, data, worldConfig);

            data.prefab = SavePrefabAndDestroy(root, $"{PrefabsBuildings}/{name}.prefab");
            LinkKit(data, $"Kit_{name}", 99);
            return data;
        }

        private static BuildingDataSO CreateDoorTier(
            string name, string id, string displayName, int tier, float hp,
            Color fill, Color border, WorldConfigSO worldConfig)
        {
            BuildingDataSO data = GetOrCreateSO<BuildingDataSO>($"{SoBuildings}/Building_{name}.asset");
            Sprite spr = CreateRectSprite($"{ArtRoot}/Spr_Bld_{name}.png", 64, 20, fill, border);
            FillCommonBuildingData(data, id, displayName, BuildingCategory.Door, tier, hp, spr, capCost: 0);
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
            LinkKit(data, $"Kit_{name}", 99);
            return data;
        }

        private static BuildingDataSO CreatePowerTier(
            string name, string id, string displayName, int tier, float hp, int capBonus,
            Color fill, WorldConfigSO worldConfig)
        {
            BuildingDataSO data = GetOrCreateSO<BuildingDataSO>($"{SoBuildings}/Building_{name}.asset");
            Sprite spr = CreateBoxSprite($"{ArtRoot}/Spr_Bld_{name}.png", fill, new Color(1f, 0.92f, 0.30f));
            FillCommonBuildingData(data, id, displayName, BuildingCategory.PowerTower, tier, hp, spr, capCost: 0);
            data.defenseCapBonus = capBonus;

            GameObject root = CreateBuildingRoot(name, spr);
            PowerTower comp = root.AddComponent<PowerTower>();
            WireBase(comp, data, worldConfig);

            data.prefab = SavePrefabAndDestroy(root, $"{PrefabsBuildings}/{name}.prefab");
            LinkKit(data, $"Kit_{name}", 1);
            return data;
        }

        private static BuildingDataSO CreateTeslaTier(
            string name, string id, string displayName, int tier, float hp,
            int capCost, float dmg, float range, float chainR, float interval, int targets,
            Color fill, WorldConfigSO worldConfig)
        {
            BuildingDataSO data = GetOrCreateSO<BuildingDataSO>($"{SoBuildings}/Building_{name}.asset");
            Sprite spr = CreateBoxSprite($"{ArtRoot}/Spr_Bld_{name}.png", fill, new Color(0.90f, 0.98f, 1.0f));
            FillCommonBuildingData(data, id, displayName, BuildingCategory.TeslaTower, tier, hp, spr, capCost);
            data.attackDamage = dmg;
            data.attackRange = range;
            data.aoeRadius = chainR;
            data.attackInterval = interval;
            data.maxChainTargets = targets;

            GameObject root = CreateBuildingRoot(name, spr);
            Transform firePoint = CreateTurret(root.transform, out Transform head);

            LineRenderer lr = root.AddComponent<LineRenderer>();
            lr.startWidth = 0.10f;
            lr.endWidth = 0.04f;
            lr.startColor = new Color(0.45f, 0.96f, 1f);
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
            tSO.FindProperty("_turretHead").objectReferenceValue = head;
            tSO.FindProperty("_firePoint").objectReferenceValue = firePoint;
            tSO.FindProperty("_enemyLayerMask").intValue = LayerMask.GetMask("Enemy");
            tSO.ApplyModifiedPropertiesWithoutUndo();

            data.prefab = SavePrefabAndDestroy(root, $"{PrefabsBuildings}/{name}.prefab");
            LinkKit(data, $"Kit_{name}", 1);
            return data;
        }

        private static BuildingDataSO CreateCannonTier(
            string name, string id, string displayName, int tier, float hp,
            int capCost, float dmg, float range, float aoeR, float interval,
            Color fill, CannonProjectile projectilePrefab, WorldConfigSO worldConfig)
        {
            BuildingDataSO data = GetOrCreateSO<BuildingDataSO>($"{SoBuildings}/Building_{name}.asset");
            Sprite spr = CreateBoxSprite($"{ArtRoot}/Spr_Bld_{name}.png", fill, new Color(0.96f, 0.56f, 0.16f));
            FillCommonBuildingData(data, id, displayName, BuildingCategory.CannonTower, tier, hp, spr, capCost);
            data.attackDamage = dmg;
            data.attackRange = range;
            data.aoeRadius = aoeR;
            data.attackInterval = interval;

            GameObject root = CreateBuildingRoot(name, spr);
            Transform firePoint = CreateTurret(root.transform, out Transform head);

            ArcAoEStrategy strat = root.AddComponent<ArcAoEStrategy>();
            SerializedObject stSO = new SerializedObject(strat);
            stSO.FindProperty("_projectilePrefab").objectReferenceValue = projectilePrefab;
            stSO.FindProperty("_poolKey").stringValue = "CannonBall";
            stSO.ApplyModifiedPropertiesWithoutUndo();

            BaseTower tower = root.AddComponent<BaseTower>();
            SerializedObject tSO = new SerializedObject(tower);
            tSO.FindProperty("_data").objectReferenceValue = data;
            tSO.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            tSO.FindProperty("_turretHead").objectReferenceValue = head;
            tSO.FindProperty("_firePoint").objectReferenceValue = firePoint;
            tSO.FindProperty("_enemyLayerMask").intValue = LayerMask.GetMask("Enemy");
            tSO.ApplyModifiedPropertiesWithoutUndo();

            data.prefab = SavePrefabAndDestroy(root, $"{PrefabsBuildings}/{name}.prefab");
            LinkKit(data, $"Kit_{name}", 1);
            return data;
        }

        private static void LinkUpgrade(BuildingDataSO current, BuildingDataSO next, params (ItemDataSO item, int amount)[] ingredients)
        {
            if (current == null || next == null) return;

            current.nextUpgrade = next;
            current.upgradeIngredients = new List<RecipeIngredient>();
            for (int i = 0; i < ingredients.Length; i++)
            {
                if (ingredients[i].item != null && ingredients[i].amount > 0)
                    current.upgradeIngredients.Add(new RecipeIngredient { item = ingredients[i].item, amount = ingredients[i].amount });
            }
            EditorUtility.SetDirty(current);
        }

        private static void ClearUpgrade(BuildingDataSO topTier)
        {
            if (topTier == null) return;
            topTier.nextUpgrade = null;
            topTier.upgradeIngredients = new List<RecipeIngredient>();
            EditorUtility.SetDirty(topTier);
        }

        private static void LinkKit(BuildingDataSO building, string kitAssetName, int maxStack)
        {
            ItemDataSO kit = GetOrCreateSO<ItemDataSO>($"{SoKits}/{kitAssetName}.asset");
            kit.itemId = $"kit_{building.buildingId}";
            kit.displayName = building.displayName;
            kit.category = ItemCategory.BuildingKit;
            kit.icon = building.icon;
            kit.maxStack = maxStack;
            kit.buildingToPlace = building;
            EditorUtility.SetDirty(kit);

            building.returnItemOnDismantle = kit;
            EditorUtility.SetDirty(building);
        }

        private static void FillCommonBuildingData(
            BuildingDataSO data, string id, string displayName,
            BuildingCategory cat, int tier, float hp, Sprite spr, int capCost)
        {
            data.buildingId = id;
            data.displayName = displayName;
            data.category = cat;
            data.tier = tier;
            data.icon = spr;
            data.gridSize = Vector2Int.one;
            data.hasHealth = true;
            data.maxHP = hp;
            data.defenseCapCost = capCost;
            data.countsAsBoundary = true;
            data.zombiePassThrough = false;
            data.hammerHitsRequired = 4;
            data.buildDurationSeconds = ResolveBuildDuration(data);
        }

        private static GameObject CreateBuildingRoot(string name, Sprite spr)
        {
            GameObject root = new GameObject(name);
            ApplyBuildingLayer(root);
            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            ApplySortingLayer(sr, "Buildings");

            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = new Vector2(0.92f, 0.92f);
            return root;
        }

        private static Transform CreateTurret(Transform parent, out Transform head)
        {
            GameObject h = new GameObject("TurretHead");
            h.transform.SetParent(parent, false);
            head = h.transform;

            GameObject fp = new GameObject("FirePoint");
            fp.transform.SetParent(h.transform, false);
            fp.transform.localPosition = new Vector3(0.45f, 0f, 0f);
            return fp.transform;
        }

        private static void WireBase(BaseBuilding comp, BuildingDataSO data, WorldConfigSO worldConfig)
        {
            SerializedObject sObj = new SerializedObject(comp);
            sObj.FindProperty("_data").objectReferenceValue = data;
            sObj.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            sObj.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void RefreshSaveCatalog()
        {
            string catalogPath = SoConfig + "/SaveCatalog_Default.asset";
            SaveCatalogSO catalog = AssetDatabase.LoadAssetAtPath<SaveCatalogSO>(catalogPath);
            if (catalog == null)
            {
                EnsureFolders(SoConfig);
                catalog = ScriptableObject.CreateInstance<SaveCatalogSO>();
                AssetDatabase.CreateAsset(catalog, catalogPath);
            }

            catalog.items = FindAllAssets<ItemDataSO>();
            catalog.buildings = FindAllAssets<BuildingDataSO>();
            catalog.pets = FindAllAssets<PetDataSO>();
            EditorUtility.SetDirty(catalog);
        }

        private static Sprite CreateBoxSprite(string path, Color fill, Color border) =>
            CreateRectSprite(path, 64, 64, fill, border);

        private static Sprite CreateRectSprite(string path, int w, int h, Color fill, Color border)
        {
            const int b = 5;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool isRim = x < b || x >= w - b || y < b || y >= h - b;
                    bool isInnerHighlight = !isRim && (x == b + 2 || y == h - b - 3);
                    Color pixel = isRim ? border : (isInnerHighlight ? Color.Lerp(fill, Color.white, 0.35f) : fill);
                    tex.SetPixel(x, y, pixel);
                }
            }
            tex.Apply();
            return SaveSprite(tex, path, 64f);
        }

        private static Sprite EnsureUnitWhiteBarSprite(string path)
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply();
            // 4x4 px với PPU = 4 -> 1.0 x 1.0 Unity Unit chuẩn lưới
            return SaveSprite(tex, path, 4f);
        }

        private static Sprite SaveSprite(Texture2D tex, string path, float ppu)
        {
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = ppu;
                imp.filterMode = FilterMode.Point;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static CannonProjectile FindCannonBallPrefab()
        {
            GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsProjectiles}/CannonBall.prefab");
            if (p != null && p.TryGetComponent(out CannonProjectile proj))
                return proj;
            return null;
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

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            if (go.TryGetComponent(out T existing))
                return existing;
            return go.AddComponent<T>();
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

        private static void AddAsset(InventoryModel model, string path, int qty)
        {
            ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(path);
            if (item != null) model.AddItem(item, qty);
        }

        private static void EnsureFolders(params string[] paths)
        {
            for (int i = 0; i < paths.Length; i++)
            {
                if (!Directory.Exists(paths[i]))
                    Directory.CreateDirectory(paths[i]);
            }
            AssetDatabase.Refresh();
        }
    }
}

