using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Towers;
using SurvivalGame.UI;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click cho Bước 12.3a:
    /// 1) Sinh 8 EquipmentDataSO Áo giáp & Giày (Sắt -> Kim Cương).
    /// 2) Sinh Building_Sapling + Sapling.prefab (SaplingBuilding) & nối 2 chiều với Item_Sapling + Item_Poo + Resource_Tree.
    /// 3) Sinh chuỗi nâng cấp thực địa T2-T3 (Wall T3, Door T2-T3, PowerTower P2-P3, Tesla T2-T3, Cannon T2-T3).
    /// 4) Nâng cấp 2 ô ArmorSlot & ShoesSlot trên BackpackPanel trong 02_Gameplay thành HotbarSlotView hỗ trợ kéo-thả.
    /// 5) Đồng bộ lại toàn bộ Item/Building/Pet vào SaveCatalog_Default.asset.
    /// </summary>
    public static class Step123aExpansionBuilderEditor
    {
        private const string SoItems = "Assets/_Project/ScriptableObjects/Items";
        private const string SoEquipment = "Assets/_Project/ScriptableObjects/Items/Equipment";
        private const string SoBuildings = "Assets/_Project/ScriptableObjects/Buildings";
        private const string SoConfig = "Assets/_Project/ScriptableObjects/Config";

        private const string PrefabsBuildings = "Assets/_Project/Prefabs/Buildings";
        private const string PrefabsWorld = "Assets/_Project/Prefabs/World";
        private const string PrefabsProjectiles = "Assets/_Project/Prefabs/Projectiles";
        private const string ArtRoot = "Assets/_Project/Art/GeneratedPrefabs";
        private const string UiArtFolder = "Assets/_Project/Art/UI/MineStyle";
        private const string GameplayScenePath = "Assets/_Project/Scenes/02_Gameplay.unity";

        private static readonly Color ParchmentSlotColor = new Color(0.84f, 0.71f, 0.52f, 1f);
        private static readonly Color LimeSelectColor = new Color(0.76f, 0.98f, 0.14f, 1f);

        [MenuItem("SurvivalGame/Step 12.3a Setup/1. Bổ sung Giáp-Giày, Mầm cây, Nâng cấp T2-T3 & Đồng bộ SaveCatalog")]
        public static void BuildStep123aExpansion()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolders(SoEquipment, SoBuildings, PrefabsBuildings, ArtRoot);

            WorldConfigSO worldConfig = FindFirstAsset<WorldConfigSO>();
            CannonProjectile cannonBallPrefab = FindCannonBallPrefab();

            // Lấy nguyên liệu nền đã có để nối công thức nâng cấp T2 -> T3
            ItemDataSO stone = AssetDatabase.LoadAssetAtPath<ItemDataSO>(SoItems + "/Item_Stone.asset");
            ItemDataSO coal = AssetDatabase.LoadAssetAtPath<ItemDataSO>(SoItems + "/Item_Coal.asset");
            ItemDataSO iron = AssetDatabase.LoadAssetAtPath<ItemDataSO>(SoItems + "/Item_IronOre.asset");
            ItemDataSO silver = AssetDatabase.LoadAssetAtPath<ItemDataSO>(SoItems + "/Item_SilverOre.asset");
            ItemDataSO gold = AssetDatabase.LoadAssetAtPath<ItemDataSO>(SoItems + "/Item_GoldOre.asset");
            ItemDataSO saplingItem = AssetDatabase.LoadAssetAtPath<ItemDataSO>(SoItems + "/Item_Sapling.asset");
            ItemDataSO pooItem = AssetDatabase.LoadAssetAtPath<ItemDataSO>(SoItems + "/Item_Poo.asset");

            // ==================== 1. SINH 8 EQUIPMENT ÁO GIÁP & GIÀY (SẮT -> KIM CƯƠNG) ====================
            // MaxHP chuẩn FS-07: Gốc 150 + Iron(+50=200) / Silver(+100=250) / Gold(+200=350) / Diamond(+300=450)
            UpsertArmorOrShoes("Equip_Armor_Iron", "armor_iron", "Áo giáp Sắt", EquipmentSlotType.Armor, 3, 50f, 0f, 150, new Color(0.74f, 0.78f, 0.86f));
            UpsertArmorOrShoes("Equip_Armor_Silver", "armor_silver", "Áo giáp Bạc", EquipmentSlotType.Armor, 4, 100f, 0f, 190, new Color(0.88f, 0.92f, 1.0f));
            UpsertArmorOrShoes("Equip_Armor_Gold", "armor_gold", "Áo giáp Vàng", EquipmentSlotType.Armor, 5, 200f, 0f, 230, new Color(0.98f, 0.80f, 0.20f));
            UpsertArmorOrShoes("Equip_Armor_Diamond", "armor_diamond", "Áo giáp Kim Cương", EquipmentSlotType.Armor, 6, 300f, 0f, 300, new Color(0.28f, 0.90f, 0.98f));

            UpsertArmorOrShoes("Equip_Shoes_Iron", "shoes_iron", "Giày Sắt", EquipmentSlotType.Shoes, 3, 0f, 0.4f, 150, new Color(0.68f, 0.72f, 0.80f));
            UpsertArmorOrShoes("Equip_Shoes_Silver", "shoes_silver", "Giày Bạc", EquipmentSlotType.Shoes, 4, 0f, 0.8f, 190, new Color(0.84f, 0.88f, 0.96f));
            UpsertArmorOrShoes("Equip_Shoes_Gold", "shoes_gold", "Giày Vàng", EquipmentSlotType.Shoes, 5, 0f, 1.2f, 230, new Color(0.96f, 0.76f, 0.16f));
            UpsertArmorOrShoes("Equip_Shoes_Diamond", "shoes_diamond", "Giày Kim Cương", EquipmentSlotType.Shoes, 6, 0f, 1.6f, 300, new Color(0.24f, 0.84f, 0.96f));

            // ==================== 2. TẠO CÔNG TRÌNH MẦM CÂY (SAPLING — FS-11) ====================
            BuildSaplingPrefabAndLink(worldConfig, saplingItem, pooItem);

            // ==================== 3. SINH CHUỖI NÂNG CẤP THỰC ĐỊA T2 - T3 ====================
            // 3.1 Tường T3 (Tường Sắt - 900 HP) nối sau Wall_T2
            BuildingDataSO wallT2 = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(SoBuildings + "/Building_Wall_T2.asset");
            BuildingDataSO wallT3 = CreateWallTier("Wall_T3", "wall_t3", "Tường Sắt (T3)", 3, 900f, new Color(0.72f, 0.76f, 0.84f), new Color(0.38f, 0.42f, 0.50f), worldConfig);
            LinkUpgrade(wallT2, wallT3, (iron, 4), (stone, 2));

            // 3.2 Cửa T2 (Cửa Đá - 600 HP) & T3 (Cửa Sắt - 900 HP) nối sau Door_T1
            BuildingDataSO doorT1 = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(SoBuildings + "/Building_Door_T1.asset");
            BuildingDataSO doorT2 = CreateDoorTier("Door_T2", "door_t2", "Cửa Đá (T2)", 2, 600f, new Color(0.56f, 0.58f, 0.62f), new Color(0.82f, 0.84f, 0.88f), worldConfig);
            BuildingDataSO doorT3 = CreateDoorTier("Door_T3", "door_t3", "Cửa Sắt (T3)", 3, 900f, new Color(0.74f, 0.80f, 0.88f), new Color(0.36f, 0.46f, 0.62f), worldConfig);
            LinkUpgrade(doorT1, doorT2, (stone, 4));
            LinkUpgrade(doorT2, doorT3, (iron, 4));

            // 3.3 Power Tower P2 (+240 Cap) & P3 (+360 Cap) nối sau PowerTower_P1
            BuildingDataSO powerP1 = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(SoBuildings + "/Building_PowerTower_P1.asset");
            BuildingDataSO powerP2 = CreatePowerTier("PowerTower_P2", "power_tower_p2", "Tháp Năng Lượng (P2)", 2, 450f, 240, new Color(0.22f, 0.52f, 0.90f), worldConfig);
            BuildingDataSO powerP3 = CreatePowerTier("PowerTower_P3", "power_tower_p3", "Tháp Năng Lượng (P3)", 3, 675f, 360, new Color(0.18f, 0.72f, 0.96f), worldConfig);
            LinkUpgrade(powerP1, powerP2, (iron, 6), (silver, 4), (coal, 4));
            LinkUpgrade(powerP2, powerP3, (silver, 6), (gold, 4), (coal, 6));

            // 3.4 Tháp Điện T2 & T3 nối sau TeslaTower_T1
            BuildingDataSO teslaT1 = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(SoBuildings + "/Building_TeslaTower_T1.asset");
            BuildingDataSO teslaT2 = CreateTeslaTier("TeslaTower_T2", "tesla_t2", "Tháp Điện (T2)", 2, 450f, capCost: 25, dmg: 35f, range: 6.5f, chainR: 2.7f, interval: 1.1f, targets: 2, new Color(0.22f, 0.70f, 0.94f), worldConfig);
            BuildingDataSO teslaT3 = CreateTeslaTier("TeslaTower_T3", "tesla_t3", "Tháp Điện (T3)", 3, 675f, capCost: 35, dmg: 50f, range: 7.0f, chainR: 3.0f, interval: 1.0f, targets: 3, new Color(0.32f, 0.86f, 1.0f), worldConfig);
            LinkUpgrade(teslaT1, teslaT2, (stone, 4), (iron, 6), (silver, 2));
            LinkUpgrade(teslaT2, teslaT3, (iron, 6), (silver, 6), (gold, 2));

            // 3.5 Tháp Pháo T2 & T3 nối sau CannonTower_T1
            BuildingDataSO cannonT1 = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(SoBuildings + "/Building_CannonTower_T1.asset");
            BuildingDataSO cannonT2 = CreateCannonTier("CannonTower_T2", "cannon_t2", "Tháp Pháo (T2)", 2, 450f, capCost: 30, dmg: 75f, range: 8.5f, aoeR: 1.8f, interval: 2.4f, new Color(0.48f, 0.44f, 0.40f), cannonBallPrefab, worldConfig);
            BuildingDataSO cannonT3 = CreateCannonTier("CannonTower_T3", "cannon_t3", "Tháp Pháo (T3)", 3, 675f, capCost: 40, dmg: 105f, range: 9.0f, aoeR: 2.1f, interval: 2.3f, new Color(0.56f, 0.50f, 0.44f), cannonBallPrefab, worldConfig);
            LinkUpgrade(cannonT1, cannonT2, (stone, 6), (iron, 6), (coal, 4));
            LinkUpgrade(cannonT2, cannonT3, (iron, 8), (silver, 4), (coal, 6));

            // ==================== 4. NÂNG CẤP 2 Ô TRANG BỊ TRÊN BACKPACKPANEL (02_GAMEPLAY) ====================
            WireEquipmentSlotsInGameplayScene();

            // ==================== 5. ĐỒNG BỘ SAVECATALOG_DEFAULT ====================
            RefreshSaveCatalog();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Step 12.3a Builder] Hoàn tất! Đã tạo 8 Giáp/Giày, Mầm cây Sapling, chuỗi nâng cấp T2-T3, nối 2 ô Trang bị Ba lô & đồng bộ SaveCatalog_Default!");
        }

        [MenuItem("SurvivalGame/Step 12.3a Setup/2. Cấp đồ Test nhanh Bước 12.3a (Chỉ dùng khi đang Play)")]
        public static void GrantStep123aTestKitInPlayMode()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[Step 12.3a Test] Hãy bấm Play ở 02_Gameplay trước rồi mới bấm lệnh này!");
                return;
            }

            PlayerInventoryController inv = Object.FindFirstObjectByType<PlayerInventoryController>();
            if (inv == null || inv.Model == null) return;

            AddAsset(inv.Model, SoEquipment + "/Equip_Armor_Iron.asset", 1);
            AddAsset(inv.Model, SoEquipment + "/Equip_Armor_Diamond.asset", 1);
            AddAsset(inv.Model, SoEquipment + "/Equip_Shoes_Gold.asset", 1);
            AddAsset(inv.Model, SoItems + "/Item_Sapling.asset", 5);
            AddAsset(inv.Model, SoItems + "/Item_Poo.asset", 3);
            AddAsset(inv.Model, SoItems + "/BuildingKits/Kit_Wall_T1.asset", 3);
            AddAsset(inv.Model, SoItems + "/BuildingKits/Kit_Door_T1.asset", 2);
            AddAsset(inv.Model, SoItems + "/BuildingKits/Kit_TeslaTower_T1.asset", 1);
            AddAsset(inv.Model, SoItems + "/Item_Stone.asset", 20);
            AddAsset(inv.Model, SoItems + "/Item_IronOre.asset", 20);
            AddAsset(inv.Model, SoItems + "/Item_SilverOre.asset", 20);
            AddAsset(inv.Model, SoItems + "/Item_GoldOre.asset", 10);
            AddAsset(inv.Model, SoItems + "/Item_Coal.asset", 20);

            Debug.Log("[Step 12.3a Test] Đã cấp Giáp, Giày, Mầm cây, Poo và nguyên liệu nâng cấp vào Túi đồ!");
        }

        // ==================== HELPERS ====================

        private static void AddAsset(InventoryModel model, string path, int qty)
        {
            ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(path);
            if (item != null) model.AddItem(item, qty);
        }

        private static void UpsertArmorOrShoes(
            string assetName, string id, string displayName, EquipmentSlotType slotType,
            int tier, float maxHpBonus, float speedBonus, int durability, Color color)
        {
            EquipmentDataSO eq = GetOrCreateSO<EquipmentDataSO>($"{SoEquipment}/{assetName}.asset");
            eq.itemId = id;
            eq.displayName = displayName;
            eq.category = slotType == EquipmentSlotType.Armor ? ItemCategory.Armor : ItemCategory.Shoes;
            eq.slotType = slotType;
            eq.toolType = ToolType.Unarmed;
            eq.tier = tier;
            eq.maxStack = 1;
            eq.powerOrDefense = maxHpBonus;
            eq.moveSpeedBonus = speedBonus;
            eq.maxDurability = durability;
            eq.canRepairAtAnvil = true;
            eq.description = slotType == EquipmentSlotType.Armor
                ? $"Mặc vào ô Áo giáp để tăng +{maxHpBonus:F0} Max HP."
                : $"Mặc vào ô Giày để tăng +{speedBonus:F1} tốc độ di chuyển.";

            eq.icon = CreateEquipIconSprite($"{ArtRoot}/Spr_{assetName}.png", slotType == EquipmentSlotType.Armor, color);
            EditorUtility.SetDirty(eq);
        }

        private static void BuildSaplingPrefabAndLink(WorldConfigSO worldConfig, ItemDataSO saplingItem, ItemDataSO pooItem)
        {
            BuildingDataSO data = GetOrCreateSO<BuildingDataSO>($"{SoBuildings}/Building_Sapling.asset");
            Sprite spr = CreateSaplingSprite($"{ArtRoot}/Spr_Bld_Sapling.png");
            GameObject treePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsWorld}/Resource_Tree.prefab");

            data.buildingId = "sapling";
            data.displayName = "Mầm cây";
            data.category = BuildingCategory.Utility;
            data.tier = 1;
            data.icon = spr;
            data.gridSize = Vector2Int.one;
            data.hasHealth = false;
            data.maxHP = 40f;
            data.defenseCapCost = 0;
            data.countsAsBoundary = false;      // D-05: KHÔNG tính biên bo kín
            data.zombiePassThrough = true;      // Đi xuyên qua được
            data.hammerHitsRequired = 1;
            data.saplingGrowDays = 2;
            data.saplingHitsToReclaim = 2;
            data.saplingFertilizerItem = pooItem;
            data.saplingGrownTreePrefab = treePrefab;
            data.returnItemOnDismantle = saplingItem;

            GameObject root = new GameObject("Sapling");
            ApplyBuildingLayer(root);
            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            ApplySortingLayer(sr, "Buildings");

            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = true; // Không chặn bước chân Player & Zombie, vẫn bắt được tương tác 1m
            col.size = new Vector2(0.76f, 0.76f);

            SaplingBuilding comp = root.AddComponent<SaplingBuilding>();
            SerializedObject sObj = new SerializedObject(comp);
            sObj.FindProperty("_data").objectReferenceValue = data;
            sObj.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            sObj.ApplyModifiedPropertiesWithoutUndo();

            data.prefab = SavePrefabAndDestroy(root, $"{PrefabsBuildings}/Sapling.prefab");
            EditorUtility.SetDirty(data);

            if (saplingItem != null)
            {
                saplingItem.category = ItemCategory.BuildingKit;
                saplingItem.buildingToPlace = data;
                saplingItem.icon = spr;
                saplingItem.description = "Chọn trên Hotbar để trồng trên đất trống. Tự lớn sau 2 ngày hoặc bón 1 Phân bón lớn ngay.";
                EditorUtility.SetDirty(saplingItem);
            }
        }

        private static BuildingDataSO CreateWallTier(string name, string id, string displayName, int tier, float hp, Color fill, Color border, WorldConfigSO worldConfig)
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

        private static BuildingDataSO CreateDoorTier(string name, string id, string displayName, int tier, float hp, Color fill, Color border, WorldConfigSO worldConfig)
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

        private static BuildingDataSO CreatePowerTier(string name, string id, string displayName, int tier, float hp, int capBonus, Color fill, WorldConfigSO worldConfig)
        {
            BuildingDataSO data = GetOrCreateSO<BuildingDataSO>($"{SoBuildings}/Building_{name}.asset");
            Sprite spr = CreateBoxSprite($"{ArtRoot}/Spr_Bld_{name}.png", fill, new Color(1f, 0.90f, 0.28f));
            FillCommonBuildingData(data, id, displayName, BuildingCategory.PowerTower, tier, hp, spr, capCost: 0);
            data.defenseCapBonus = capBonus;

            GameObject root = CreateBuildingRoot(name, spr);
            PowerTower comp = root.AddComponent<PowerTower>();
            WireBase(comp, data, worldConfig);

            data.prefab = SavePrefabAndDestroy(root, $"{PrefabsBuildings}/{name}.prefab");
            LinkKit(data, $"Kit_{name}", 1);
            return data;
        }

        private static BuildingDataSO CreateTeslaTier(string name, string id, string displayName, int tier, float hp, int capCost, float dmg, float range, float chainR, float interval, int targets, Color fill, WorldConfigSO worldConfig)
        {
            BuildingDataSO data = GetOrCreateSO<BuildingDataSO>($"{SoBuildings}/Building_{name}.asset");
            Sprite spr = CreateBoxSprite($"{ArtRoot}/Spr_Bld_{name}.png", fill, new Color(0.88f, 0.98f, 1.0f));
            FillCommonBuildingData(data, id, displayName, BuildingCategory.TeslaTower, tier, hp, spr, capCost);
            data.attackDamage = dmg;
            data.attackRange = range;
            data.aoeRadius = chainR;
            data.attackInterval = interval;
            data.maxChainTargets = targets;

            GameObject root = CreateBuildingRoot(name, spr);
            Transform firePoint = CreateTurret(root.transform, out Transform head);

            LineRenderer lr = root.AddComponent<LineRenderer>();
            lr.startWidth = 0.09f;
            lr.endWidth = 0.04f;
            lr.startColor = new Color(0.45f, 0.95f, 1f);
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

        private static BuildingDataSO CreateCannonTier(string name, string id, string displayName, int tier, float hp, int capCost, float dmg, float range, float aoeR, float interval, Color fill, CannonProjectile projectilePrefab, WorldConfigSO worldConfig)
        {
            BuildingDataSO data = GetOrCreateSO<BuildingDataSO>($"{SoBuildings}/Building_{name}.asset");
            Sprite spr = CreateBoxSprite($"{ArtRoot}/Spr_Bld_{name}.png", fill, new Color(0.95f, 0.54f, 0.16f));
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
            foreach (var ing in ingredients)
            {
                if (ing.item != null && ing.amount > 0)
                    current.upgradeIngredients.Add(new RecipeIngredient { item = ing.item, amount = ing.amount });
            }
            EditorUtility.SetDirty(current);
        }

        // ==================== NÂNG CẤP 2 Ô TRANG BỊ TRÊN BACKPACKPANEL ====================

        private static void WireEquipmentSlotsInGameplayScene()
        {
            if (!File.Exists(GameplayScenePath)) return;

            string prevScene = SceneManager.GetActiveScene().path;
            Scene gameplay = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            BackpackPanelView bagView = Object.FindFirstObjectByType<BackpackPanelView>();
            if (bagView != null)
            {
                SerializedObject vSO = new SerializedObject(bagView);
                GameObject panelRoot = vSO.FindProperty("_panelRoot").objectReferenceValue as GameObject;
                Transform equipBox = panelRoot != null ? panelRoot.transform.Find("EquipBox") : null;

                if (equipBox != null)
                {
                    Sprite cornerSpr = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/UI_CornerBracket.png");
                    TMP_FontAsset font = FindProjectVietnameseFont();

                    HotbarSlotView armorSlot = UpgradeStaticSlotToInteractive(equipBox.Find("ArmorSlot"), cornerSpr, font, out Image armorPh);
                    HotbarSlotView shoesSlot = UpgradeStaticSlotToInteractive(equipBox.Find("ShoesSlot"), cornerSpr, font, out Image shoesPh);

                    vSO.FindProperty("_armorSlot").objectReferenceValue = armorSlot;
                    vSO.FindProperty("_shoesSlot").objectReferenceValue = shoesSlot;
                    vSO.FindProperty("_armorPlaceholderIcon").objectReferenceValue = armorPh;
                    vSO.FindProperty("_shoesPlaceholderIcon").objectReferenceValue = shoesPh;
                    vSO.ApplyModifiedPropertiesWithoutUndo();

                    EditorUtility.SetDirty(bagView);
                    EditorSceneManager.SaveScene(gameplay, GameplayScenePath);
                }
            }

            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene) && prevScene != GameplayScenePath)
            {
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
            }
        }

        private static HotbarSlotView UpgradeStaticSlotToInteractive(Transform slotTr, Sprite cornerSpr, TMP_FontAsset font, out Image placeholderIcon)
        {
            placeholderIcon = null;
            if (slotTr == null) return null;

            GameObject slotObj = slotTr.gameObject;
            Image bg = slotObj.GetComponent<Image>();
            if (bg != null) bg.raycastTarget = true;

            Button btn = slotObj.GetComponent<Button>() ?? slotObj.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;

            // Giữ nguyên icon mờ có sẵn làm PlaceholderIcon (khi ô trống)
            Transform oldIconTr = slotTr.Find("Icon");
            Transform phTr = slotTr.Find("PlaceholderIcon");
            if (phTr == null && oldIconTr != null)
            {
                oldIconTr.name = "PlaceholderIcon";
                phTr = oldIconTr;
            }
            if (phTr != null) placeholderIcon = phTr.GetComponent<Image>();

            // Tạo các lớp con chuẩn của HotbarSlotView nếu chưa có
            Image border = EnsureChildImage(slotTr, "SelectionBorder", cornerSpr, LimeSelectColor, -2f, sliced: true);
            border.enabled = false;

            Image itemIcon = EnsureChildImage(slotTr, "EquippedItemIcon", null, Color.white, 10f, sliced: false);
            itemIcon.preserveAspect = true;
            itemIcon.enabled = false;

            TMP_Text fallback = EnsureChildText(slotTr, "FallbackName", font, 11f, TextAlignmentOptions.Center, 4f, 4f, 10f, 10f);
            fallback.textWrappingMode = TextWrappingModes.Normal;
            fallback.enabled = false;

            TMP_Text qty = EnsureChildText(slotTr, "QuantityText", font, 14f, TextAlignmentOptions.TopLeft, 6f, 4f, 4f, 4f);

            HotbarSlotView view = slotObj.GetComponent<HotbarSlotView>() ?? slotObj.AddComponent<HotbarSlotView>();
            SerializedObject sSO = new SerializedObject(view);
            sSO.FindProperty("_slotButton").objectReferenceValue = btn;
            sSO.FindProperty("_backgroundImage").objectReferenceValue = bg;
            sSO.FindProperty("_selectionBorder").objectReferenceValue = border;
            sSO.FindProperty("_iconImage").objectReferenceValue = itemIcon;
            sSO.FindProperty("_keyNumberText").objectReferenceValue = null;
            sSO.FindProperty("_quantityText").objectReferenceValue = qty;
            sSO.FindProperty("_fallbackNameText").objectReferenceValue = fallback;
            sSO.FindProperty("_normalBgColor").colorValue = ParchmentSlotColor;
            sSO.FindProperty("_selectedBgColor").colorValue = new Color(ParchmentSlotColor.r + 0.08f, ParchmentSlotColor.g + 0.08f, ParchmentSlotColor.b + 0.06f, 1f);
            sSO.ApplyModifiedPropertiesWithoutUndo();
            return view;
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

        // ==================== TIỆN ÍCH CHUNG ====================

        private static void LinkKit(BuildingDataSO building, string kitAssetName, int maxStack)
        {
            ItemDataSO kit = GetOrCreateSO<ItemDataSO>($"{SoItems}/BuildingKits/{kitAssetName}.asset");
            kit.itemId = $"kit_{building.buildingId}";
            kit.displayName = building.displayName;
            kit.category = ItemCategory.BuildingKit;
            kit.icon = building.icon;
            kit.maxStack = maxStack;
            kit.buildingToPlace = building;
            kit.description = $"Chọn trên Hotbar và Click trái để đặt {building.displayName}.";
            EditorUtility.SetDirty(kit);

            building.returnItemOnDismantle = kit;
            EditorUtility.SetDirty(building);
        }

        private static void FillCommonBuildingData(BuildingDataSO data, string id, string displayName, BuildingCategory cat, int tier, float hp, Sprite spr, int capCost)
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

        private static Image EnsureChildImage(Transform parent, string name, Sprite spr, Color col, float pad, bool sliced)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);

            Image img = go.GetComponent<Image>() ?? go.AddComponent<Image>();
            img.sprite = spr;
            img.color = col;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text EnsureChildText(Transform parent, string name, TMP_FontAsset font, float size, TextAlignmentOptions align, float l, float r, float t, float b)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>() ?? go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.color = Color.white;
            tmp.alignment = align;
            tmp.fontStyle = FontStyles.Bold;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Sprite CreateEquipIconSprite(string path, bool isArmor, Color mainColor)
        {
            const int s = 64;
            Color dark = mainColor * 0.55f;
            dark.a = 1f;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float u = x / (float)s;
                    float v = y / (float)s;
                    bool shape;
                    if (isArmor)
                    {
                        bool torso = u > 0.24f && u < 0.76f && v > 0.16f && v < 0.78f;
                        bool sleeve = u > 0.12f && u < 0.88f && v > 0.52f && v < 0.78f;
                        bool neck = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.82f)) < 0.13f;
                        shape = (torso || sleeve) && !neck;
                    }
                    else
                    {
                        bool bootL = (u > 0.18f && u < 0.44f && v > 0.22f && v < 0.68f) || (u > 0.12f && u < 0.46f && v > 0.18f && v < 0.36f);
                        bool bootR = (u > 0.56f && u < 0.82f && v > 0.22f && v < 0.68f) || (u > 0.54f && u < 0.88f && v > 0.18f && v < 0.36f);
                        shape = bootL || bootR;
                    }

                    bool rim = shape && ((x % 2 == 0 && (u < 0.18f || u > 0.82f)) || v < 0.24f);
                    tex.SetPixel(x, y, shape ? (rim ? dark : mainColor) : Color.clear);
                }
            }
            tex.Apply();
            return SaveSprite(tex, path);
        }

        private static Sprite CreateSaplingSprite(string path)
        {
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float u = x / (float)s;
                    float v = y / (float)s;
                    bool stem = Mathf.Abs(u - 0.5f) < 0.06f && v > 0.14f && v < 0.52f;
                    bool leafL = Vector2.Distance(new Vector2(u, v), new Vector2(0.36f, 0.58f)) < 0.16f;
                    bool leafR = Vector2.Distance(new Vector2(u, v), new Vector2(0.64f, 0.58f)) < 0.16f;
                    bool leafTop = Vector2.Distance(new Vector2(u, v), new Vector2(0.50f, 0.72f)) < 0.15f;
                    if (leafTop || leafL || leafR) tex.SetPixel(x, y, new Color(0.34f, 0.82f, 0.26f, 1f));
                    else if (stem) tex.SetPixel(x, y, new Color(0.52f, 0.32f, 0.14f, 1f));
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            return SaveSprite(tex, path);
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

        private static CannonProjectile FindCannonBallPrefab()
        {
            GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsProjectiles}/CannonBall.prefab");
            return p != null ? p.GetComponent<CannonProjectile>() : null;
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

        private static List<T> FindAllAssets<T>() where T : Object
        {
            List<T> list = new List<T>();
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            foreach (string g in guids)
            {
                T a = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g));
                if (a != null) list.Add(a);
            }
            return list;
        }

        private static TMP_FontAsset FindProjectVietnameseFont()
        {
            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            TMP_FontAsset fallback = null;
            foreach (string g in guids)
            {
                TMP_FontAsset f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(g));
                if (f == null) continue;
                if (fallback == null) fallback = f;
                if (!f.name.Contains("LiberationSans")) return f;
            }
            return fallback != null ? fallback : TMP_Settings.defaultFontAsset;
        }

        private static void EnsureFolders(params string[] paths)
        {
            foreach (string p in paths)
                if (!Directory.Exists(p)) Directory.CreateDirectory(p);
            AssetDatabase.Refresh();
        }
    }
}