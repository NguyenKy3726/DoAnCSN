using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Gameplay.Survival;
using SurvivalGame.Systems.Defense;
using SurvivalGame.Systems.Time;
using SurvivalGame.Systems.Weather;
using SurvivalGame.UI;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor đồng bộ toàn bộ giao diện trên Canvas (CanvasScaler chuẩn 1920x1080,
    /// HUD_Survival, HUD_TopRight, HUD_Hotbar và UpgradePanel) cùng phong cách với CraftingPanel.
    /// </summary>
    public static class GameplayCanvasBuilderEditor
    {
        private const string UiArtFolder = "Assets/_Project/Art/UI";
        private const string WhiteSquarePath = UiArtFolder + "/UI_WhiteSquare.png";
        private const string SlotBorderPath = UiArtFolder + "/UI_SlotBorder.png";

        // Bảng màu thống nhất toàn bộ giao diện
        private static readonly Color PanelBgColor = new Color(0.09f, 0.11f, 0.15f, 0.92f);
        private static readonly Color BarBgColor = new Color(0.08f, 0.09f, 0.12f, 0.88f);
        private static readonly Color SlotBgColor = new Color(0.12f, 0.14f, 0.18f, 0.9f);
        private static readonly Color BorderGoldColor = new Color(1f, 0.84f, 0.25f, 1f);
        private static readonly Color ConfirmGreenColor = new Color(0.2f, 0.52f, 0.3f, 1f);
        private static readonly Color CloseRedColor = new Color(0.65f, 0.22f, 0.22f, 1f);

        [MenuItem("SurvivalGame/UI Setup/Đồng bộ toàn bộ HUD & UpgradePanel (Chuẩn nét 1080p)")]
        public static void RebuildUnifiedCanvasUI()
        {
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                EditorUtility.DisplayDialog("Thiếu Canvas", "Không tìm thấy Canvas nào trong Scene hiện tại!", "OK");
                return;
            }

            bool proceed = EditorUtility.DisplayDialog(
                "Đồng bộ giao diện Canvas",
                "Công cụ sẽ chuẩn hóa CanvasScaler (1920x1080 hết mờ chữ) và dựng lại thống nhất 4 cụm:\n" +
                "• HUD_Survival (5 thanh sinh tồn)\n" +
                "• HUD_TopRight (Đồng hồ, Pha, Thời tiết, Trần phòng thủ)\n" +
                "• HUD_Hotbar (8 ô phím 1-8)\n" +
                "• UpgradePanel (Bảng nâng cấp công trình)\n\n" +
                "(CraftingPanel được giữ nguyên). Tiếp tục?",
                "Đồng bộ ngay",
                "Hủy");

            if (!proceed) return;

            // 1. Chuẩn hóa CanvasScaler để chữ sắc nét, không bị giãn mờ
            ConfigureCanvasScaler(canvas);

            // 2. Lấy font tiếng Việt ưu tiên trước khi dọn các cụm UI cũ
            TMP_FontAsset uiFont = FindPreferredFont(canvas);
            Sprite whiteSquare = GetOrCreateWhiteSquareSprite();
            Sprite slotBorder = GetOrCreateSlotBorderSprite();

            // 3. Xóa các cụm cũ nếu đã tồn tại để dựng lại sạch sẽ
            DestroyChildIfExists(canvas.transform, "HUD_Survival");
            DestroyChildIfExists(canvas.transform, "HUD_TopRight");
            DestroyChildIfExists(canvas.transform, "HUD_Hotbar");
            DestroyChildIfExists(canvas.transform, "UpgradePanel");

            // 4. Dựng lại đủ 4 cụm UI thống nhất
            SurvivalHudView survivalView = BuildSurvivalHud(canvas.transform, uiFont, whiteSquare);
            BuildTopRightHud(canvas.transform, uiFont, out WorldStatusHudView worldStatusView, out DefenseCapView defenseCapView);
            HotbarView hotbarView = BuildHotbarHud(canvas.transform, uiFont, slotBorder);
            UpgradePanelView upgradeView = BuildUpgradePanel(canvas, uiFont);

            // 5. Gắn & nối dây đủ 3 Presenter trên Canvas
            WireGameplayHudPresenter(canvas, survivalView, worldStatusView, defenseCapView);
            WireHotbarPresenter(canvas, hotbarView);
            WireBuildingUpgradePresenter(canvas, upgradeView);

            EditorUtility.SetDirty(canvas.gameObject);
            EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);

            Debug.Log("[GameplayCanvasBuilder] Đã đồng bộ xong toàn bộ HUD, Hotbar, UpgradePanel và chuẩn hóa CanvasScaler 1920x1080!");
        }

        private static void ConfigureCanvasScaler(Canvas canvas)
        {
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null)
                scaler = Undo.AddComponent<CanvasScaler>(canvas.gameObject);

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;

            if (canvas.GetComponent<GraphicRaycaster>() == null)
                Undo.AddComponent<GraphicRaycaster>(canvas.gameObject);
        }

        // ==================== 1. HUD SINH TỒN (GÓC TRÊN TRÁI) ====================

        private static SurvivalHudView BuildSurvivalHud(Transform canvasTransform, TMP_FontAsset uiFont, Sprite whiteSquare)
        {
            GameObject root = CreateUIObject("HUD_Survival", canvasTransform);
            Undo.RegisterCreatedObjectUndo(root, "Create HUD_Survival");

            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(24f, -24f);
            rt.sizeDelta = new Vector2(260f, 174f);

            VerticalLayoutGroup layout = root.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 6f;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            SurvivalHudView view = root.AddComponent<SurvivalHudView>();
            SerializedObject viewSO = new SerializedObject(view);

            CreateStatBar(root.transform, "Bar_HP", "HP: 150/150", new Color(0.84f, 0.22f, 0.22f), uiFont, whiteSquare, viewSO, "_hpBar");
            CreateStatBar(root.transform, "Bar_Hunger", "Đói: 150/150", new Color(0.88f, 0.52f, 0.16f), uiFont, whiteSquare, viewSO, "_hungerBar");
            CreateStatBar(root.transform, "Bar_Thirst", "Khát: 150/150", new Color(0.18f, 0.58f, 0.88f), uiFont, whiteSquare, viewSO, "_thirstBar");
            CreateStatBar(root.transform, "Bar_Temp", "Nhiệt: 150/150", new Color(0.86f, 0.72f, 0.16f), uiFont, whiteSquare, viewSO, "_temperatureBar");
            CreateStatBar(root.transform, "Bar_Hygiene", "Vệ sinh: 150/150", new Color(0.24f, 0.72f, 0.42f), uiFont, whiteSquare, viewSO, "_hygieneBar");

            viewSO.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static void CreateStatBar(
            Transform parent, string name, string previewText, Color fillColor,
            TMP_FontAsset uiFont, Sprite whiteSquare, SerializedObject viewSO, string structPropName)
        {
            GameObject barObj = CreateUIObject(name, parent);
            RectTransform barRect = barObj.GetComponent<RectTransform>();
            barRect.sizeDelta = new Vector2(260f, 28f);

            Image bg = barObj.AddComponent<Image>();
            bg.sprite = whiteSquare;
            bg.color = BarBgColor;
            bg.raycastTarget = false;

            // Thanh màu Filled chạy ngang
            GameObject fillObj = CreateUIObject("Fill", barObj.transform);
            SetStretchOffsets(fillObj.GetComponent<RectTransform>(), 2f, 2f, 2f, 2f);

            Image fillImg = fillObj.AddComponent<Image>();
            fillImg.sprite = whiteSquare;
            fillImg.color = fillColor;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 1f;
            fillImg.raycastTarget = false;

            // Chữ hiển thị số liệu
            TMP_Text valText = CreateTMP(
                "ValueText", barObj.transform, uiFont,
                previewText, 15f, Color.white,
                TextAlignmentOptions.Center, FontStyles.Bold);
            SetStretchOffsets(valText.rectTransform, 6f, 6f, 0f, 0f);

            SerializedProperty structProp = viewSO.FindProperty(structPropName);
            structProp.FindPropertyRelative("fillImage").objectReferenceValue = fillImg;
            structProp.FindPropertyRelative("valueText").objectReferenceValue = valText;
        }

        // ==================== 2. HUD ĐỒNG HỒ, THỜI TIẾT & TRẦN (GÓC TRÊN PHẢI) ====================

        private static void BuildTopRightHud(
            Transform canvasTransform, TMP_FontAsset uiFont,
            out WorldStatusHudView worldStatusView, out DefenseCapView defenseCapView)
        {
            GameObject root = CreateUIObject("HUD_TopRight", canvasTransform);
            Undo.RegisterCreatedObjectUndo(root, "Create HUD_TopRight");

            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-24f, -24f);
            rt.sizeDelta = new Vector2(330f, 126f);

            Image bg = root.AddComponent<Image>();
            bg.color = PanelBgColor;
            bg.raycastTarget = false;

            VerticalLayoutGroup layout = root.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 10, 10);
            layout.spacing = 4f;
            layout.childAlignment = TextAnchor.UpperRight;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            TMP_Text dayTimeText = CreateTMP("DayTimeText", root.transform, uiFont, "Ngày 1 | 07:00", 18f, Color.white, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            TMP_Text phaseText = CreateTMP("PhaseText", root.transform, uiFont, "Pha: Ban ngày", 16f, new Color(1f, 0.96f, 0.65f), TextAlignmentOptions.MidlineRight, FontStyles.Normal);
            TMP_Text weatherText = CreateTMP("WeatherText", root.transform, uiFont, "Thời tiết: Quang đãng", 16f, Color.white, TextAlignmentOptions.MidlineRight, FontStyles.Normal);
            TMP_Text defenseCapText = CreateTMP("DefenseCapText", root.transform, uiFont, "Trần phòng thủ: 0/120", 16f, Color.white, TextAlignmentOptions.MidlineRight, FontStyles.Bold);

            worldStatusView = root.AddComponent<WorldStatusHudView>();
            SerializedObject worldSO = new SerializedObject(worldStatusView);
            worldSO.FindProperty("_dayTimeText").objectReferenceValue = dayTimeText;
            worldSO.FindProperty("_phaseText").objectReferenceValue = phaseText;
            worldSO.FindProperty("_weatherText").objectReferenceValue = weatherText;
            worldSO.ApplyModifiedPropertiesWithoutUndo();

            defenseCapView = root.AddComponent<DefenseCapView>();
            SerializedObject capSO = new SerializedObject(defenseCapView);
            capSO.FindProperty("_capText").objectReferenceValue = defenseCapText;
            capSO.ApplyModifiedPropertiesWithoutUndo();
        }

        // ==================== 3. HOTBAR 8 Ô (GIỮA CẠNH DƯỚI) ====================

        private static HotbarView BuildHotbarHud(Transform canvasTransform, TMP_FontAsset uiFont, Sprite slotBorder)
        {
            GameObject root = CreateUIObject("HUD_Hotbar", canvasTransform);
            Undo.RegisterCreatedObjectUndo(root, "Create HUD_Hotbar");

            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 18f);
            rt.sizeDelta = new Vector2(616f, 108f);

            // Nhãn tên vật phẩm đang cầm
            TMP_Text selectedNameText = CreateTMP(
                "SelectedItemNameText", root.transform, uiFont,
                "Tay không", 16f, Color.white,
                TextAlignmentOptions.Center, FontStyles.Bold);
            RectTransform nameRt = selectedNameText.rectTransform;
            nameRt.anchorMin = new Vector2(0.5f, 1f);
            nameRt.anchorMax = new Vector2(0.5f, 1f);
            nameRt.pivot = new Vector2(0.5f, 1f);
            nameRt.anchoredPosition = Vector2.zero;
            nameRt.sizeDelta = new Vector2(400f, 26f);

            // Hàng 8 ô Hotbar
            GameObject slotsRow = CreateUIObject("SlotsRow", root.transform);
            RectTransform rowRt = slotsRow.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.5f, 0f);
            rowRt.anchorMax = new Vector2(0.5f, 0f);
            rowRt.pivot = new Vector2(0.5f, 0f);
            rowRt.anchoredPosition = Vector2.zero;
            rowRt.sizeDelta = new Vector2(616f, 74f);

            HorizontalLayoutGroup rowLayout = slotsRow.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 8f;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = false;
            rowLayout.childControlHeight = false;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = false;

            HotbarSlotView[] slotViews = new HotbarSlotView[8];
            for (int i = 0; i < 8; i++)
            {
                slotViews[i] = CreateHotbarSlot(slotsRow.transform, i, uiFont, slotBorder);
            }

            HotbarView hotbarView = root.AddComponent<HotbarView>();
            SerializedObject hotbarSO = new SerializedObject(hotbarView);
            SerializedProperty slotsProp = hotbarSO.FindProperty("_slots");
            slotsProp.arraySize = 8;
            for (int i = 0; i < 8; i++)
                slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = slotViews[i];

            hotbarSO.FindProperty("_selectedItemNameText").objectReferenceValue = selectedNameText;
            hotbarSO.ApplyModifiedPropertiesWithoutUndo();
            return hotbarView;
        }

        private static HotbarSlotView CreateHotbarSlot(Transform parent, int index, TMP_FontAsset uiFont, Sprite slotBorder)
        {
            GameObject slotObj = CreateUIObject($"Slot_{index + 1}", parent);
            slotObj.GetComponent<RectTransform>().sizeDelta = new Vector2(68f, 68f);

            Image bg = slotObj.AddComponent<Image>();
            bg.color = SlotBgColor;
            bg.raycastTarget = true; // Giữ bật để click chuột chọn ô và chặn đánh xuyên UI

            Button btn = slotObj.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;

            // Viền vàng rỗng (9-sliced) khi ô đang được chọn
            GameObject borderObj = CreateUIObject("SelectionBorder", slotObj.transform);
            SetStretchOffsets(borderObj.GetComponent<RectTransform>(), -2f, -2f, -2f, -2f);
            Image borderImg = borderObj.AddComponent<Image>();
            borderImg.sprite = slotBorder;
            borderImg.type = Image.Type.Sliced;
            borderImg.color = BorderGoldColor;
            borderImg.raycastTarget = false;
            borderImg.enabled = (index == 0);

            // Icon vật phẩm
            GameObject iconObj = CreateUIObject("Icon", slotObj.transform);
            SetStretchOffsets(iconObj.GetComponent<RectTransform>(), 8f, 8f, 8f, 8f);
            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            iconImg.enabled = false;

            // Tên dự phòng khi chưa có Sprite
            TMP_Text fallbackText = CreateTMP(
                "FallbackNameText", slotObj.transform, uiFont,
                string.Empty, 12f, Color.white,
                TextAlignmentOptions.Center, FontStyles.Normal);
            fallbackText.textWrappingMode = TextWrappingModes.Normal;
            SetStretchOffsets(fallbackText.rectTransform, 4f, 4f, 14f, 14f);
            fallbackText.enabled = false;

            // Số phím tắt (1 -> 8) góc trên trái
            TMP_Text keyNumText = CreateTMP(
                "KeyNumberText", slotObj.transform, uiFont,
                (index + 1).ToString(), 13f, new Color(0.75f, 0.78f, 0.85f),
                TextAlignmentOptions.TopLeft, FontStyles.Bold);
            SetStretchOffsets(keyNumText.rectTransform, 5f, 4f, 3f, 4f);

            // Số lượng / độ bền góc dưới phải
            TMP_Text qtyText = CreateTMP(
                "QuantityText", slotObj.transform, uiFont,
                string.Empty, 13f, Color.white,
                TextAlignmentOptions.BottomRight, FontStyles.Bold);
            SetStretchOffsets(qtyText.rectTransform, 4f, 5f, 4f, 3f);

            HotbarSlotView slotView = slotObj.AddComponent<HotbarSlotView>();
            SerializedObject slotSO = new SerializedObject(slotView);
            slotSO.FindProperty("_slotButton").objectReferenceValue = btn;
            slotSO.FindProperty("_backgroundImage").objectReferenceValue = bg;
            slotSO.FindProperty("_selectionBorder").objectReferenceValue = borderImg;
            slotSO.FindProperty("_iconImage").objectReferenceValue = iconImg;
            slotSO.FindProperty("_keyNumberText").objectReferenceValue = keyNumText;
            slotSO.FindProperty("_quantityText").objectReferenceValue = qtyText;
            slotSO.FindProperty("_fallbackNameText").objectReferenceValue = fallbackText;
            slotSO.ApplyModifiedPropertiesWithoutUndo();

            return slotView;
        }

        // ==================== 4. BẢNG NÂNG CẤP CÔNG TRÌNH (UPGRADEPANEL) ====================

        private static UpgradePanelView BuildUpgradePanel(Canvas canvas, TMP_FontAsset uiFont)
        {
            GameObject panelRoot = CreateUIObject("UpgradePanel", canvas.transform);
            Undo.RegisterCreatedObjectUndo(panelRoot, "Create UpgradePanel");

            RectTransform rt = panelRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(440f, 300f);

            Image bg = panelRoot.AddComponent<Image>();
            bg.color = PanelBgColor;
            bg.raycastTarget = true;

            // Tiêu đề nâng cấp
            TMP_Text titleText = CreateTMP(
                "TitleText", panelRoot.transform, uiFont,
                "Nâng cấp công trình", 19f, Color.white,
                TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            RectTransform titleRt = titleText.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -14f);
            titleRt.sizeDelta = new Vector2(-32f, 32f);

            // Thông số so sánh (HP, Điểm trần)
            TMP_Text statsText = CreateTMP(
                "StatsCompareText", panelRoot.transform, uiFont,
                "HP: 300 -> 600", 15f, new Color(0.88f, 0.92f, 0.98f),
                TextAlignmentOptions.TopLeft, FontStyles.Normal);
            RectTransform statsRt = statsText.rectTransform;
            statsRt.anchorMin = new Vector2(0f, 1f);
            statsRt.anchorMax = new Vector2(1f, 1f);
            statsRt.pivot = new Vector2(0.5f, 1f);
            statsRt.anchoredPosition = new Vector2(0f, -54f);
            statsRt.sizeDelta = new Vector2(-32f, 52f);

            // Khung danh sách nguyên liệu
            GameObject matBox = CreateUIObject("MaterialsBox", panelRoot.transform);
            SetStretchOffsets(matBox.GetComponent<RectTransform>(), 16f, 16f, 112f, 70f);
            Image matBg = matBox.AddComponent<Image>();
            matBg.color = new Color(0.06f, 0.07f, 0.1f, 0.85f);
            matBg.raycastTarget = false;

            TMP_Text materialsText = CreateTMP(
                "MaterialsText", matBox.transform, uiFont,
                "Nguyên liệu: Miễn phí", 15f, Color.white,
                TextAlignmentOptions.TopLeft, FontStyles.Normal);
            SetStretchOffsets(materialsText.rectTransform, 12f, 12f, 10f, 10f);

            // Hàng 2 nút Nâng cấp & Đóng
            GameObject btnRow = CreateUIObject("ButtonsRow", panelRoot.transform);
            RectTransform btnRowRt = btnRow.GetComponent<RectTransform>();
            btnRowRt.anchorMin = new Vector2(0f, 0f);
            btnRowRt.anchorMax = new Vector2(1f, 0f);
            btnRowRt.pivot = new Vector2(0.5f, 0f);
            btnRowRt.anchoredPosition = new Vector2(0f, 14f);
            btnRowRt.sizeDelta = new Vector2(-32f, 42f);

            HorizontalLayoutGroup btnLayout = btnRow.AddComponent<HorizontalLayoutGroup>();
            btnLayout.spacing = 12f;
            btnLayout.childControlWidth = true;
            btnLayout.childControlHeight = true;
            btnLayout.childForceExpandWidth = true;
            btnLayout.childForceExpandHeight = true;

            Button upgradeBtn = CreateButton("UpgradeButton", btnRow.transform, uiFont, "Nâng cấp", 16f, ConfirmGreenColor, Color.white, out TMP_Text upgradeBtnLabel);
            Button closeBtn = CreateButton("CloseButton", btnRow.transform, uiFont, "Đóng", 16f, CloseRedColor, Color.white, out _);

            // Ẩn mặc định trong Edit Mode cho gọn Scene
            panelRoot.SetActive(false);

            // Gắn & nối dây UpgradePanelView trên Canvas (chuẩn kỷ luật dự án)
            UpgradePanelView view = canvas.GetComponent<UpgradePanelView>();
            if (view == null)
                view = Undo.AddComponent<UpgradePanelView>(canvas.gameObject);

            SerializedObject viewSO = new SerializedObject(view);
            viewSO.FindProperty("_panelRoot").objectReferenceValue = panelRoot;
            viewSO.FindProperty("_titleText").objectReferenceValue = titleText;
            viewSO.FindProperty("_statsCompareText").objectReferenceValue = statsText;
            viewSO.FindProperty("_materialsText").objectReferenceValue = materialsText;
            viewSO.FindProperty("_upgradeButton").objectReferenceValue = upgradeBtn;
            viewSO.FindProperty("_upgradeButtonLabel").objectReferenceValue = upgradeBtnLabel;
            viewSO.FindProperty("_closeButton").objectReferenceValue = closeBtn;
            viewSO.ApplyModifiedPropertiesWithoutUndo();

            return view;
        }

        // ==================== 5. NỐI DÂY CÁC PRESENTER TRÊN CANVAS ====================

        private static void WireGameplayHudPresenter(
            Canvas canvas, SurvivalHudView survivalView,
            WorldStatusHudView worldStatusView, DefenseCapView defenseCapView)
        {
            GameplayHudPresenter presenter = canvas.GetComponent<GameplayHudPresenter>();
            if (presenter == null)
                presenter = Undo.AddComponent<GameplayHudPresenter>(canvas.gameObject);

            SerializedObject so = new SerializedObject(presenter);
            so.FindProperty("_survivalView").objectReferenceValue = survivalView;
            so.FindProperty("_worldStatusView").objectReferenceValue = worldStatusView;
            so.FindProperty("_defenseCapView").objectReferenceValue = defenseCapView;
            so.FindProperty("_playerSurvival").objectReferenceValue = Object.FindFirstObjectByType<PlayerSurvivalController>();
            so.FindProperty("_timeManager").objectReferenceValue = Object.FindFirstObjectByType<TimeManager>();
            so.FindProperty("_weatherManager").objectReferenceValue = Object.FindFirstObjectByType<WeatherManager>();
            so.FindProperty("_defenseCapManager").objectReferenceValue = Object.FindFirstObjectByType<DefenseCapManager>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireHotbarPresenter(Canvas canvas, HotbarView hotbarView)
        {
            HotbarPresenter presenter = canvas.GetComponent<HotbarPresenter>();
            if (presenter == null)
                presenter = Undo.AddComponent<HotbarPresenter>(canvas.gameObject);

            SerializedObject so = new SerializedObject(presenter);
            so.FindProperty("_view").objectReferenceValue = hotbarView;
            so.FindProperty("_playerInventory").objectReferenceValue = Object.FindFirstObjectByType<PlayerInventoryController>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireBuildingUpgradePresenter(Canvas canvas, UpgradePanelView upgradeView)
        {
            BuildingUpgradePresenter presenter = canvas.GetComponent<BuildingUpgradePresenter>();
            if (presenter == null)
                presenter = Undo.AddComponent<BuildingUpgradePresenter>(canvas.gameObject);

            SerializedObject so = new SerializedObject(presenter);
            so.FindProperty("_view").objectReferenceValue = upgradeView;
            so.FindProperty("_targetSelector").objectReferenceValue = Object.FindFirstObjectByType<PlayerTargetSelector>();
            so.FindProperty("_playerInventory").objectReferenceValue = Object.FindFirstObjectByType<PlayerInventoryController>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ==================== HÀM TIỆN ÍCH SINH SPRITE & UI ====================

        private static Sprite GetOrCreateWhiteSquareSprite()
        {
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSquarePath);
            if (existing != null) return existing;

            EnsureFolderExists(UiArtFolder);

            Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[16 * 16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();

            File.WriteAllBytes(WhiteSquarePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(WhiteSquarePath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(WhiteSquarePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSquarePath);
        }

        private static Sprite GetOrCreateSlotBorderSprite()
        {
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(SlotBorderPath);
            if (existing != null) return existing;

            EnsureFolderExists(UiArtFolder);

            const int size = 32;
            const int border = 3;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isEdge = x < border || x >= size - border || y < border || y >= size - border;
                    tex.SetPixel(x, y, isEdge ? Color.white : Color.clear);
                }
            }
            tex.Apply();

            File.WriteAllBytes(SlotBorderPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(SlotBorderPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(SlotBorderPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = new Vector4(border + 1, border + 1, border + 1, border + 1);
                importer.filterMode = FilterMode.Point;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(SlotBorderPath);
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            if (!Directory.Exists(assetFolderPath))
            {
                Directory.CreateDirectory(assetFolderPath);
                AssetDatabase.Refresh();
            }
        }

        private static void DestroyChildIfExists(Transform parent, string childName)
        {
            Transform existing = parent.Find(childName);
            if (existing != null)
                Undo.DestroyObjectImmediate(existing.gameObject);
        }

        private static TMP_FontAsset FindPreferredFont(Canvas canvas)
        {
            TMP_Text[] existingTexts = canvas.GetComponentsInChildren<TMP_Text>(true);
            TMP_FontAsset fallback = null;

            foreach (TMP_Text t in existingTexts)
            {
                if (t == null || t.font == null) continue;
                if (fallback == null) fallback = t.font;
                if (!t.font.name.Contains("LiberationSans"))
                    return t.font;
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
            string label, float fontSize, Color bgColor, Color textColor,
            out TMP_Text labelComponent)
        {
            GameObject go = CreateUIObject(name, parent);
            Image img = go.AddComponent<Image>();
            img.color = bgColor;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            labelComponent = CreateTMP(
                "Label", go.transform, font,
                label, fontSize, textColor,
                TextAlignmentOptions.Center, FontStyles.Bold);
            SetStretchOffsets(labelComponent.rectTransform, 6f, 6f, 2f, 2f);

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