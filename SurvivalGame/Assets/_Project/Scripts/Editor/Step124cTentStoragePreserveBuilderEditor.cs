using System.Collections.Generic;
using System.IO;
using System.Threading;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.UI;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click cho Bước 12.4c:
    /// 1) Tạo Item_Hearthstone + công thức Worktable Rec_T1_39_Hearthstone (Đá x4 + Đá Ma Pháp Xanh x1).
    /// 2) Nâng cấp Prefab Tent.prefab (-> TentBuilding) & Storage.prefab (-> StorageBuilding 20 ô + ItemDropPrefab).
    /// 3) Dựng StoragePanel 20 ô (768x256, kích thước chẵn) trên 02_Gameplay dùng chung Ba lô 24 ô & nối Presenter.
    /// 4) Đồng bộ PlayerCraftingController._allRecipes & SaveCatalog_Default.asset.
    /// </summary>
    public static class Step124cTentStoragePreserveBuilderEditor
    {
        private const string SoItems = "Assets/_Project/ScriptableObjects/Items";
        private const string SoTools = SoItems + "/Tools";
        private const string SoKits = SoItems + "/BuildingKits";
        private const string SoBuildings = "Assets/_Project/ScriptableObjects/Buildings";
        private const string SoRecipes = "Assets/_Project/ScriptableObjects/Recipes";
        private const string SoConfig = "Assets/_Project/ScriptableObjects/Config";

        private const string PrefabsBuildings = "Assets/_Project/Prefabs/Buildings";
        private const string ArtRoot = "Assets/_Project/Art/GeneratedPrefabs";
        private const string UiArtFolder = "Assets/_Project/Art/UI/MineStyle";
        private const string GameplayScenePath = "Assets/_Project/Scenes/02_Gameplay.unity";

        private static readonly Color ParchmentSlot = new Color(0.84f, 0.71f, 0.52f, 1f);
        private static readonly Color DarkInk = new Color(0.24f, 0.16f, 0.10f, 1f);
        private static readonly Color GoldRibbon = new Color(0.84f, 0.56f, 0.18f, 1f);
        private static readonly Color RedBtn = new Color(0.92f, 0.38f, 0.42f, 1f);
        private static readonly Color LimeSelect = new Color(0.76f, 0.98f, 0.14f, 1f);

        [MenuItem("SurvivalGame/Step 12.4c Setup/1. Tạo Hearthstone, Nâng cấp Tent-Storage Prefab, Dựng UI Rương 20 ô & Đồng bộ SaveCatalog")]
        public static void SetupStep124c()
        {
            if (Application.isPlaying)
            {
                Debug.LogWarning("[Step 12.4c] Hãy tắt Play Mode trước khi chạy công cụ cài đặt!");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolder(ArtRoot);
            EnsureFolder(SoRecipes);

            WorldConfigSO worldConfig = FindFirstAsset<WorldConfigSO>();
            GameObject itemDropPrefab = FindItemDropPrefab();

            // 1. Tạo Item_Hearthstone + công thức Worktable Trang 4 (Đá x4 + Đá Ma Pháp Xanh x1)
            ItemDataSO hearthstone = EnsureHearthstoneItem();
            RecipeDataSO hearthstoneRecipe = EnsureHearthstoneRecipe(hearthstone);

            // 2. Nâng cấp Prefab Tent.prefab (-> TentBuilding) & Storage.prefab (-> StorageBuilding 20 ô)
            BuildingDataSO tentData = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(SoBuildings + "/Building_Tent.asset");
            BuildingDataSO storageData = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(SoBuildings + "/Building_Storage.asset");

            if (storageData != null)
            {
                storageData.storageCapacity = 20;
                storageData.storageDropScatter = 0.55f;
                EditorUtility.SetDirty(storageData);
            }

            UpgradePrefabComponent<TentBuilding>(PrefabsBuildings + "/Tent.prefab", tentData, worldConfig, itemDropPrefab: null);
            UpgradePrefabComponent<StorageBuilding>(PrefabsBuildings + "/Storage.prefab", storageData, worldConfig, itemDropPrefab: itemDropPrefab);

            // 3. Dựng StoragePanel trên 02_Gameplay.unity + nối Presenter + bổ sung công thức Hearthstone
            if (File.Exists(GameplayScenePath))
            {
                string prevScene = SceneManager.GetActiveScene().path;
                Scene gameplay = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

                BuildStoragePanelAndWireScene(hearthstoneRecipe);
                EditorSceneManager.SaveScene(gameplay, GameplayScenePath);

                if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene) && prevScene != GameplayScenePath)
                    EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
            }

            // 4. Đồng bộ SaveCatalog_Default.asset
            RefreshSaveCatalog();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Step 12.4c Builder] Hoàn tất! Đã tạo Item_Hearthstone (+ công thức Worktable), nâng cấp Tent/Storage Prefab, dựng StoragePanel 20 ô 2 tầng & đồng bộ SaveCatalog!");
        }

        [MenuItem("SurvivalGame/Step 12.4c Setup/2. Cấp bộ đồ Test 12.4c (Tent, Hearthstone, Storage, Campfire, Wall, Kiếm, Búa) khi Play")]
        public static void GrantStep124cTestKitInPlayMode()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[Step 12.4c Test] Hãy bấm Play ở 02_Gameplay trước!");
                return;
            }

            PlayerInventoryController inv = Object.FindFirstObjectByType<PlayerInventoryController>();
            if (inv == null || inv.Model == null) return;

            AddItem(inv.Model, SoKits + "/Kit_Tent.asset", "kit_tent", 1);
            AddItem(inv.Model, SoItems + "/Item_Hearthstone.asset", "hearthstone", 5);
            AddItem(inv.Model, SoKits + "/Kit_Storage.asset", "kit_storage", 2);
            AddItem(inv.Model, SoKits + "/Kit_Campfire.asset", "kit_campfire", 1);
            AddItem(inv.Model, SoKits + "/Kit_Wall_T1.asset", "kit_wall_t1", 2);
            AddItem(inv.Model, SoTools + "/Tool_IronSword.asset", "iron_sword", 1);
            AddItem(inv.Model, SoTools + "/Tool_Hammer.asset", "hammer", 1);
            AddItem(inv.Model, SoItems + "/Item_Wood.asset", "wood", 20);
            AddItem(inv.Model, SoItems + "/Item_Diamond.asset", "diamond", 10);

            Debug.Log("[Step 12.4c Test] Đã cấp Lều, 5 Đá Dịch Chuyển, 2 Rương 20 ô, Lửa trại, 2 Tường T1, Kiếm Sắt, Búa, Gỗ & Kim Cương!");
        }

        // ==================== 1. ITEM & RECIPE HEARTHSTONE ====================

        private static ItemDataSO EnsureHearthstoneItem()
        {
            string path = SoItems + "/Item_Hearthstone.asset";
            ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(path);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemDataSO>();
                AssetDatabase.CreateAsset(item, path);
            }

            item.itemId = "hearthstone";
            item.displayName = "Đá Dịch Chuyển";
            item.category = ItemCategory.Special;
            item.maxStack = 99;
            item.teleportsToTent = true;
            item.description = "Kích hoạt (Chuột phải hoặc phím F) để dịch chuyển tức thì về Lều (Tent) đã đặt trên đảo.";
            item.icon = CreateHearthstoneSprite(ArtRoot + "/Spr_Item_Hearthstone.png");
            EditorUtility.SetDirty(item);
            return item;
        }

        private static RecipeDataSO EnsureHearthstoneRecipe(ItemDataSO hearthstone)
        {
            string path = SoRecipes + "/Rec_T1_39_Hearthstone.asset";
            RecipeDataSO recipe = AssetDatabase.LoadAssetAtPath<RecipeDataSO>(path);
            if (recipe == null)
            {
                recipe = ScriptableObject.CreateInstance<RecipeDataSO>();
                AssetDatabase.CreateAsset(recipe, path);
            }

            ItemDataSO stone = FindItemByPathOrId(SoItems + "/Item_Stone.asset", "stone");
            ItemDataSO magicBlue = FindItemByPathOrId(SoItems + "/Item_MagicBlue.asset", "magic_blue");

            recipe.recipeId = "rec_t1_39_hearthstone";
            recipe.requiredStationTier = 1;
            recipe.spCost = 0;
            recipe.outputItem = hearthstone;
            recipe.outputAmount = 1;
            recipe.outputBuilding = null;
            recipe.ingredients = new List<RecipeIngredient>();
            if (stone != null) recipe.ingredients.Add(new RecipeIngredient { item = stone, amount = 4 });
            if (magicBlue != null) recipe.ingredients.Add(new RecipeIngredient { item = magicBlue, amount = 1 });

            EditorUtility.SetDirty(recipe);
            return recipe;
        }

        // ==================== 2. NÂNG CẤP PREFAB TENT & STORAGE ====================

        private static void UpgradePrefabComponent<T>(string prefabPath, BuildingDataSO data, WorldConfigSO worldConfig, GameObject itemDropPrefab)
            where T : BaseBuilding
        {
            if (!File.Exists(prefabPath))
            {
                Debug.LogWarning($"[Step 12.4c] Không tìm thấy Prefab: {prefabPath}");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return;

            try
            {
                BaseBuilding[] existing = root.GetComponents<BaseBuilding>();
                T targetComp = null;
                for (int i = 0; i < existing.Length; i++)
                {
                    if (existing[i] is T matched) targetComp = matched;
                    else Object.DestroyImmediate(existing[i], true);
                }

                if (targetComp == null)
                    targetComp = root.AddComponent<T>();

                SerializedObject so = new SerializedObject(targetComp);
                so.FindProperty("_data").objectReferenceValue = data;
                so.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
                SerializedProperty dropProp = so.FindProperty("_itemDropPrefab");
                if (dropProp != null && itemDropPrefab != null)
                    dropProp.objectReferenceValue = itemDropPrefab;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ==================== 3. DỰNG STORAGEPANEL 2 TẦNG TRÊN 02_GAMEPLAY ====================

        private static void BuildStoragePanelAndWireScene(RecipeDataSO hearthstoneRecipe)
        {
            PlayerCraftingController crafting = Object.FindFirstObjectByType<PlayerCraftingController>();
            if (crafting != null && hearthstoneRecipe != null)
            {
                SerializedObject crSO = new SerializedObject(crafting);
                SerializedProperty prop = crSO.FindProperty("_allRecipes");
                bool exists = false;
                for (int i = 0; i < prop.arraySize; i++)
                {
                    if (prop.GetArrayElementAtIndex(i).objectReferenceValue == hearthstoneRecipe)
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    int idx = prop.arraySize;
                    prop.arraySize = idx + 1;
                    prop.GetArrayElementAtIndex(idx).objectReferenceValue = hearthstoneRecipe;
                    crSO.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(crafting);
                }
            }

            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogWarning("[Step 12.4c] Không tìm thấy Canvas trong 02_Gameplay!");
                return;
            }

            Transform oldPanel = canvas.transform.Find("StoragePanel");
            if (oldPanel != null) Object.DestroyImmediate(oldPanel.gameObject);

            Sprite sprParchment = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/UI_Parchment.png");
            Sprite sprRounded = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/UI_RoundedBox.png");
            Sprite sprCircle = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/UI_CircleSolid.png");
            Sprite sprCorner = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/UI_CornerBracket.png");
            Sprite sprRibbon = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/UI_RibbonBanner.png");
            Sprite sprChestIcon = AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + "/Spr_Bld_Storage.png");
            TMP_FontAsset font = FindProjectVietnameseFont();

            GameObject panel = CreateParchmentBox("StoragePanel", canvas.transform, sprParchment, new Vector2(768f, 256f));
            SetCenter(panel.GetComponent<RectTransform>(), new Vector2(768f, 256f), new Vector2(0f, 68f));

            Image ribbonBg = CreateImage("RibbonBanner", panel.transform, sprRibbon, GoldRibbon);
            SetAnchor(ribbonBg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(68f, 88f), new Vector2(-12f, 8f));
            Image ribbonIcon = CreateImage("RibbonIcon", ribbonBg.transform, sprChestIcon, Color.white);
            SetCenter(ribbonIcon.rectTransform, new Vector2(36f, 36f), new Vector2(0f, 6f));

            TMP_Text titleText = CreateTMP("TitleText", panel.transform, font, "RƯƠNG ĐỒ (0/20)", 18f, DarkInk, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            SetAnchor(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(216f, 30f), new Vector2(70f, -16f));

            TMP_Text hintText = CreateTMP("HintText", panel.transform, font, "Kéo-thả 2 chiều với Ba lô / Hotbar hoặc nhấn đúp để cất/lấy nhanh", 13f, DarkInk, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            SetAnchor(hintText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(430f, 30f), new Vector2(290f, -16f));

            Button closeBtn = CreateCircleButton("CloseButton", panel.transform, sprCircle, RedBtn, font, "X", 48f);
            SetAnchor(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(48f, 48f), new Vector2(12f, 12f));

            GameObject gridObj = CreateUI("StorageSlotsGrid", panel.transform);
            SetCenter(gridObj.GetComponent<RectTransform>(), new Vector2(634f, 126f), new Vector2(14f, -22f));
            GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(58f, 58f);
            grid.spacing = new Vector2(6f, 10f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 10;

            HotbarSlotView[] slots = new HotbarSlotView[StorageModel.DefaultCapacity];
            for (int i = 0; i < slots.Length; i++)
                slots[i] = CreateSlot(gridObj.transform, $"StorageSlot_{i + 1}", sprRounded, sprCorner, font, ParchmentSlot, 58f);

            panel.SetActive(false);

            BringChildToFront(canvas.transform, "UpgradePanel");
            BringChildToFront(canvas.transform, "PausePanel");
            BringChildToFront(canvas.transform, "GameOverPanel");

            StoragePanelView storageView = GetOrAdd<StoragePanelView>(canvas.gameObject);
            SerializedObject vSO = new SerializedObject(storageView);
            vSO.FindProperty("_panelRoot").objectReferenceValue = panel;
            vSO.FindProperty("_titleText").objectReferenceValue = titleText;
            vSO.FindProperty("_hintText").objectReferenceValue = hintText;
            vSO.FindProperty("_closeButton").objectReferenceValue = closeBtn;
            SerializedProperty arr = vSO.FindProperty("_storageSlots");
            arr.arraySize = slots.Length;
            for (int i = 0; i < slots.Length; i++)
                arr.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
            vSO.ApplyModifiedPropertiesWithoutUndo();

            StoragePresenter storagePres = GetOrAdd<StoragePresenter>(canvas.gameObject);
            SerializedObject pSO = new SerializedObject(storagePres);
            pSO.FindProperty("_view").objectReferenceValue = storageView;
            pSO.FindProperty("_backpackPresenter").objectReferenceValue = canvas.GetComponent<BackpackPresenter>();
            pSO.FindProperty("_hotbarPresenter").objectReferenceValue = canvas.GetComponent<HotbarPresenter>();
            pSO.FindProperty("_targetSelector").objectReferenceValue = Object.FindFirstObjectByType<PlayerTargetSelector>();
            pSO.FindProperty("_playerInventory").objectReferenceValue = Object.FindFirstObjectByType<PlayerInventoryController>();
            pSO.ApplyModifiedPropertiesWithoutUndo();

            if (canvas.TryGetComponent(out PausePresenter pausePres))
            {
                SerializedObject ppSO = new SerializedObject(pausePres);
                ppSO.FindProperty("_storageView").objectReferenceValue = storageView;
                ppSO.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorUtility.SetDirty(canvas.gameObject);
        }

        // ==================== HELPERS ====================

        private static void RefreshSaveCatalog()
        {
            string catalogPath = SoConfig + "/SaveCatalog_Default.asset";
            SaveCatalogSO catalog = AssetDatabase.LoadAssetAtPath<SaveCatalogSO>(catalogPath);
            if (catalog == null)
            {
                EnsureFolder(SoConfig);
                catalog = ScriptableObject.CreateInstance<SaveCatalogSO>();
                AssetDatabase.CreateAsset(catalog, catalogPath);
            }

            catalog.items = FindAllAssets<ItemDataSO>();
            catalog.buildings = FindAllAssets<BuildingDataSO>();
            catalog.pets = FindAllAssets<PetDataSO>();
            EditorUtility.SetDirty(catalog);
        }

        private static Sprite CreateHearthstoneSprite(string path)
        {
            // Nếu đã import thành Sprite sẵn rồi thì dùng luôn, không ghi đè lại PNG/meta
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null)
                return existing;

            if (!File.Exists(path))
            {
                const int s = 64;
                Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                Color stoneOuter = new Color(0.28f, 0.36f, 0.48f, 1f);
                Color stoneBody = new Color(0.46f, 0.56f, 0.68f, 1f);
                Color runeGlow = new Color(0.26f, 0.88f, 1.0f, 1f);
                Color runeCore = new Color(0.86f, 0.98f, 1.0f, 1f);

                Vector2 center = new Vector2(32f, 32f);
                for (int y = 0; y < s; y++)
                {
                    for (int x = 0; x < s; x++)
                    {
                        float dx = (x - center.x) / 22f;
                        float dy = (y - center.y) / 26f;
                        float ellipse = dx * dx + dy * dy;
                        if (ellipse > 1f)
                        {
                            tex.SetPixel(x, y, Color.clear);
                            continue;
                        }

                        float r = Vector2.Distance(new Vector2(x, y), center);
                        float ang = Mathf.Atan2(y - center.y, x - center.x);
                        bool spiral = Mathf.Abs(((r * 0.25f) - (ang / Mathf.PI)) % 2f) < 0.35f && r < 15f;

                        if (r < 4.5f) tex.SetPixel(x, y, runeCore);
                        else if (spiral) tex.SetPixel(x, y, runeGlow);
                        else if (ellipse > 0.78f) tex.SetPixel(x, y, stoneOuter);
                        else tex.SetPixel(x, y, stoneBody);
                    }
                }

                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);

                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }

            // Chờ Windows/Defender nhả khóa file .meta tạm (nếu vừa tạo mới) trước khi SaveAndReimport
            WaitUntilMetaWritable(path + ".meta");

            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                bool needsReimport = imp.textureType != TextureImporterType.Sprite
                                  || imp.spriteImportMode != SpriteImportMode.Single
                                  || !Mathf.Approximately(imp.spritePixelsPerUnit, 64f)
                                  || imp.filterMode != FilterMode.Point;

                if (needsReimport)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.spritePixelsPerUnit = 64f;
                    imp.filterMode = FilterMode.Point;
                    imp.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void WaitUntilMetaWritable(string metaPath)
        {
            if (!File.Exists(metaPath)) return;

            for (int attempt = 0; attempt < 10; attempt++)
            {
                try
                {
                    FileAttributes attr = File.GetAttributes(metaPath);
                    if ((attr & FileAttributes.ReadOnly) != 0)
                        File.SetAttributes(metaPath, attr & ~FileAttributes.ReadOnly);

                    using (FileStream fs = File.Open(metaPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    {
                        return;
                    }
                }
                catch (IOException)
                {
                    Thread.Sleep(50);
                }
            }
        }

        private static HotbarSlotView CreateSlot(Transform parent, string name, Sprite bgSpr, Sprite cornerSpr, TMP_FontAsset font, Color bgColor, float size)
        {
            GameObject go = CreateUI(name, parent);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);

            Image bg = go.AddComponent<Image>();
            bg.sprite = bgSpr;
            bg.type = Image.Type.Sliced;
            bg.color = bgColor;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;

            Image border = CreateImage("SelectionBorder", go.transform, cornerSpr, LimeSelect);
            border.type = Image.Type.Sliced;
            SetStretch(border.rectTransform, -2f, -2f, -2f, -2f);
            border.enabled = false;

            Image icon = CreateImage("Icon", go.transform, null, Color.white);
            SetStretch(icon.rectTransform, 8f, 8f, 8f, 8f);
            icon.preserveAspect = true;
            icon.enabled = false;

            TMP_Text fallback = CreateTMP("FallbackName", go.transform, font, string.Empty, 10f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            fallback.textWrappingMode = TextWrappingModes.Normal;
            SetStretch(fallback.rectTransform, 4f, 4f, 8f, 8f);
            fallback.enabled = false;

            TMP_Text qty = CreateTMP("QuantityText", go.transform, font, string.Empty, 12f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            SetStretch(qty.rectTransform, 4f, 4f, 2f, 4f);

            HotbarSlotView view = go.AddComponent<HotbarSlotView>();
            SerializedObject sSO = new SerializedObject(view);
            sSO.FindProperty("_slotButton").objectReferenceValue = btn;
            sSO.FindProperty("_backgroundImage").objectReferenceValue = bg;
            sSO.FindProperty("_selectionBorder").objectReferenceValue = border;
            sSO.FindProperty("_iconImage").objectReferenceValue = icon;
            sSO.FindProperty("_keyNumberText").objectReferenceValue = null;
            sSO.FindProperty("_quantityText").objectReferenceValue = qty;
            sSO.FindProperty("_fallbackNameText").objectReferenceValue = fallback;
            sSO.FindProperty("_normalBgColor").colorValue = bgColor;
            sSO.FindProperty("_selectedBgColor").colorValue = new Color(bgColor.r + 0.08f, bgColor.g + 0.08f, bgColor.b + 0.06f, 1f);
            sSO.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static GameObject CreateParchmentBox(string name, Transform parent, Sprite spr, Vector2 size)
        {
            GameObject go = CreateUI(name, parent);
            go.GetComponent<RectTransform>().sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = spr;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            return go;
        }

        private static Button CreateCircleButton(string name, Transform parent, Sprite circleSpr, Color bgColor, TMP_FontAsset font, string glyph, float size)
        {
            GameObject go = CreateUI(name, parent);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);
            Image img = go.AddComponent<Image>();
            img.sprite = circleSpr;
            img.color = bgColor;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            TMP_Text t = CreateTMP("Glyph", go.transform, font, glyph, size * 0.5f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetStretch(t.rectTransform, 0f, 0f, 0f, 0f);
            return btn;
        }

        private static Image CreateImage(string name, Transform parent, Sprite spr, Color color)
        {
            GameObject go = CreateUI(name, parent);
            Image img = go.AddComponent<Image>();
            img.sprite = spr;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text CreateTMP(string name, Transform parent, TMP_FontAsset font, string text, float size, Color color, TextAlignmentOptions align, FontStyles style)
        {
            GameObject go = CreateUI(name, parent);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = style;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static GameObject CreateUI(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void BringChildToFront(Transform parent, string name)
        {
            Transform tr = parent.Find(name);
            if (tr != null) tr.SetAsLastSibling();
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            if (!go.TryGetComponent(out T c)) c = go.AddComponent<T>();
            return c;
        }

        private static void AddItem(InventoryModel model, string assetPath, string itemId, int amount)
        {
            ItemDataSO item = FindItemByPathOrId(assetPath, itemId);
            if (item != null) model.AddItem(item, amount);
        }

        private static ItemDataSO FindItemByPathOrId(string assetPath, string itemId)
        {
            ItemDataSO direct = AssetDatabase.LoadAssetAtPath<ItemDataSO>(assetPath);
            if (direct != null) return direct;

            foreach (string g in AssetDatabase.FindAssets("t:ItemDataSO"))
            {
                ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(AssetDatabase.GUIDToAssetPath(g));
                if (item != null && item.itemId == itemId) return item;
            }
            return null;
        }

        private static GameObject FindItemDropPrefab()
        {
            foreach (string g in AssetDatabase.FindAssets("t:Prefab"))
            {
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
                if (go != null && go.TryGetComponent(out ItemDropPickup _))
                    return go;
            }
            return null;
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

        private static T FindFirstAsset<T>() where T : Object
        {
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        private static TMP_FontAsset FindProjectVietnameseFont()
        {
            TMP_FontAsset fallback = null;
            foreach (string g in AssetDatabase.FindAssets("t:TMP_FontAsset"))
            {
                TMP_FontAsset f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(g));
                if (f == null) continue;
                if (fallback == null) fallback = f;
                if (!f.name.Contains("LiberationSans")) return f;
            }
            return fallback != null ? fallback : TMP_Settings.defaultFontAsset;
        }

        private static void SetCenter(RectTransform rt, Vector2 size, Vector2 pos) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = size; rt.anchoredPosition = pos; }
        private static void SetAnchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 size, Vector2 pos) { rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.sizeDelta = size; rt.anchoredPosition = pos; }
        private static void SetStretch(RectTransform rt, float l, float r, float t, float b) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t); }
        private static void EnsureFolder(string p) { if (!Directory.Exists(p)) { Directory.CreateDirectory(p); AssetDatabase.Refresh(); } }
    }
}