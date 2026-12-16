using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Gameplay.Survival;
using SurvivalGame.UI;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click cho Bước 11.1:
    /// 1) Tự sinh Item_DirtyWater, Item_CleanWater, 3 BuildingDataSO, 3 Prefab (Campfire, Toilet, WaterPurifier)
    ///    và dựng bảng WaterPurifierPanel đồng bộ 1080p trên Canvas.
    /// 2) Đặt nhanh 3 công trình mẫu cạnh Player trong Scene để test ngay.
    /// </summary>
    public static class UtilityBuildingsBuilderEditor
    {
        private const string ItemsFolder = "Assets/_Project/ScriptableObjects/Items";
        private const string BuildingsSoFolder = "Assets/_Project/ScriptableObjects/Buildings";
        private const string PrefabsFolder = "Assets/_Project/Prefabs/Buildings";
        private const string ArtFolder = "Assets/_Project/Art/Buildings";
        private const string UiWhiteSquarePath = "Assets/_Project/Art/UI/UI_WhiteSquare.png";

        private static readonly Color PanelBgColor = new Color(0.09f, 0.11f, 0.15f, 0.94f);

        [MenuItem("SurvivalGame/Step 11.1 Setup/1. Tạo đủ SO, Prefab & UI Công trình Tiện ích")]
        public static void BuildAllUtilityAssetsAndUI()
        {
            EnsureFolder(ItemsFolder);
            EnsureFolder(BuildingsSoFolder);
            EnsureFolder(PrefabsFolder);
            EnsureFolder(ArtFolder);

            WorldConfigSO worldConfig = FindFirstAsset<WorldConfigSO>();

            // 1. Tạo Sprite nhận diện cho 3 công trình (dùng tạm trước khi thay Art Chibi ở Bước 11.4)
            Sprite campfireSprite = GetOrCreateCircleSprite(ArtFolder + "/Spr_Campfire_Temp.png", new Color(1f, 0.45f, 0.12f), new Color(1f, 0.85f, 0.2f));
            Sprite toiletSprite = GetOrCreateBoxSprite(ArtFolder + "/Spr_Toilet_Temp.png", new Color(0.88f, 0.94f, 0.98f), new Color(0.35f, 0.65f, 0.85f));
            Sprite purifierSprite = GetOrCreateBoxSprite(ArtFolder + "/Spr_WaterPurifier_Temp.png", new Color(0.18f, 0.56f, 0.86f), new Color(0.65f, 0.92f, 1f));

            // 2. Tạo 2 ItemDataSO: Nước bẩn & Nước sạch
            ItemDataSO dirtyWater = GetOrCreateAsset<ItemDataSO>(ItemsFolder + "/Item_DirtyWater.asset");
            dirtyWater.itemId = "dirty_water";
            dirtyWater.displayName = "Nước bẩn";
            dirtyWater.category = ItemCategory.Consumable;
            dirtyWater.maxStack = 99;
            dirtyWater.thirstRestore = 15f;
            dirtyWater.causesRawFoodPenalty = true;
            dirtyWater.description = "Nước lấy từ hồ chưa lọc. Cần đưa vào Máy lọc nước.";
            EditorUtility.SetDirty(dirtyWater);

            ItemDataSO cleanWater = GetOrCreateAsset<ItemDataSO>(ItemsFolder + "/Item_CleanWater.asset");
            cleanWater.itemId = "clean_water";
            cleanWater.displayName = "Nước sạch";
            cleanWater.category = ItemCategory.Consumable;
            cleanWater.maxStack = 99;
            cleanWater.thirstRestore = 45f;
            cleanWater.causesRawFoodPenalty = false;
            cleanWater.description = "Nước đã qua Máy lọc nước, an toàn để uống hồi Khát.";
            EditorUtility.SetDirty(cleanWater);

            // 3. Tạo 3 BuildingDataSO (100% Zero-Hardcode)
            BuildingDataSO campfireData = GetOrCreateAsset<BuildingDataSO>(BuildingsSoFolder + "/Building_Campfire.asset");
            campfireData.buildingId = "campfire";
            campfireData.displayName = "Lửa trại";
            campfireData.category = BuildingCategory.Utility;
            campfireData.tier = 1;
            campfireData.icon = campfireSprite;
            campfireData.gridSize = Vector2Int.one;
            campfireData.hasHealth = false;
            campfireData.maxHP = 100f;
            campfireData.defenseCapCost = 0;
            campfireData.countsAsBoundary = false;
            campfireData.zombiePassThrough = true;
            campfireData.hammerHitsRequired = 2;
            campfireData.heatRadius = 3.5f;

            BuildingDataSO toiletData = GetOrCreateAsset<BuildingDataSO>(BuildingsSoFolder + "/Building_Toilet.asset");
            toiletData.buildingId = "toilet";
            toiletData.displayName = "Nhà vệ sinh";
            toiletData.category = BuildingCategory.Utility;
            toiletData.tier = 1;
            toiletData.icon = toiletSprite;
            toiletData.gridSize = Vector2Int.one;
            toiletData.hasHealth = true;
            toiletData.maxHP = 180f;
            toiletData.defenseCapCost = 0;
            toiletData.countsAsBoundary = true;
            toiletData.zombiePassThrough = false;
            toiletData.hammerHitsRequired = 4;
            toiletData.hygieneRestoreAmount = 150f;
            toiletData.utilityCooldownSeconds = 3f;

            BuildingDataSO purifierData = GetOrCreateAsset<BuildingDataSO>(BuildingsSoFolder + "/Building_WaterPurifier.asset");
            purifierData.buildingId = "water_purifier";
            purifierData.displayName = "Máy lọc nước";
            purifierData.category = BuildingCategory.Utility;
            purifierData.tier = 1;
            purifierData.icon = purifierSprite;
            purifierData.gridSize = Vector2Int.one;
            purifierData.hasHealth = true;
            purifierData.maxHP = 220f;
            purifierData.defenseCapCost = 0;
            purifierData.countsAsBoundary = true;
            purifierData.zombiePassThrough = false;
            purifierData.hammerHitsRequired = 4;
            purifierData.purifierInputItem = dirtyWater;
            purifierData.purifierOutputItem = cleanWater;
            purifierData.purifierMaxQueue = 5;
            purifierData.purifierDurationSeconds = 4f;
            purifierData.purifierDirectThirstRestore = 45f;

            // 4. Tạo 3 Prefab hoàn chỉnh và gán ngược vào SO.prefab
            campfireData.prefab = CreateCampfirePrefab(PrefabsFolder + "/Campfire.prefab", campfireData, worldConfig, campfireSprite);
            toiletData.prefab = CreateSimpleUtilityPrefab<ToiletBuilding>(PrefabsFolder + "/Toilet.prefab", "Toilet", toiletData, worldConfig, toiletSprite);
            purifierData.prefab = CreateSimpleUtilityPrefab<WaterPurifierBuilding>(PrefabsFolder + "/WaterPurifier.prefab", "WaterPurifier", purifierData, worldConfig, purifierSprite);

            EditorUtility.SetDirty(campfireData);
            EditorUtility.SetDirty(toiletData);
            EditorUtility.SetDirty(purifierData);

            // 5. Dựng bảng WaterPurifierPanel trên Canvas nếu đang mở Scene có Canvas
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas != null)
            {
                BuildWaterPurifierPanelOnCanvas(canvas, dirtyWater);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Step 11.1 Builder] Đã tạo xong Item_DirtyWater, Item_CleanWater, 3 BuildingDataSO, 3 Prefab và WaterPurifierPanel!");
        }

        [MenuItem("SurvivalGame/Step 11.1 Setup/2. Đặt 3 Công trình Tiện ích mẫu cạnh Player để Test")]
        public static void SpawnUtilityTestSamplesNearPlayer()
        {
            PlayerSurvivalController player = Object.FindFirstObjectByType<PlayerSurvivalController>();
            Vector3 origin = player != null ? player.transform.position : Vector3.zero;
            origin.z = 0f;

            Transform container = GameObject.Find("BuildingsContainer")?.transform;

            SpawnSample(PrefabsFolder + "/Campfire.prefab", origin + new Vector3(-2.5f, 1.5f, 0f), container);
            SpawnSample(PrefabsFolder + "/Toilet.prefab", origin + new Vector3(0f, 1.5f, 0f), container);
            SpawnSample(PrefabsFolder + "/WaterPurifier.prefab", origin + new Vector3(2.5f, 1.5f, 0f), container);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[Step 11.1 Builder] Đã đặt 3 công trình mẫu (Campfire, Toilet, WaterPurifier) phía trên Player tại Z = 0!");
        }

        // ==================== TẠO PREFAB ====================

        private static GameObject CreateCampfirePrefab(string prefabPath, BuildingDataSO data, WorldConfigSO worldConfig, Sprite sprite)
        {
            GameObject root = new GameObject("Campfire");
            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            ApplyBuildingSortingLayer(sr);

            // Trigger nhỏ 0.8x0.8 để Zombie đi xuyên qua nhưng Player vẫn khóa mục tiêu 1m bằng Chuột phải / Búa
            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.8f, 0.8f);

            // Đèn Point Light 2D sưởi ấm
            GameObject lightObj = new GameObject("FireLight");
            lightObj.transform.SetParent(root.transform, false);
            Light2D fireLight = lightObj.AddComponent<Light2D>();
            fireLight.lightType = Light2D.LightType.Point;
            fireLight.color = new Color(1f, 0.62f, 0.22f);
            fireLight.intensity = 1.25f;
            fireLight.pointLightInnerRadius = data.heatRadius * 0.35f;
            fireLight.pointLightOuterRadius = data.heatRadius;
            fireLight.falloffIntensity = 0.6f;

            CampfireBuilding comp = root.AddComponent<CampfireBuilding>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("_data").objectReferenceValue = data;
            so.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            so.FindProperty("_fireLight").objectReferenceValue = fireLight;
            so.FindProperty("_visualRenderer").objectReferenceValue = sr;
            so.FindProperty("_startLit").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject CreateSimpleUtilityPrefab<T>(
            string prefabPath, string objName, BuildingDataSO data, WorldConfigSO worldConfig, Sprite sprite)
            where T : BaseBuilding
        {
            GameObject root = new GameObject(objName);
            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            ApplyBuildingSortingLayer(sr);

            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = new Vector2(0.9f, 0.9f);

            T comp = root.AddComponent<T>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("_data").objectReferenceValue = data;
            so.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static void SpawnSample(string prefabPath, Vector3 pos, Transform parent)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return;

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.position = pos;
            Undo.RegisterCreatedObjectUndo(instance, "Spawn Utility Sample");
        }

        // ==================== DỰNG BẢNG UI MÁY LỌC NƯỚC (1080p) ====================

        private static void BuildWaterPurifierPanelOnCanvas(Canvas canvas, ItemDataSO dirtyWater)
        {
            Transform existing = canvas.transform.Find("WaterPurifierPanel");
            if (existing != null)
                Undo.DestroyObjectImmediate(existing.gameObject);

            TMP_FontAsset uiFont = FindPreferredFont(canvas);
            Sprite whiteSquare = AssetDatabase.LoadAssetAtPath<Sprite>(UiWhiteSquarePath);

            GameObject panelRoot = CreateUIObject("WaterPurifierPanel", canvas.transform);
            Undo.RegisterCreatedObjectUndo(panelRoot, "Create WaterPurifierPanel");
            RectTransform panelRt = panelRoot.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.sizeDelta = new Vector2(480f, 310f);
            panelRt.anchoredPosition = Vector2.zero;

            Image bg = panelRoot.AddComponent<Image>();
            bg.color = PanelBgColor;
            bg.raycastTarget = true;

            // Tiêu đề + Nút Đóng
            TMP_Text titleText = CreateTMP("TitleText", panelRoot.transform, uiFont, "Máy lọc nước", 19f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            SetTopAnchored(titleText.rectTransform, 16f, -14f, 340f, 30f);

            Button closeBtn = CreateButton("CloseButton", panelRoot.transform, uiFont, "Đóng", 14f, new Color(0.65f, 0.22f, 0.22f), out _);
            RectTransform closeRt = closeBtn.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 1f);
            closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.pivot = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-14f, -14f);
            closeRt.sizeDelta = new Vector2(72f, 30f);

            // Dòng trạng thái + Thanh tiến trình lọc
            TMP_Text statusText = CreateTMP("StatusText", panelRoot.transform, uiFont, "Đang rảnh...", 15f, new Color(0.85f, 0.92f, 1f), TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            SetTopStretch(statusText.rectTransform, 16f, 16f, -54f, 26f);

            GameObject barBgObj = CreateUIObject("ProgressBarBg", panelRoot.transform);
            SetTopStretch(barBgObj.GetComponent<RectTransform>(), 16f, 16f, -84f, 22f);
            Image barBgImg = barBgObj.AddComponent<Image>();
            barBgImg.sprite = whiteSquare;
            barBgImg.color = new Color(0.06f, 0.08f, 0.11f, 0.95f);
            barBgImg.raycastTarget = false;

            GameObject barFillObj = CreateUIObject("ProgressFill", barBgObj.transform);
            SetStretchOffsets(barFillObj.GetComponent<RectTransform>(), 2f, 2f, 2f, 2f);
            Image progressFill = barFillObj.AddComponent<Image>();
            progressFill.sprite = whiteSquare;
            progressFill.color = new Color(0.22f, 0.72f, 0.96f, 1f);
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            progressFill.fillAmount = 0f;
            progressFill.raycastTarget = false;

            // Khung thông tin Đầu vào / Đầu ra
            GameObject infoBox = CreateUIObject("InfoBox", panelRoot.transform);
            SetStretchOffsets(infoBox.GetComponent<RectTransform>(), 16f, 16f, 118f, 118f);
            Image infoBg = infoBox.AddComponent<Image>();
            infoBg.color = new Color(0.06f, 0.07f, 0.1f, 0.85f);
            infoBg.raycastTarget = false;

            TMP_Text inputInfoText = CreateTMP("InputInfoText", infoBox.transform, uiFont, "Đầu vào: Nước bẩn", 14f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            SetTopStretch(inputInfoText.rectTransform, 12f, 12f, -8f, 26f);

            TMP_Text outputInfoText = CreateTMP("OutputInfoText", infoBox.transform, uiFont, "Thành phẩm: Nước sạch x0", 14f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            SetTopStretch(outputInfoText.rectTransform, 12f, 12f, -38f, 26f);

            // Nút Nạp nước bẩn (hàng 1)
            Button enqueueBtn = CreateButton("EnqueueButton", panelRoot.transform, uiFont, "Nạp 1 Nước bẩn", 15f, new Color(0.24f, 0.45f, 0.68f), out TMP_Text enqueueLbl);
            RectTransform enqRt = enqueueBtn.GetComponent<RectTransform>();
            enqRt.anchorMin = new Vector2(0f, 0f);
            enqRt.anchorMax = new Vector2(1f, 0f);
            enqRt.pivot = new Vector2(0.5f, 0f);
            enqRt.anchoredPosition = new Vector2(0f, 64f);
            enqRt.sizeDelta = new Vector2(-32f, 40f);

            // Hàng 2 nút: Lấy vào túi & Uống trực tiếp
            GameObject actionRow = CreateUIObject("BottomActionsRow", panelRoot.transform);
            RectTransform actRt = actionRow.GetComponent<RectTransform>();
            actRt.anchorMin = new Vector2(0f, 0f);
            actRt.anchorMax = new Vector2(1f, 0f);
            actRt.pivot = new Vector2(0.5f, 0f);
            actRt.anchoredPosition = new Vector2(0f, 14f);
            actRt.sizeDelta = new Vector2(-32f, 40f);

            HorizontalLayoutGroup rowLayout = actionRow.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 10f;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;
            rowLayout.childForceExpandHeight = true;

            Button collectBtn = CreateButton("CollectButton", actionRow.transform, uiFont, "Lấy tất cả", 14f, new Color(0.2f, 0.52f, 0.3f), out TMP_Text collectLbl);
            Button drinkBtn = CreateButton("DrinkButton", actionRow.transform, uiFont, "Uống ngay", 14f, new Color(0.16f, 0.52f, 0.66f), out TMP_Text drinkLbl);

            panelRoot.SetActive(false);

            // Gắn View & Presenter lên Canvas
            WaterPurifierPanelView view = canvas.GetComponent<WaterPurifierPanelView>();
            if (view == null) view = Undo.AddComponent<WaterPurifierPanelView>(canvas.gameObject);

            SerializedObject viewSO = new SerializedObject(view);
            viewSO.FindProperty("_panelRoot").objectReferenceValue = panelRoot;
            viewSO.FindProperty("_titleText").objectReferenceValue = titleText;
            viewSO.FindProperty("_statusText").objectReferenceValue = statusText;
            viewSO.FindProperty("_progressFill").objectReferenceValue = progressFill;
            viewSO.FindProperty("_inputInfoText").objectReferenceValue = inputInfoText;
            viewSO.FindProperty("_outputInfoText").objectReferenceValue = outputInfoText;
            viewSO.FindProperty("_enqueueButton").objectReferenceValue = enqueueBtn;
            viewSO.FindProperty("_enqueueButtonLabel").objectReferenceValue = enqueueLbl;
            viewSO.FindProperty("_collectButton").objectReferenceValue = collectBtn;
            viewSO.FindProperty("_collectButtonLabel").objectReferenceValue = collectLbl;
            viewSO.FindProperty("_drinkButton").objectReferenceValue = drinkBtn;
            viewSO.FindProperty("_drinkButtonLabel").objectReferenceValue = drinkLbl;
            viewSO.FindProperty("_closeButton").objectReferenceValue = closeBtn;
            viewSO.ApplyModifiedPropertiesWithoutUndo();

            WaterPurifierPresenter presenter = canvas.GetComponent<WaterPurifierPresenter>();
            if (presenter == null) presenter = Undo.AddComponent<WaterPurifierPresenter>(canvas.gameObject);

            SerializedObject presSO = new SerializedObject(presenter);
            presSO.FindProperty("_view").objectReferenceValue = view;
            presSO.FindProperty("_targetSelector").objectReferenceValue = Object.FindFirstObjectByType<PlayerTargetSelector>();
            presSO.FindProperty("_playerInventory").objectReferenceValue = Object.FindFirstObjectByType<PlayerInventoryController>();
            presSO.FindProperty("_playerSurvival").objectReferenceValue = Object.FindFirstObjectByType<PlayerSurvivalController>();
            presSO.FindProperty("_debugDirtyWaterItem").objectReferenceValue = dirtyWater;
            presSO.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(canvas.gameObject);
            EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        }

        // ==================== TIỆN ÍCH ASSET / SPRITE / UI ====================

        private static void ApplyBuildingSortingLayer(SpriteRenderer sr)
        {
            int id = SortingLayer.NameToID("Buildings");
            if (SortingLayer.IsValid(id))
                sr.sortingLayerName = "Buildings";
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

        private static Sprite GetOrCreateCircleSprite(string path, Color outerColor, Color innerColor)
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
                    else if (d < 0.45f) tex.SetPixel(x, y, innerColor);
                    else tex.SetPixel(x, y, outerColor);
                }
            }
            tex.Apply();
            return SaveAndImportSprite(tex, path, 64f);
        }

        private static Sprite GetOrCreateBoxSprite(string path, Color fillColor, Color borderColor)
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
            return SaveAndImportSprite(tex, path, 64f);
        }

        private static Sprite SaveAndImportSprite(Texture2D tex, string path, float ppu)
        {
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ppu;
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

        private static TMP_FontAsset FindPreferredFont(Canvas canvas)
        {
            TMP_Text[] texts = canvas.GetComponentsInChildren<TMP_Text>(true);
            TMP_FontAsset fallback = null;
            foreach (TMP_Text t in texts)
            {
                if (t == null || t.font == null) continue;
                if (fallback == null) fallback = t.font;
                if (!t.font.name.Contains("LiberationSans")) return t.font;
            }
            return fallback != null ? fallback : TMP_Settings.defaultFontAsset;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return go;
        }

        private static TMP_Text CreateTMP(
            string name, Transform parent, TMP_FontAsset font,
            string text, float fontSize, Color color,
            TextAlignmentOptions alignment, FontStyles style)
        {
            GameObject go = CreateUIObject(name, parent);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.fontStyle = style;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateButton(
            string name, Transform parent, TMP_FontAsset font,
            string label, float fontSize, Color bgColor, out TMP_Text labelComp)
        {
            GameObject go = CreateUIObject(name, parent);
            Image img = go.AddComponent<Image>();
            img.color = bgColor;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            labelComp = CreateTMP("Label", go.transform, font, label, fontSize, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetStretchOffsets(labelComp.rectTransform, 6f, 6f, 2f, 2f);
            return btn;
        }

        private static void SetTopAnchored(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void SetTopStretch(RectTransform rt, float left, float right, float y, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2((left - right) * 0.5f, y);
            rt.sizeDelta = new Vector2(-(left + right), height);
        }

        private static void SetStretchOffsets(RectTransform rt, float left, float right, float top, float bottom)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }
    }
}