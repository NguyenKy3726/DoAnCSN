using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Inventory;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click cho Bước 12.3b + Hệ Vật chứa Nước D-19:
    /// 1) Sinh/Đồng bộ 6 vật phẩm Chai & Xô (Rỗng / Nước bẩn / Nước sạch) & nối dây vào Building_WaterPurifier.
    /// 2) Nạp nguyên liệu sửa Anvil (D-19) cho 18 Công cụ/Vũ khí & 8 Giáp/Giày.
    /// 3) Sinh trọn bộ 53 công thức T0-T4 (Worktable 38 món sắp đúng 4 trang lưới 2x6) & đồng bộ SaveCatalog_Default.
    /// </summary>
    public static class RecipeCatalogBuilderEditor
    {
        private const string SoItems = "Assets/_Project/ScriptableObjects/Items";
        private const string SoTools = SoItems + "/Tools";
        private const string SoEquipment = SoItems + "/Equipment";
        private const string SoKits = SoItems + "/BuildingKits";
        private const string SoBuildings = "Assets/_Project/ScriptableObjects/Buildings";
        private const string SoRecipes = "Assets/_Project/ScriptableObjects/Recipes";
        private const string SoConfig = "Assets/_Project/ScriptableObjects/Config";
        private const string ArtRoot = "Assets/_Project/Art/GeneratedPrefabs";
        private const string GameplayScenePath = "Assets/_Project/Scenes/02_Gameplay.unity";

        private static Dictionary<string, ItemDataSO> _itemById;

        [MenuItem("SurvivalGame/Step 12.3b Setup/1. Sinh Hệ Chai-Xô D-19, 53 Công thức T0-T4 & Đồng bộ SaveCatalog")]
        public static void BuildCanonicalRecipesAndContainers()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolder(SoItems);
            EnsureFolder(SoRecipes);
            EnsureFolder(SoConfig);
            EnsureFolder(ArtRoot);

            // ==================== 1. ĐỒNG BỘ HỆ VẬT CHỨA NƯỚC D-19 (CHAI 1 ĐV / XÔ 2 ĐV) ====================
            EnsureWaterContainersAndLinkPurifier(
                out ItemDataSO emptyBottle,
                out ItemDataSO emptyBucket);

            BuildItemLookupCache();

            // ==================== 2. TRA CỨU TOÀN BỘ VẬT PHẨM ====================
            ItemDataSO wood = FindItem(SoItems + "/Item_Wood.asset", "wood");
            ItemDataSO stone = FindItem(SoItems + "/Item_Stone.asset", "stone");
            ItemDataSO coal = FindItem(SoItems + "/Item_Coal.asset", "coal");
            ItemDataSO sand = FindItem(SoItems + "/Item_Sand.asset", "sand");
            ItemDataSO iron = FindItem(SoItems + "/Item_IronOre.asset", "iron_ore");
            ItemDataSO silver = FindItem(SoItems + "/Item_SilverOre.asset", "silver_ore");
            ItemDataSO gold = FindItem(SoItems + "/Item_GoldOre.asset", "gold_ore");
            ItemDataSO diamond = FindItem(SoItems + "/Item_Diamond.asset", "diamond");
            ItemDataSO magicBlue = FindItem(SoItems + "/Item_MagicBlue.asset", "magic_blue");
            ItemDataSO magicRed = FindItem(SoItems + "/Item_MagicRed.asset", "magic_red");
            ItemDataSO magicYellow = FindItem(SoItems + "/Item_MagicYellow.asset", "magic_yellow");
            ItemDataSO grass = FindItem(SoItems + "/Item_Grass.asset", "grass");
            ItemDataSO flower = FindItem(SoItems + "/Item_WhiteFlower.asset", "white_flower");
            ItemDataSO bone = FindItem(SoItems + "/Item_Bone.asset", "bone");
            ItemDataSO leather = FindItem(SoItems + "/Item_Leather.asset", "leather");
            ItemDataSO rawMeat = FindItem(SoItems + "/Item_RawMeat.asset", "raw_meat");
            ItemDataSO cookedMeat = FindItem(SoItems + "/Item_CookedMeat.asset", "cooked_meat");
            ItemDataSO bandage = FindItem(SoItems + "/Item_Bandage.asset", "bandage");

            EquipmentDataSO woodAxe = FindEquip(SoTools + "/Tool_WoodAxe.asset", "wood_axe");
            EquipmentDataSO woodPick = FindEquip(SoTools + "/Tool_WoodPickaxe.asset", "wood_pickaxe");
            EquipmentDataSO woodSword = FindEquip(SoTools + "/Tool_WoodSword.asset", "wood_sword");
            EquipmentDataSO stoneAxe = FindEquip(SoTools + "/Tool_StoneAxe.asset", "stone_axe");
            EquipmentDataSO stonePick = FindEquip(SoTools + "/Tool_StonePickaxe.asset", "stone_pickaxe");
            EquipmentDataSO stoneSword = FindEquip(SoTools + "/Tool_StoneSword.asset", "stone_sword");
            EquipmentDataSO ironAxe = FindEquip(SoTools + "/Tool_IronAxe.asset", "iron_axe");
            EquipmentDataSO ironPick = FindEquip(SoTools + "/Tool_IronPickaxe.asset", "iron_pickaxe");
            EquipmentDataSO ironSword = FindEquip(SoTools + "/Tool_IronSword.asset", "iron_sword");
            EquipmentDataSO silverAxe = FindEquip(SoTools + "/Tool_SilverAxe.asset", "silver_axe");
            EquipmentDataSO silverPick = FindEquip(SoTools + "/Tool_SilverPickaxe.asset", "silver_pickaxe");
            EquipmentDataSO silverSword = FindEquip(SoTools + "/Tool_SilverSword.asset", "silver_sword");
            EquipmentDataSO goldAxe = FindEquip(SoTools + "/Tool_GoldAxe.asset", "gold_axe");
            EquipmentDataSO goldPick = FindEquip(SoTools + "/Tool_GoldPickaxe.asset", "gold_pickaxe");
            EquipmentDataSO goldSword = FindEquip(SoTools + "/Tool_GoldSword.asset", "gold_sword");
            EquipmentDataSO diamondAxe = FindEquip(SoTools + "/Tool_DiamondAxe.asset", "diamond_axe");
            EquipmentDataSO diamondPick = FindEquip(SoTools + "/Tool_DiamondPickaxe.asset", "diamond_pickaxe");
            EquipmentDataSO diamondSword = FindEquip(SoTools + "/Tool_DiamondSword.asset", "diamond_sword");
            EquipmentDataSO wrench = FindEquip(SoTools + "/Tool_Wrench.asset", "wrench");
            EquipmentDataSO hammer = FindEquip(SoTools + "/Tool_Hammer.asset", "hammer");

            EquipmentDataSO armorIron = FindEquip(SoEquipment + "/Equip_Armor_Iron.asset", "armor_iron");
            EquipmentDataSO armorSilver = FindEquip(SoEquipment + "/Equip_Armor_Silver.asset", "armor_silver");
            EquipmentDataSO armorGold = FindEquip(SoEquipment + "/Equip_Armor_Gold.asset", "armor_gold");
            EquipmentDataSO armorDiamond = FindEquip(SoEquipment + "/Equip_Armor_Diamond.asset", "armor_diamond");
            EquipmentDataSO shoesIron = FindEquip(SoEquipment + "/Equip_Shoes_Iron.asset", "shoes_iron");
            EquipmentDataSO shoesSilver = FindEquip(SoEquipment + "/Equip_Shoes_Silver.asset", "shoes_silver");
            EquipmentDataSO shoesGold = FindEquip(SoEquipment + "/Equip_Shoes_Gold.asset", "shoes_gold");
            EquipmentDataSO shoesDiamond = FindEquip(SoEquipment + "/Equip_Shoes_Diamond.asset", "shoes_diamond");

            ItemDataSO kitWorktable = FindItem(SoKits + "/Kit_Station_Worktable.asset", "kit_station_worktable") ?? FindItem(SoKits + "/Kit_Worktable.asset", "kit_worktable");
            ItemDataSO kitCampfire = FindItem(SoKits + "/Kit_Campfire.asset", "kit_campfire");
            ItemDataSO kitTorch = FindItem(SoKits + "/Kit_Torch.asset", "kit_torch");
            ItemDataSO kitWoodTrap = FindItem(SoKits + "/Kit_WoodTrap.asset", "kit_trap_wood") ?? FindItem(SoKits + "/Kit_WoodTrap.asset", "kit_wood_trap");
            ItemDataSO kitToilet = FindItem(SoKits + "/Kit_Toilet.asset", "kit_toilet");
            ItemDataSO kitPurifier = FindItem(SoKits + "/Kit_WaterPurifier.asset", "kit_water_purifier");
            ItemDataSO kitTent = FindItem(SoKits + "/Kit_Tent.asset", "kit_tent");
            ItemDataSO kitStorage = FindItem(SoKits + "/Kit_Storage.asset", "kit_storage");
            ItemDataSO kitFactory = FindItem(SoKits + "/Kit_Station_Factory.asset", "kit_station_factory") ?? FindItem(SoKits + "/Kit_Factory.asset", "kit_factory");
            ItemDataSO kitAnvil = FindItem(SoKits + "/Kit_Station_Anvil.asset", "kit_station_anvil") ?? FindItem(SoKits + "/Kit_Anvil.asset", "kit_anvil");
            ItemDataSO kitWallT1 = FindItem(SoKits + "/Kit_Wall_T1.asset", "kit_wall_t1");
            ItemDataSO kitWallT2 = FindItem(SoKits + "/Kit_Wall_T2.asset", "kit_wall_t2");
            ItemDataSO kitDoorT1 = FindItem(SoKits + "/Kit_Door_T1.asset", "kit_door_t1");
            ItemDataSO kitIronTrap = FindItem(SoKits + "/Kit_IronTrap.asset", "kit_trap_iron");
            ItemDataSO kitPowerP1 = FindItem(SoKits + "/Kit_PowerTower_P1.asset", "kit_power_tower_p1");
            ItemDataSO kitTeslaT1 = FindItem(SoKits + "/Kit_TeslaTower_T1.asset", "kit_tesla_t1");
            ItemDataSO kitCannonT1 = FindItem(SoKits + "/Kit_CannonTower_T1.asset", "kit_cannon_t1");
            ItemDataSO kitLab = FindItem(SoKits + "/Kit_Station_Laboratory.asset", "kit_station_laboratory") ?? FindItem(SoKits + "/Kit_Laboratory.asset", "kit_laboratory");
            ItemDataSO kitAuraBlue = FindItem(SoKits + "/Kit_AuraTower_SpeedDown.asset", "kit_aura_speed_down");
            ItemDataSO kitAuraRed = FindItem(SoKits + "/Kit_AuraTower_PowerDown.asset", "kit_aura_power_down");
            ItemDataSO kitAuraYellow = FindItem(SoKits + "/Kit_AuraTower_Healing.asset", "kit_aura_healing");

            // ==================== 3. NGUYÊN LIỆU SỬA ANVIL (D-19) ====================
            SetRepairCost(woodAxe, (wood, 1)); SetRepairCost(woodPick, (wood, 1)); SetRepairCost(woodSword, (wood, 1));
            SetRepairCost(stoneAxe, (stone, 1)); SetRepairCost(stonePick, (stone, 1)); SetRepairCost(stoneSword, (stone, 1));
            SetRepairCost(ironAxe, (iron, 1)); SetRepairCost(ironPick, (iron, 1)); SetRepairCost(ironSword, (iron, 1));
            SetRepairCost(silverAxe, (silver, 1)); SetRepairCost(silverPick, (silver, 1)); SetRepairCost(silverSword, (silver, 1));
            SetRepairCost(goldAxe, (gold, 1)); SetRepairCost(goldPick, (gold, 1)); SetRepairCost(goldSword, (gold, 1));
            SetRepairCost(diamondAxe, (diamond, 1)); SetRepairCost(diamondPick, (diamond, 1)); SetRepairCost(diamondSword, (diamond, 1));

            SetRepairCost(armorIron, (iron, 1), (leather, 1));
            SetRepairCost(armorSilver, (silver, 1), (leather, 1));
            SetRepairCost(armorGold, (gold, 1), (leather, 1));
            SetRepairCost(armorDiamond, (diamond, 1), (leather, 1));
            SetRepairCost(shoesIron, (iron, 1), (leather, 1));
            SetRepairCost(shoesSilver, (silver, 1), (leather, 1));
            SetRepairCost(shoesGold, (gold, 1), (leather, 1));
            SetRepairCost(shoesDiamond, (diamond, 1), (leather, 1));

            if (wrench != null) { wrench.canRepairAtAnvil = false; wrench.repairIngredients.Clear(); EditorUtility.SetDirty(wrench); }
            if (hammer != null) { hammer.canRepairAtAnvil = false; hammer.repairIngredients.Clear(); EditorUtility.SetDirty(hammer); }

            // ==================== 4. SINH TRỌN BỘ 53 CÔNG THỨC T0-T4 ====================
            ClearOldRecipesInFolder();
            List<RecipeDataSO> allRecipes = new List<RecipeDataSO>();

            // --- TIER 0: TAY KHÔNG / BA LÔ (4 món) ---
            AddRecipe(allRecipes, "Rec_T0_Worktable", 0, kitWorktable, 1, 0, (wood, 6));
            AddRecipe(allRecipes, "Rec_T0_Campfire", 0, kitCampfire, 1, 0, (wood, 4), (coal, 4));
            AddRecipe(allRecipes, "Rec_T0_Torch", 0, kitTorch, 1, 0, (wood, 2), (coal, 2));
            AddRecipe(allRecipes, "Rec_T0_WoodTrap", 0, kitWoodTrap, 1, 0, (wood, 3), (bone, 1));

            // --- TIER 1: WORKTABLE — TRANG 1 (12 món: Sinh tồn, Nước, Hạ tầng & Dụng cụ sửa/tháo) ---
            AddRecipe(allRecipes, "Rec_T1_01_CookedMeat", 1, cookedMeat, 1, 0, (rawMeat, 1), (coal, 1));
            AddRecipe(allRecipes, "Rec_T1_02_Bandage", 1, bandage, 1, 0, (grass, 2), (flower, 1));
            AddRecipe(allRecipes, "Rec_T1_03_EmptyBottle", 1, emptyBottle, 1, 0, (sand, 2));
            AddRecipe(allRecipes, "Rec_T1_04_EmptyBucket", 1, emptyBucket, 1, 0, (iron, 3));
            AddRecipe(allRecipes, "Rec_T1_05_Tent", 1, kitTent, 1, 0, (wood, 6), (leather, 4));
            AddRecipe(allRecipes, "Rec_T1_06_Storage", 1, kitStorage, 1, 0, (wood, 8), (iron, 2));
            AddRecipe(allRecipes, "Rec_T1_07_WaterPurifier", 1, kitPurifier, 1, 0, (wood, 4), (sand, 4), (iron, 2));
            AddRecipe(allRecipes, "Rec_T1_08_Toilet", 1, kitToilet, 1, 0, (wood, 6), (stone, 4));
            AddRecipe(allRecipes, "Rec_T1_09_Factory", 1, kitFactory, 1, 0, (stone, 8), (iron, 6), (coal, 4));
            AddRecipe(allRecipes, "Rec_T1_10_Anvil", 1, kitAnvil, 1, 0, (iron, 8), (silver, 4));
            AddRecipe(allRecipes, "Rec_T1_11_Wrench", 1, wrench, 1, 0, (iron, 3), (stone, 2));
            AddRecipe(allRecipes, "Rec_T1_12_Hammer", 1, hammer, 1, 0, (wood, 3), (iron, 3));

            // --- TIER 1: WORKTABLE — TRANG 2 (12 món: Công cụ/Vũ khí Gỗ -> Đá -> Sắt + Giáp/Giày Sắt) ---
            AddRecipe(allRecipes, "Rec_T1_13_WoodAxe", 1, woodAxe, 1, 0, (wood, 4));
            AddRecipe(allRecipes, "Rec_T1_14_WoodPickaxe", 1, woodPick, 1, 0, (wood, 4));
            AddRecipe(allRecipes, "Rec_T1_15_WoodSword", 1, woodSword, 1, 0, (wood, 5));
            AddRecipe(allRecipes, "Rec_T1_16_StoneAxe", 1, stoneAxe, 1, 0, (wood, 3), (stone, 4));
            AddRecipe(allRecipes, "Rec_T1_17_StonePickaxe", 1, stonePick, 1, 0, (wood, 3), (stone, 4));
            AddRecipe(allRecipes, "Rec_T1_18_StoneSword", 1, stoneSword, 1, 0, (wood, 3), (stone, 4));
            AddRecipe(allRecipes, "Rec_T1_19_IronAxe", 1, ironAxe, 1, 0, (wood, 3), (iron, 4));
            AddRecipe(allRecipes, "Rec_T1_20_IronPickaxe", 1, ironPick, 1, 0, (wood, 3), (iron, 4));
            AddRecipe(allRecipes, "Rec_T1_21_IronSword", 1, ironSword, 1, 0, (wood, 3), (iron, 4));
            AddRecipe(allRecipes, "Rec_T1_22_ArmorIron", 1, armorIron, 1, 0, (iron, 4), (leather, 2));
            AddRecipe(allRecipes, "Rec_T1_23_ShoesIron", 1, shoesIron, 1, 0, (iron, 3), (leather, 2));
            AddRecipe(allRecipes, "Rec_T1_24_SilverAxe", 1, silverAxe, 1, 0, (iron, 2), (silver, 4));

            // --- TIER 1: WORKTABLE — TRANG 3 (12 món: Bạc, Vàng & Kim Cương) ---
            AddRecipe(allRecipes, "Rec_T1_25_SilverPickaxe", 1, silverPick, 1, 0, (iron, 2), (silver, 4));
            AddRecipe(allRecipes, "Rec_T1_26_SilverSword", 1, silverSword, 1, 0, (iron, 2), (silver, 4));
            AddRecipe(allRecipes, "Rec_T1_27_ArmorSilver", 1, armorSilver, 1, 0, (silver, 4), (leather, 2));
            AddRecipe(allRecipes, "Rec_T1_28_ShoesSilver", 1, shoesSilver, 1, 0, (silver, 3), (leather, 2));
            AddRecipe(allRecipes, "Rec_T1_29_GoldAxe", 1, goldAxe, 1, 0, (silver, 2), (gold, 4));
            AddRecipe(allRecipes, "Rec_T1_30_GoldPickaxe", 1, goldPick, 1, 0, (silver, 2), (gold, 4));
            AddRecipe(allRecipes, "Rec_T1_31_GoldSword", 1, goldSword, 1, 0, (silver, 2), (gold, 4));
            AddRecipe(allRecipes, "Rec_T1_32_ArmorGold", 1, armorGold, 1, 0, (gold, 4), (leather, 2));
            AddRecipe(allRecipes, "Rec_T1_33_ShoesGold", 1, shoesGold, 1, 0, (gold, 3), (leather, 2));
            AddRecipe(allRecipes, "Rec_T1_34_DiamondAxe", 1, diamondAxe, 1, 0, (gold, 2), (diamond, 4));
            AddRecipe(allRecipes, "Rec_T1_35_DiamondPickaxe", 1, diamondPick, 1, 0, (gold, 2), (diamond, 4));
            AddRecipe(allRecipes, "Rec_T1_36_DiamondSword", 1, diamondSword, 1, 0, (gold, 2), (diamond, 4));

            // --- TIER 1: WORKTABLE — TRANG 4 (2 món: Giáp & Giày Kim Cương) ---
            AddRecipe(allRecipes, "Rec_T1_37_ArmorDiamond", 1, armorDiamond, 1, 0, (diamond, 4), (leather, 2));
            AddRecipe(allRecipes, "Rec_T1_38_ShoesDiamond", 1, shoesDiamond, 1, 0, (diamond, 3), (leather, 2));

            // --- TIER 2: FACTORY (7 phôi Bậc 1) ---
            AddRecipe(allRecipes, "Rec_T2_01_Wall_T1", 2, kitWallT1, 1, 0, (wood, 4));
            AddRecipe(allRecipes, "Rec_T2_02_Door_T1", 2, kitDoorT1, 1, 0, (wood, 6), (iron, 1));
            AddRecipe(allRecipes, "Rec_T2_03_IronTrap", 2, kitIronTrap, 1, 0, (iron, 4), (bone, 2));
            AddRecipe(allRecipes, "Rec_T2_04_PowerTower_P1", 2, kitPowerP1, 1, 0, (iron, 6), (gold, 3), (coal, 4));
            AddRecipe(allRecipes, "Rec_T2_05_TeslaTower_T1", 2, kitTeslaT1, 1, 0, (iron, 6), (silver, 4), (coal, 4));
            AddRecipe(allRecipes, "Rec_T2_06_CannonTower_T1", 2, kitCannonT1, 1, 0, (stone, 8), (iron, 8), (coal, 6));
            AddRecipe(allRecipes, "Rec_T2_07_Laboratory", 2, kitLab, 1, 0, (silver, 6), (gold, 4), (diamond, 2));

            // --- TIER 3: LABORATORY (3 Tháp Đá — 200 SP theo File 1 v14 FS-33) ---
            AddRecipe(allRecipes, "Rec_T3_01_Aura_SpeedDown", 3, kitAuraBlue, 1, 200, (magicBlue, 3), (silver, 4));
            AddRecipe(allRecipes, "Rec_T3_02_Aura_PowerDown", 3, kitAuraRed, 1, 200, (magicRed, 3), (gold, 4));
            AddRecipe(allRecipes, "Rec_T3_03_Aura_Healing", 3, kitAuraYellow, 1, 200, (magicYellow, 3), (diamond, 2));

            // --- TIER 4: ANVIL ---
            AddRecipe(allRecipes, "Rec_T4_01_Wall_T2", 4, kitWallT2, 1, 0, (stone, 6), (iron, 2));

            WireRecipesIntoGameplayScene(allRecipes);
            RefreshSaveCatalog();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Step 12.3b Builder] Hoàn tất! Đã đồng bộ hệ Chai/Xô D-19 & tạo trọn bộ {allRecipes.Count} công thức (T0:4, T1:38 [4 trang], T2:7, T3:3, T4:1)!");
        }

        [MenuItem("SurvivalGame/Step 12.3b Setup/2. Cấp đồ Test nhanh (Nguyên liệu, Chai-Xô rỗng & nước bẩn, 200 SP)")]
        public static void GrantStep123bTestKitInPlayMode()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[Step 12.3b Test] Hãy bấm Play tại 02_Gameplay trước!");
                return;
            }

            PlayerInventoryController inv = Object.FindFirstObjectByType<PlayerInventoryController>();
            PlayerCraftingController crafting = Object.FindFirstObjectByType<PlayerCraftingController>();
            if (inv == null || inv.Model == null) return;

            BuildItemLookupCache();
            AddQty(inv.Model, SoItems + "/Item_EmptyBottle.asset", "empty_bottle", 4);
            AddQty(inv.Model, SoItems + "/Item_EmptyBucket.asset", "empty_bucket", 3);
            AddQty(inv.Model, SoItems + "/Item_DirtyWater.asset", "dirty_water", 5);
            AddQty(inv.Model, SoItems + "/Item_DirtyWaterBucket.asset", "dirty_water_bucket", 4);
            AddQty(inv.Model, SoItems + "/Item_Wood.asset", "wood", 30);
            AddQty(inv.Model, SoItems + "/Item_Stone.asset", "stone", 30);
            AddQty(inv.Model, SoItems + "/Item_Coal.asset", "coal", 30);
            AddQty(inv.Model, SoItems + "/Item_Sand.asset", "sand", 12);
            AddQty(inv.Model, SoItems + "/Item_IronOre.asset", "iron_ore", 30);
            AddQty(inv.Model, SoItems + "/Item_SilverOre.asset", "silver_ore", 20);
            AddQty(inv.Model, SoItems + "/Item_GoldOre.asset", "gold_ore", 20);
            AddQty(inv.Model, SoItems + "/Item_Diamond.asset", "diamond", 10);
            AddQty(inv.Model, SoItems + "/Item_Bone.asset", "bone", 10);
            AddQty(inv.Model, SoItems + "/Item_Leather.asset", "leather", 10);

            EquipmentDataSO damagedAxe = FindEquip(SoTools + "/Tool_IronAxe.asset", "iron_axe");
            if (damagedAxe != null) inv.Model.AddItem(damagedAxe, 1, customDurability: 45);

            if (crafting != null && crafting.Wallet != null)
                crafting.Wallet.AddSP(200);

            Debug.Log("[Step 12.3b Test] Đã cấp Chai/Xô rỗng & nước bẩn, nguyên liệu, Rìu hỏng & +200 SP!");
        }

        // ==================== TẠO 6 VẬT PHẨM CHAI & XÔ D-19 ====================

        private static void EnsureWaterContainersAndLinkPurifier(out ItemDataSO emptyBottle, out ItemDataSO emptyBucket)
        {
            emptyBottle = UpsertWaterItem(SoItems + "/Item_EmptyBottle.asset", "empty_bottle", "Chai rỗng", ItemCategory.Special, 1, 0f, 0f, false,
                CreateContainerSprite(ArtRoot + "/Spr_Item_EmptyBottle.png", isBucket: false, new Color(0.82f, 0.90f, 0.96f), new Color(0.56f, 0.68f, 0.78f)));
            emptyBucket = UpsertWaterItem(SoItems + "/Item_EmptyBucket.asset", "empty_bucket", "Xô rỗng", ItemCategory.Special, 2, 0f, 0f, false,
                CreateContainerSprite(ArtRoot + "/Spr_Item_EmptyBucket.png", isBucket: true, new Color(0.70f, 0.74f, 0.80f), new Color(0.42f, 0.46f, 0.52f)));

            ItemDataSO dirtyBottle = UpsertWaterItem(SoItems + "/Item_DirtyWater.asset", "dirty_water", "Chai nước bẩn", ItemCategory.Consumable, 1, 15f, 7.5f, true,
                CreateContainerSprite(ArtRoot + "/Spr_Item_DirtyBottle.png", isBucket: false, new Color(0.46f, 0.56f, 0.30f), new Color(0.28f, 0.36f, 0.18f)));
            ItemDataSO cleanBottle = UpsertWaterItem(SoItems + "/Item_CleanWater.asset", "clean_water", "Chai nước sạch", ItemCategory.Consumable, 1, 45f, 7.5f, false,
                CreateContainerSprite(ArtRoot + "/Spr_Item_CleanBottle.png", isBucket: false, new Color(0.22f, 0.76f, 0.98f), new Color(0.12f, 0.50f, 0.74f)));

            ItemDataSO dirtyBucket = UpsertWaterItem(SoItems + "/Item_DirtyWaterBucket.asset", "dirty_water_bucket", "Xô nước bẩn", ItemCategory.Consumable, 2, 30f, 10.5f, true,
                CreateContainerSprite(ArtRoot + "/Spr_Item_DirtyBucket.png", isBucket: true, new Color(0.46f, 0.56f, 0.30f), new Color(0.42f, 0.46f, 0.52f)));
            ItemDataSO cleanBucket = UpsertWaterItem(SoItems + "/Item_CleanWaterBucket.asset", "clean_water_bucket", "Xô nước sạch", ItemCategory.Consumable, 2, 90f, 10.5f, false,
                CreateContainerSprite(ArtRoot + "/Spr_Item_CleanBucket.png", isBucket: true, new Color(0.22f, 0.76f, 0.98f), new Color(0.42f, 0.46f, 0.52f)));

            // Nối 2 chiều Vỏ rỗng <-> Đầy nước
            emptyBottle.filledWaterItem = dirtyBottle;
            emptyBucket.filledWaterItem = dirtyBucket;
            dirtyBottle.returnContainerOnConsume = emptyBottle;
            cleanBottle.returnContainerOnConsume = emptyBottle;
            dirtyBucket.returnContainerOnConsume = emptyBucket;
            cleanBucket.returnContainerOnConsume = emptyBucket;

            EditorUtility.SetDirty(emptyBottle);
            EditorUtility.SetDirty(emptyBucket);
            EditorUtility.SetDirty(dirtyBottle);
            EditorUtility.SetDirty(cleanBottle);
            EditorUtility.SetDirty(dirtyBucket);
            EditorUtility.SetDirty(cleanBucket);

            // Nối trực tiếp vào Building_WaterPurifier.asset
            BuildingDataSO purifierData = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(SoBuildings + "/Building_WaterPurifier.asset");
            if (purifierData != null)
            {
                purifierData.purifierBottleEmptyItem = emptyBottle;
                purifierData.purifierBottleDirtyItem = dirtyBottle;
                purifierData.purifierBottleCleanItem = cleanBottle;
                purifierData.purifierBucketEmptyItem = emptyBucket;
                purifierData.purifierBucketDirtyItem = dirtyBucket;
                purifierData.purifierBucketCleanItem = cleanBucket;
                purifierData.purifierBatchSize = 10;
                purifierData.purifierUnitsPerSecond = 2f;
                EditorUtility.SetDirty(purifierData);
            }
        }

        private static ItemDataSO UpsertWaterItem(
            string path, string id, string displayName, ItemCategory cat, int units,
            float thirst, float hygiene, bool rawPenalty, Sprite sprite)
        {
            ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(path);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemDataSO>();
                AssetDatabase.CreateAsset(item, path);
            }

            item.itemId = id;
            item.displayName = displayName;
            item.category = cat;
            item.maxStack = 99;
            item.waterUnits = units;
            item.thirstRestore = thirst;
            item.hygieneChange = hygiene;
            item.causesRawFoodPenalty = rawPenalty;
            if (sprite != null) item.icon = sprite;
            EditorUtility.SetDirty(item);
            return item;
        }

        private static Sprite CreateContainerSprite(string path, bool isBucket, Color fill, Color rim)
        {
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float u = x / (float)s;
                    float v = y / (float)s;
                    bool inside;
                    bool border;

                    if (isBucket)
                    {
                        float halfW = Mathf.Lerp(0.24f, 0.34f, (v - 0.14f) / 0.62f);
                        inside = v >= 0.14f && v <= 0.76f && Mathf.Abs(u - 0.5f) <= halfW;
                        bool handle = v > 0.74f && v <= 0.88f && Mathf.Abs(Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.74f)) - 0.18f) < 0.045f;
                        border = handle || (inside && (v < 0.22f || v > 0.68f || Mathf.Abs(u - 0.5f) > halfW - 0.06f));
                        inside |= handle;
                    }
                    else
                    {
                        bool body = v >= 0.12f && v <= 0.68f && Mathf.Abs(u - 0.5f) <= 0.22f;
                        bool neck = v > 0.68f && v <= 0.86f && Mathf.Abs(u - 0.5f) <= 0.10f;
                        inside = body || neck;
                        border = inside && (v < 0.18f || v > 0.80f || (body && Mathf.Abs(u - 0.5f) > 0.16f) || (neck && Mathf.Abs(u - 0.5f) > 0.06f));
                    }

                    tex.SetPixel(x, y, inside ? (border ? rim : fill) : Color.clear);
                }
            }
            tex.Apply();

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

        // ==================== TIỆN ÍCH CHUNG ====================

        private static void ClearOldRecipesInFolder()
        {
            string[] guids = AssetDatabase.FindAssets("t:RecipeDataSO", new[] { SoRecipes });
            for (int i = 0; i < guids.Length; i++)
                AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guids[i]));
        }

        private static void AddRecipe(
            List<RecipeDataSO> list, string assetName, int tier, ItemDataSO outputItem, int outputAmount,
            int spCost, params (ItemDataSO item, int amount)[] ingredients)
        {
            if (outputItem == null)
            {
                Debug.LogWarning($"[Step 12.3b] Bỏ qua {assetName} vì thiếu ItemDataSO thành phẩm!");
                return;
            }

            RecipeDataSO recipe = ScriptableObject.CreateInstance<RecipeDataSO>();
            recipe.recipeId = assetName.ToLowerInvariant();
            recipe.requiredStationTier = tier;
            recipe.spCost = spCost;
            recipe.outputItem = outputItem;
            recipe.outputAmount = Mathf.Max(1, outputAmount);
            recipe.outputBuilding = outputItem.buildingToPlace;
            recipe.ingredients = new List<RecipeIngredient>();

            foreach (var ing in ingredients)
                if (ing.item != null && ing.amount > 0)
                    recipe.ingredients.Add(new RecipeIngredient { item = ing.item, amount = ing.amount });

            AssetDatabase.CreateAsset(recipe, $"{SoRecipes}/{assetName}.asset");
            EditorUtility.SetDirty(recipe);
            list.Add(recipe);
        }

        private static void SetRepairCost(EquipmentDataSO eq, params (ItemDataSO item, int amount)[] ingredients)
        {
            if (eq == null) return;
            eq.canRepairAtAnvil = true;
            eq.repairIngredients = new List<RecipeIngredient>();
            foreach (var ing in ingredients)
                if (ing.item != null && ing.amount > 0)
                    eq.repairIngredients.Add(new RecipeIngredient { item = ing.item, amount = ing.amount });
            EditorUtility.SetDirty(eq);
        }

        private static void WireRecipesIntoGameplayScene(List<RecipeDataSO> allRecipes)
        {
            if (!File.Exists(GameplayScenePath)) return;

            string prevScene = SceneManager.GetActiveScene().path;
            Scene gameplay = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            PlayerCraftingController crafting = Object.FindFirstObjectByType<PlayerCraftingController>();
            if (crafting != null)
            {
                SerializedObject crSO = new SerializedObject(crafting);
                SerializedProperty prop = crSO.FindProperty("_allRecipes");
                prop.arraySize = allRecipes.Count;
                for (int i = 0; i < allRecipes.Count; i++)
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = allRecipes[i];
                crSO.ApplyModifiedPropertiesWithoutUndo();

                EditorUtility.SetDirty(crafting);
                EditorSceneManager.SaveScene(gameplay, GameplayScenePath);
            }

            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene) && prevScene != GameplayScenePath)
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
        }

        private static void RefreshSaveCatalog()
        {
            string catalogPath = SoConfig + "/SaveCatalog_Default.asset";
            SaveCatalogSO catalog = AssetDatabase.LoadAssetAtPath<SaveCatalogSO>(catalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<SaveCatalogSO>();
                AssetDatabase.CreateAsset(catalog, catalogPath);
            }

            catalog.items = FindAllAssets<ItemDataSO>();
            catalog.buildings = FindAllAssets<BuildingDataSO>();
            catalog.pets = FindAllAssets<PetDataSO>();
            EditorUtility.SetDirty(catalog);
        }

        private static void BuildItemLookupCache()
        {
            _itemById = new Dictionary<string, ItemDataSO>();
            string[] guids = AssetDatabase.FindAssets("t:ItemDataSO");
            for (int i = 0; i < guids.Length; i++)
            {
                ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (item != null && !string.IsNullOrEmpty(item.itemId) && !_itemById.ContainsKey(item.itemId))
                    _itemById[item.itemId] = item;
            }
        }

        private static ItemDataSO FindItem(string preferredPath, string fallbackItemId)
        {
            ItemDataSO byPath = AssetDatabase.LoadAssetAtPath<ItemDataSO>(preferredPath);
            if (byPath != null) return byPath;
            return (!string.IsNullOrEmpty(fallbackItemId) && _itemById != null && _itemById.TryGetValue(fallbackItemId, out ItemDataSO byId))
                ? byId : null;
        }

        private static EquipmentDataSO FindEquip(string preferredPath, string fallbackItemId) => FindItem(preferredPath, fallbackItemId) as EquipmentDataSO;

        private static void AddQty(InventoryModel model, string path, string id, int qty)
        {
            ItemDataSO item = FindItem(path, id);
            if (item != null) model.AddItem(item, qty);
        }

        private static List<T> FindAllAssets<T>() where T : Object
        {
            List<T> list = new List<T>();
            foreach (string g in AssetDatabase.FindAssets($"t:{typeof(T).Name}"))
            {
                T a = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g));
                if (a != null) list.Add(a);
            }
            return list;
        }

        private static void EnsureFolder(string path)
        {
            if (!Directory.Exists(path)) { Directory.CreateDirectory(path); AssetDatabase.Refresh(); }
        }
    }
}