using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Pets;
using SurvivalGame.UI;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click cho Bước 11.4:
    /// Tự sinh 4 Sprite Chibi Pet tạm, 4 PetDataSO, 4 Prefab, gắn PlayerPetController lên Player
    /// và dựng bảng UI PetRosterPanel (phím P) đồng bộ 1080p trên Canvas.
    /// </summary>
    public static class PetSystemBuilderEditor
    {
        private const string ArtPetsFolder = "Assets/_Project/Art/Pets";
        private const string SoPetsFolder = "Assets/_Project/ScriptableObjects/Pets";
        private const string PrefabsPetsFolder = "Assets/_Project/Prefabs/Pets";

        private static readonly Color PanelBgColor = new Color(0.09f, 0.11f, 0.15f, 0.94f);

        [MenuItem("SurvivalGame/Step 11.4 Setup/Tạo đủ 4 PetDataSO, 4 Prefab, UI PetRoster & nối Player")]
        public static void BuildPetSystem()
        {
            EnsureFolder(ArtPetsFolder);
            EnsureFolder(SoPetsFolder);
            EnsureFolder(PrefabsPetsFolder);

            WorldConfigSO worldConfig = FindFirstAsset<WorldConfigSO>();
            LayerMask enemyMask = LayerMask.GetMask("Enemy");

            // 1. Tạo 4 Sprite Pet Chibi tròn (có đôi tai nhỏ dễ phân biệt)
            Sprite sprMechanic = CreateChibiPetSprite(ArtPetsFolder + "/Spr_Pet_Mechanic.png", new Color(0.95f, 0.65f, 0.18f), new Color(0.35f, 0.25f, 0.1f));
            Sprite sprCombat = CreateChibiPetSprite(ArtPetsFolder + "/Spr_Pet_Combat.png", new Color(0.88f, 0.25f, 0.25f), new Color(0.4f, 0.1f, 0.1f));
            Sprite sprCollector = CreateChibiPetSprite(ArtPetsFolder + "/Spr_Pet_Collector.png", new Color(0.24f, 0.78f, 0.45f), new Color(0.1f, 0.38f, 0.2f));
            Sprite sprSupport = CreateChibiPetSprite(ArtPetsFolder + "/Spr_Pet_Support.png", new Color(0.32f, 0.74f, 0.96f), new Color(0.12f, 0.35f, 0.52f));

            // 2. Tạo 4 PetDataSO & 4 Prefab
            PetDataSO petMechanic = CreatePetAssetAndPrefab(
                "Pet_Mechanic", "Cún Thợ Máy", PetType.Mechanic, sprMechanic,
                unlockCost: 50, moveSpeed: 5.5f, scanRadius: 7.5f, actionRange: 1.2f, cooldown: 2.0f, power: 0.05f, warmth: false,
                desc: "Tự động tìm công trình hư hại quanh bạn và sửa +5% MaxHP mỗi 2 giây.",
                worldConfig, enemyMask);

            PetDataSO petCombat = CreatePetAssetAndPrefab(
                "Pet_Combat", "Sói Chiến Đấu", PetType.Combat, sprCombat,
                unlockCost: 80, moveSpeed: 6.4f, scanRadius: 7.0f, actionRange: 0.95f, cooldown: 1.1f, power: 18f, warmth: false,
                desc: "Chủ động lao vào cắn Zombie trong bán kính 7m (18 sát thương / 1.1s).",
                worldConfig, enemyMask);

            PetDataSO petCollector = CreatePetAssetAndPrefab(
                "Pet_Collector", "Cáo Thu Thập", PetType.Collector, sprCollector,
                unlockCost: 60, moveSpeed: 6.8f, scanRadius: 8.5f, actionRange: 1.1f, cooldown: 0.45f, power: 1f, warmth: false,
                desc: "Tự động chạy tới các vật phẩm rơi trong 8.5m và hút về túi đồ cho bạn.",
                worldConfig, enemyMask);

            PetDataSO petSupport = CreatePetAssetAndPrefab(
                "Pet_Support", "Tinh Linh Hỗ Trợ", PetType.Support, sprSupport,
                unlockCost: 100, moveSpeed: 5.2f, scanRadius: 4.5f, actionRange: 1.8f, cooldown: 3.0f, power: 6f, warmth: true,
                desc: "Tỏa hơi ấm chống lạnh ban đêm và hồi +6 HP mỗi 3 giây khi bạn bị thương.",
                worldConfig, enemyMask);

            List<PetDataSO> allPets = new List<PetDataSO> { petMechanic, petCombat, petCollector, petSupport };

            // 3. Gắn & nối PlayerPetController lên Player
            PlayerPetController playerPets = WirePlayerPetController(allPets, worldConfig, enemyMask);

            // 4. Dựng bảng UI PetRosterPanel (phím P) trên Canvas
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas != null)
            {
                BuildPetRosterPanelOnCanvas(canvas, playerPets);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Step 11.4 Builder] Đã tạo xong 4 PetDataSO, 4 Prefab Pet, gắn PlayerPetController và dựng PetRosterPanel (phím P)!");
        }

        private static PetDataSO CreatePetAssetAndPrefab(
            string id, string displayName, PetType type, Sprite sprite,
            int unlockCost, float moveSpeed, float scanRadius, float actionRange,
            float cooldown, float power, bool warmth, string desc,
            WorldConfigSO worldConfig, LayerMask enemyMask)
        {
            string soPath = $"{SoPetsFolder}/{id}.asset";
            PetDataSO data = AssetDatabase.LoadAssetAtPath<PetDataSO>(soPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<PetDataSO>();
                AssetDatabase.CreateAsset(data, soPath);
            }

            data.petId = id.ToLowerInvariant();
            data.displayName = displayName;
            data.petType = type;
            data.icon = sprite;
            data.description = desc;
            data.unlockSpCost = unlockCost;
            data.moveSpeed = moveSpeed;
            data.followMinDistance = 1.5f;
            data.followMaxDistance = 3.0f;
            data.catchUpSpeed = 4.5f;
            data.maxLeashDistance = 10f;
            data.scanRadius = scanRadius;
            data.actionRange = actionRange;
            data.skillCooldown = cooldown;
            data.skillPower = power;
            data.providesNightWarmth = warmth;

            // Tạo Prefab
            string prefabPath = $"{PrefabsPetsFolder}/{id}.prefab";
            GameObject root = new GameObject(id);
            root.transform.localScale = new Vector3(0.65f, 0.65f, 1f);

            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            int entitiesLayer = SortingLayer.NameToID("Entities");
            if (SortingLayer.IsValid(entitiesLayer))
                sr.sortingLayerName = "Entities";
            sr.sortingOrder = 5;

            BasePet petComp = root.AddComponent<BasePet>();
            SerializedObject petSO = new SerializedObject(petComp);
            petSO.FindProperty("_data").objectReferenceValue = data;
            petSO.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            petSO.FindProperty("_enemyLayerMask").intValue = enemyMask.value;
            petSO.ApplyModifiedPropertiesWithoutUndo();

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            data.prefab = savedPrefab;
            EditorUtility.SetDirty(data);
            return data;
        }

        private static PlayerPetController WirePlayerPetController(List<PetDataSO> allPets, WorldConfigSO worldConfig, LayerMask enemyMask)
        {
            PlayerCraftingController playerCrafting = Object.FindFirstObjectByType<PlayerCraftingController>();
            if (playerCrafting == null) return null;

            PlayerPetController petCtrl = playerCrafting.GetComponent<PlayerPetController>();
            if (petCtrl == null)
                petCtrl = Undo.AddComponent<PlayerPetController>(playerCrafting.gameObject);

            SerializedObject so = new SerializedObject(petCtrl);
            SerializedProperty listProp = so.FindProperty("_allPets");
            listProp.arraySize = allPets.Count;
            for (int i = 0; i < allPets.Count; i++)
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = allPets[i];

            so.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            so.FindProperty("_enemyLayerMask").intValue = enemyMask.value;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(petCtrl);
            EditorSceneManager.MarkSceneDirty(petCtrl.gameObject.scene);
            return petCtrl;
        }

        private static void BuildPetRosterPanelOnCanvas(Canvas canvas, PlayerPetController playerPets)
        {
            Transform existing = canvas.transform.Find("PetRosterPanel");
            if (existing != null)
                Undo.DestroyObjectImmediate(existing.gameObject);

            TMP_FontAsset uiFont = FindPreferredFont(canvas);

            GameObject panelRoot = CreateUIObject("PetRosterPanel", canvas.transform);
            Undo.RegisterCreatedObjectUndo(panelRoot, "Create PetRosterPanel");
            RectTransform panelRt = panelRoot.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.sizeDelta = new Vector2(620f, 440f);
            panelRt.anchoredPosition = Vector2.zero;

            Image panelBg = panelRoot.AddComponent<Image>();
            panelBg.color = PanelBgColor;
            panelBg.raycastTarget = true;

            // Thanh tiêu đề
            GameObject headerRow = CreateUIObject("HeaderRow", panelRoot.transform);
            RectTransform headerRt = headerRow.GetComponent<RectTransform>();
            headerRt.anchorMin = new Vector2(0f, 1f);
            headerRt.anchorMax = new Vector2(1f, 1f);
            headerRt.pivot = new Vector2(0.5f, 1f);
            headerRt.anchoredPosition = new Vector2(0f, -10f);
            headerRt.sizeDelta = new Vector2(-24f, 36f);

            TMP_Text headerTitle = CreateTMP("HeaderTitleText", headerRow.transform, uiFont, "PET ĐỒNG HÀNH — Đang gọi: Chưa triệu hồi", 16f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            SetStretchOffsets(headerTitle.rectTransform, 4f, 250f, 0f, 0f);

            TMP_Text spText = CreateTMP("SPBalanceText", headerRow.transform, uiFont, "SP: 0", 15f, new Color(1f, 0.88f, 0.4f), TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            RectTransform spRt = spText.rectTransform;
            spRt.anchorMin = new Vector2(1f, 0.5f);
            spRt.anchorMax = new Vector2(1f, 0.5f);
            spRt.pivot = new Vector2(1f, 0.5f);
            spRt.anchoredPosition = new Vector2(-156f, 0f);
            spRt.sizeDelta = new Vector2(88f, 30f);

            Button dismissBtn = CreateButton("DismissButton", headerRow.transform, uiFont, "Cất Pet", 13f, new Color(0.45f, 0.36f, 0.22f), out _);
            RectTransform disRt = dismissBtn.GetComponent<RectTransform>();
            disRt.anchorMin = new Vector2(1f, 0.5f);
            disRt.anchorMax = new Vector2(1f, 0.5f);
            disRt.pivot = new Vector2(1f, 0.5f);
            disRt.anchoredPosition = new Vector2(-76f, 0f);
            disRt.sizeDelta = new Vector2(74f, 30f);

            Button closeBtn = CreateButton("CloseButton", headerRow.transform, uiFont, "Đóng", 13f, new Color(0.65f, 0.22f, 0.22f), out _);
            RectTransform closeRt = closeBtn.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 0.5f);
            closeRt.anchorMax = new Vector2(1f, 0.5f);
            closeRt.pivot = new Vector2(1f, 0.5f);
            closeRt.anchoredPosition = Vector2.zero;
            closeRt.sizeDelta = new Vector2(70f, 30f);

            // Danh sách 4 thẻ Pet
            GameObject listObj = CreateUIObject("PetListContainer", panelRoot.transform);
            SetStretchOffsets(listObj.GetComponent<RectTransform>(), 14f, 14f, 54f, 14f);

            VerticalLayoutGroup vLayout = listObj.AddComponent<VerticalLayoutGroup>();
            vLayout.spacing = 8f;
            vLayout.childControlWidth = true;
            vLayout.childControlHeight = true;
            vLayout.childForceExpandWidth = true;
            vLayout.childForceExpandHeight = true;

            PetRowView[] rows = new PetRowView[4];
            for (int i = 0; i < 4; i++)
            {
                rows[i] = CreatePetRow(listObj.transform, i, uiFont);
            }

            panelRoot.SetActive(false);

            // Gắn View & Presenter lên Canvas
            PetRosterPanelView view = canvas.GetComponent<PetRosterPanelView>();
            if (view == null) view = Undo.AddComponent<PetRosterPanelView>(canvas.gameObject);

            SerializedObject viewSO = new SerializedObject(view);
            viewSO.FindProperty("_panelRoot").objectReferenceValue = panelRoot;
            viewSO.FindProperty("_headerTitleText").objectReferenceValue = headerTitle;
            viewSO.FindProperty("_spBalanceText").objectReferenceValue = spText;
            viewSO.FindProperty("_dismissButton").objectReferenceValue = dismissBtn;
            viewSO.FindProperty("_closeButton").objectReferenceValue = closeBtn;

            SerializedProperty rowsProp = viewSO.FindProperty("_petRows");
            rowsProp.arraySize = 4;
            for (int i = 0; i < 4; i++)
                rowsProp.GetArrayElementAtIndex(i).objectReferenceValue = rows[i];

            viewSO.ApplyModifiedPropertiesWithoutUndo();

            PetRosterPresenter presenter = canvas.GetComponent<PetRosterPresenter>();
            if (presenter == null) presenter = Undo.AddComponent<PetRosterPresenter>(canvas.gameObject);

            SerializedObject presSO = new SerializedObject(presenter);
            presSO.FindProperty("_view").objectReferenceValue = view;
            presSO.FindProperty("_playerPets").objectReferenceValue = playerPets;
            presSO.FindProperty("_playerCrafting").objectReferenceValue = Object.FindFirstObjectByType<PlayerCraftingController>();
            presSO.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(canvas.gameObject);
            EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        }

        private static PetRowView CreatePetRow(Transform parent, int index, TMP_FontAsset uiFont)
        {
            GameObject rowObj = CreateUIObject($"PetRow_{index + 1}", parent);
            Image bg = rowObj.AddComponent<Image>();
            bg.color = new Color(0.14f, 0.16f, 0.21f, 0.95f);
            bg.raycastTarget = false;

            GameObject iconObj = CreateUIObject("Icon", rowObj.transform);
            RectTransform iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(12f, 0f);
            iconRt.sizeDelta = new Vector2(54f, 54f);
            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            TMP_Text titleText = CreateTMP("TitleText", rowObj.transform, uiFont, "Tên Pet", 15f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            titleText.rectTransform.anchorMin = new Vector2(0f, 0.58f);
            titleText.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            titleText.rectTransform.offsetMin = new Vector2(78f, 0f);
            titleText.rectTransform.offsetMax = new Vector2(-155f, 0f);

            TMP_Text descText = CreateTMP("DescText", rowObj.transform, uiFont, "Mô tả kỹ năng", 12f, new Color(0.82f, 0.85f, 0.9f), TextAlignmentOptions.TopLeft, FontStyles.Normal);
            descText.textWrappingMode = TextWrappingModes.Normal;
            descText.rectTransform.anchorMin = new Vector2(0f, 0.06f);
            descText.rectTransform.anchorMax = new Vector2(1f, 0.58f);
            descText.rectTransform.offsetMin = new Vector2(78f, 0f);
            descText.rectTransform.offsetMax = new Vector2(-155f, 0f);

            TMP_Text statusText = CreateTMP("StatusText", rowObj.transform, uiFont, "Giá: 50 SP", 12f, Color.white, TextAlignmentOptions.MidlineRight, FontStyles.Normal);
            RectTransform stRt = statusText.rectTransform;
            stRt.anchorMin = new Vector2(1f, 1f);
            stRt.anchorMax = new Vector2(1f, 1f);
            stRt.pivot = new Vector2(1f, 1f);
            stRt.anchoredPosition = new Vector2(-10f, -6f);
            stRt.sizeDelta = new Vector2(140f, 22f);

            Button actionBtn = CreateButton("ActionButton", rowObj.transform, uiFont, "Mở khóa", 13f, new Color(0.2f, 0.52f, 0.3f), out TMP_Text btnLabel);
            RectTransform btnRt = actionBtn.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(1f, 0f);
            btnRt.anchorMax = new Vector2(1f, 0f);
            btnRt.pivot = new Vector2(1f, 0f);
            btnRt.anchoredPosition = new Vector2(-10f, 8f);
            btnRt.sizeDelta = new Vector2(140f, 36f);

            PetRowView rowView = rowObj.AddComponent<PetRowView>();
            SerializedObject rowSO = new SerializedObject(rowView);
            rowSO.FindProperty("_iconImage").objectReferenceValue = iconImg;
            rowSO.FindProperty("_titleText").objectReferenceValue = titleText;
            rowSO.FindProperty("_descriptionText").objectReferenceValue = descText;
            rowSO.FindProperty("_statusText").objectReferenceValue = statusText;
            rowSO.FindProperty("_actionButton").objectReferenceValue = actionBtn;
            rowSO.FindProperty("_actionButtonBg").objectReferenceValue = actionBtn.GetComponent<Image>();
            rowSO.FindProperty("_actionButtonLabel").objectReferenceValue = btnLabel;
            rowSO.ApplyModifiedPropertiesWithoutUndo();

            return rowView;
        }

        // ==================== TIỆN ÍCH SPRITE & UI ====================

        private static Sprite CreateChibiPetSprite(string path, Color bodyColor, Color earColor)
        {
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 bodyCenter = new Vector2(32f, 28f);
            Vector2 leftEar = new Vector2(18f, 48f);
            Vector2 rightEar = new Vector2(46f, 48f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y);
                    float dBody = Vector2.Distance(p, bodyCenter);
                    float dEarL = Vector2.Distance(p, leftEar);
                    float dEarR = Vector2.Distance(p, rightEar);

                    if (dBody <= 19f)
                    {
                        bool isEye = (Vector2.Distance(p, new Vector2(26f, 31f)) <= 2.3f)
                                  || (Vector2.Distance(p, new Vector2(38f, 31f)) <= 2.3f);
                        tex.SetPixel(x, y, isEye ? Color.black : (dBody > 16.5f ? earColor : bodyColor));
                    }
                    else if (dEarL <= 8f || dEarR <= 8f)
                    {
                        tex.SetPixel(x, y, earColor);
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 64f;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static T FindFirstAsset<T>() where T : Object
        {
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            if (guids.Length == 0) return null;
            return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0]));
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

        private static void SetStretchOffsets(RectTransform rt, float left, float right, float top, float bottom)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }
    }
}