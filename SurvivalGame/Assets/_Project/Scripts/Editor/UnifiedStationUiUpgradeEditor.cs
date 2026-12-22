using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.UI;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click nâng cấp trọn bộ Hệ UI 2 Tầng dùng chung trên 02_Gameplay.unity
    /// theo đúng bộ ảnh mẫu (Ba lô + Worktable 2x6 phân trang + Factory + Purifier 2 bình Drag-Here).
    /// 100% kích thước & tọa độ số nguyên chẵn trên CanvasScaler 1920x1080.
    /// </summary>
    public static class UnifiedStationUiUpgradeEditor
    {
        private const string GameplayScenePath = "Assets/_Project/Scenes/02_Gameplay.unity";
        private const string UiArtFolder = "Assets/_Project/Art/UI/MineStyle";

        private static readonly Color ParchmentRecess = new Color(0.89f, 0.79f, 0.63f, 1f);
        private static readonly Color ParchmentSlot = new Color(0.84f, 0.71f, 0.52f, 1f);
        private static readonly Color DarkInk = new Color(0.24f, 0.16f, 0.10f, 1f);
        private static readonly Color GoldBtn = new Color(0.99f, 0.78f, 0.12f, 1f);
        private static readonly Color OrangeArrow = new Color(0.96f, 0.56f, 0.34f, 1f);
        private static readonly Color GreenBtn = new Color(0.56f, 0.84f, 0.22f, 1f);
        private static readonly Color RedBtn = new Color(0.92f, 0.38f, 0.42f, 1f);
        private static readonly Color YellowRibbon = new Color(0.98f, 0.76f, 0.22f, 1f);
        private static readonly Color WaterBlue = new Color(0.24f, 0.74f, 0.96f, 1f);
        private static readonly Color BottleSilhouette = new Color(0.62f, 0.56f, 0.46f, 1f);
        private static readonly Color LimeSelect = new Color(0.76f, 0.98f, 0.14f, 1f);

        [MenuItem("SurvivalGame/UI MineStyle Setup/Nâng cấp UI 2 Tầng (Ba lô chung + Trạm 2x6 + Purifier 2 Bình)")]
        public static void RebuildUnifiedStationPanels()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (!File.Exists(GameplayScenePath))
            {
                Debug.LogWarning($"[UnifiedUI] Không tìm thấy {GameplayScenePath}!");
                return;
            }

            EnsureFolder(UiArtFolder);

            Sprite sprRounded = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/UI_RoundedBox.png");
            Sprite sprParchment = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/UI_Parchment.png");
            Sprite sprCircle = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/UI_CircleSolid.png");
            Sprite sprCorner = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/UI_CornerBracket.png");
            Sprite sprTrash = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/Icon_Trash.png");
            Sprite sprArmor = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/Icon_Armor.png");
            Sprite sprShoes = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/Icon_Shoes.png");
            Sprite sprGear = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/Icon_Gear.png");
            Sprite sprDroplet = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/Icon_Thirst.png");

            Sprite sprRibbon = CreateRibbonBannerSprite(UiArtFolder + "/UI_RibbonBanner.png");
            Sprite sprArrowLeft = CreateTriangleSprite(UiArtFolder + "/UI_ArrowLeft.png", pointRight: false);
            Sprite sprArrowRight = CreateTriangleSprite(UiArtFolder + "/UI_ArrowRight.png", pointRight: true);
            Sprite sprJug = CreateWaterJugSprite(UiArtFolder + "/UI_WaterJug.png");

            string prevScene = SceneManager.GetActiveScene().path;
            Scene gameplay = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogWarning("[UnifiedUI] Không tìm thấy GameplayCanvas trong 02_Gameplay!");
                return;
            }

            TMP_FontAsset font = FindProjectVietnameseFont();

            // Xóa 3 khung Panel cũ (giữ nguyên HUD, Hotbar, UpgradePanel, PausePanel, GameOverPanel)
            DestroyChildIfExists(canvas.transform, "BackpackPanel");
            DestroyChildIfExists(canvas.transform, "CraftingPanel");
            DestroyChildIfExists(canvas.transform, "WaterPurifierPanel");

            // 1. Dựng BackpackPanel (Tầng dưới SharedBagBox dùng chung + Tầng trên PersonalTopRow)
            BackpackPanelView bagView = BuildUnifiedBackpackPanel(
                canvas, font, sprParchment, sprRounded, sprCorner, sprTrash, sprArmor, sprShoes);

            // 2. Dựng CraftingPanel (Khung 2x6 phân trang phong cách Worktable / Factory)
            CraftingPanelView craftView = BuildPaginatedStationPanel(
                canvas, font, sprParchment, sprRounded, sprCircle, sprCorner, sprRibbon, sprGear, sprArrowLeft, sprArrowRight);

            // 3. Dựng WaterPurifierPanel (Khung 2 bình Drag Here & 0/10 + 2 ô Chai/Xô)
            WaterPurifierPanelView purifierView = BuildTwoBottlePurifierPanel(
                canvas, font, sprParchment, sprRounded, sprCircle, sprCorner, sprRibbon, sprDroplet, sprJug);

            // 4. Đảm bảo PausePanel & GameOverPanel luôn nằm trên cùng Canvas
            BringChildToFront(canvas.transform, "UpgradePanel");
            BringChildToFront(canvas.transform, "PausePanel");
            BringChildToFront(canvas.transform, "GameOverPanel");

            // 5. Nối lại 4 Presenter trên GameplayCanvas
            WirePresenters(canvas, bagView, craftView, purifierView);

            EditorUtility.SetDirty(canvas.gameObject);
            EditorSceneManager.SaveScene(gameplay, GameplayScenePath);

            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene) && prevScene != GameplayScenePath)
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[UnifiedUI] Hoàn tất! Đã dựng trọn bộ Hệ UI 2 Tầng (Ba lô dùng chung + Trạm 2x6 phân trang + Purifier 2 bình D-19)!");
        }

        // ==================== 1. BACKPACK 2 TẦNG DÙNG CHUNG ====================

        private static BackpackPanelView BuildUnifiedBackpackPanel(
            Canvas canvas, TMP_FontAsset font, Sprite sprParchment, Sprite sprRounded, Sprite sprCorner,
            Sprite sprTrash, Sprite sprArmor, Sprite sprShoes)
        {
            GameObject root = CreateUI("BackpackPanel", canvas.transform);
            SetStretch(root.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);

            // --- Tầng trên cá nhân: EquipBox (188x152) + HandcraftBox (536x152) tại y = +16 ---
            GameObject topRow = CreateUI("PersonalTopRow", root.transform);
            SetCenter(topRow.GetComponent<RectTransform>(), new Vector2(736f, 152f), new Vector2(0f, 16f));

            GameObject equipBox = CreateParchmentBox("EquipBox", topRow.transform, sprParchment, new Vector2(188f, 152f));
            SetAnchor(equipBox.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(188f, 152f), Vector2.zero);

            TMP_Text eqTitle = CreateTMP("Title", equipBox.transform, font, "TRANG BỊ", 14f, DarkInk, TextAlignmentOptions.Center, FontStyles.Bold);
            SetTopStretch(eqTitle.rectTransform, 8f, 8f, -10f, 22f);

            HotbarSlotView armorSlot = CreateInteractiveEquipSlot(equipBox.transform, "ArmorSlot", new Vector2(-40f, -12f), sprRounded, sprCorner, sprArmor, font, out Image armorPh);
            HotbarSlotView shoesSlot = CreateInteractiveEquipSlot(equipBox.transform, "ShoesSlot", new Vector2(40f, -12f), sprRounded, sprCorner, sprShoes, font, out Image shoesPh);

            GameObject craftBox = CreateParchmentBox("HandcraftBox", topRow.transform, sprParchment, new Vector2(536f, 152f));
            SetAnchor(craftBox.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(536f, 152f), Vector2.zero);

            GameObject hcRow = CreateUI("RecipeIconsRow", craftBox.transform);
            SetAnchor(hcRow.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(504f, 68f), new Vector2(16f, -14f));
            HorizontalLayoutGroup hl = hcRow.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 10f;
            hl.childControlWidth = false;
            hl.childControlHeight = false;

            HotbarSlotView[] hcSlots = new HotbarSlotView[6];
            for (int i = 0; i < 6; i++)
                hcSlots[i] = CreateSlot(hcRow.transform, $"Tier0_{i + 1}", sprRounded, sprCorner, font, ParchmentSlot, 64f);

            TMP_Text hcInfo = CreateTMP("RecipeInfoText", craftBox.transform, font, "Chọn vật phẩm để chế tạo", 14f, DarkInk, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            SetAnchor(hcInfo.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(380f, 44f), new Vector2(16f, 14f));

            Button hcOk = CreateTextButton("CraftOkButton", craftBox.transform, sprRounded, GreenBtn, font, "OK", 22f, Color.white);
            SetAnchor(hcOk.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(116f, 46f), new Vector2(-16f, 14f));

            // --- Tầng dưới dùng chung: SharedBagBox (736x284) tại y = -210 ---
            GameObject bagBox = CreateParchmentBox("SharedBagBox", root.transform, sprParchment, new Vector2(736f, 284f));
            SetCenter(bagBox.GetComponent<RectTransform>(), new Vector2(736f, 284f), new Vector2(0f, -210f));

            TMP_Text bagHeader = CreateTMP("SharedBagHeaderText", bagBox.transform, font, string.Empty, 16f, DarkInk, TextAlignmentOptions.Center, FontStyles.Bold);
            SetTopStretch(bagHeader.rectTransform, 16f, 16f, -6f, 24f);
            bagHeader.gameObject.SetActive(false);

            GameObject gridObj = CreateUI("SlotsGrid", bagBox.transform);
            SetAnchor(gridObj.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(604f, 226f), new Vector2(20f, -8f));
            GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(68f, 68f);
            grid.spacing = new Vector2(8f, 10f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 8;

            HotbarSlotView[] bagSlots = new HotbarSlotView[24];
            for (int i = 0; i < 24; i++)
                bagSlots[i] = CreateSlot(gridObj.transform, $"BagSlot_{i + 1}", sprRounded, sprCorner, font, ParchmentSlot, 68f);

            Button trashBtn = CreateIconButton("TrashButton", bagBox.transform, sprRounded, RedBtn, sprTrash, new Vector2(68f, 68f));
            SetAnchor(trashBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(68f, 68f), new Vector2(-20f, -8f));

            Button splitBtn = CreateTextButton("SplitHalfButton", bagBox.transform, sprRounded, GoldBtn, font, "1/2", 24f, Color.white);
            SetAnchor(splitBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(68f, 68f), new Vector2(-20f, -86f));

            root.SetActive(false);

            BackpackPanelView view = GetOrAdd<BackpackPanelView>(canvas.gameObject);
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("_panelRoot").objectReferenceValue = root;
            so.FindProperty("_personalTopRoot").objectReferenceValue = topRow;
            so.FindProperty("_sharedBagRoot").objectReferenceValue = bagBox;
            so.FindProperty("_sharedBagHeaderText").objectReferenceValue = bagHeader;
            so.FindProperty("_armorSlot").objectReferenceValue = armorSlot;
            so.FindProperty("_shoesSlot").objectReferenceValue = shoesSlot;
            so.FindProperty("_armorPlaceholderIcon").objectReferenceValue = armorPh;
            so.FindProperty("_shoesPlaceholderIcon").objectReferenceValue = shoesPh;
            AssignArray(so.FindProperty("_handcraftSlots"), hcSlots);
            so.FindProperty("_selectedRecipeInfoText").objectReferenceValue = hcInfo;
            so.FindProperty("_craftOkButton").objectReferenceValue = hcOk;
            so.FindProperty("_craftOkButtonBg").objectReferenceValue = hcOk.GetComponent<Image>();
            AssignArray(so.FindProperty("_bagSlots"), bagSlots);
            so.FindProperty("_trashButton").objectReferenceValue = trashBtn;
            so.FindProperty("_splitHalfButton").objectReferenceValue = splitBtn;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ==================== 2. TRẠM CHẾ TẠO 2x6 PHÂN TRANG (ẢNH WORKTABLE & FACTORY) ====================

        private static CraftingPanelView BuildPaginatedStationPanel(
            Canvas canvas, TMP_FontAsset font, Sprite sprParchment, Sprite sprRounded, Sprite sprCircle,
            Sprite sprCorner, Sprite sprRibbon, Sprite sprGear, Sprite sprArrowL, Sprite sprArrowR)
        {
            GameObject panel = CreateParchmentBox("CraftingPanel", canvas.transform, sprParchment, new Vector2(768f, 256f));
            SetCenter(panel.GetComponent<RectTransform>(), new Vector2(768f, 256f), new Vector2(0f, 68f));

            // Ruy-băng nhô nhẹ mép trên trái (68x104)
            Image ribbonBg = CreateImage("RibbonBanner", panel.transform, sprRibbon, RedBtn);
            SetAnchor(ribbonBg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(68f, 104f), new Vector2(-12f, 8f));
            Image ribbonIcon = CreateImage("RibbonIcon", ribbonBg.transform, sprGear, new Color(1f, 0.94f, 0.62f, 1f));
            SetCenter(ribbonIcon.rectTransform, new Vector2(40f, 40f), new Vector2(0f, 6f));

            // Số trang góc trên trái + Dải thông tin nguyên liệu mảnh ở hàng trên cùng
            TMP_Text pageText = CreateTMP("PageNumberText", panel.transform, font, "1", 20f, DarkInk, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            SetAnchor(pageText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, 28f), new Vector2(66f, -14f));

            TMP_Text infoText = CreateTMP("SelectedInfoText", panel.transform, font, "Chọn 1 món để xem nguyên liệu", 15f, DarkInk, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            SetAnchor(infoText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(600f, 28f), new Vector2(104f, -14f));

            // Nút đóng tròn đỏ X đè góc trên phải (48x48)
            Button closeBtn = CreateCircleButton("CloseButton", panel.transform, sprCircle, RedBtn, font, "X", 48f);
            SetAnchor(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(48f, 48f), new Vector2(12f, 12f));

            // Lưới 2x6 (12 ô 68x68, spacing 10x10 -> 458x146)
            GameObject gridObj = CreateUI("StationRecipesGrid", panel.transform);
            SetCenter(gridObj.GetComponent<RectTransform>(), new Vector2(458f, 146f), new Vector2(-28f, -18f));
            GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(68f, 68f);
            grid.spacing = new Vector2(10f, 10f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 6;

            HotbarSlotView[] slots = new HotbarSlotView[CraftingPanelView.SlotsPerPage];
            for (int i = 0; i < slots.Length; i++)
                slots[i] = CreateSlot(gridObj.transform, $"StationSlot_{i + 1}", sprRounded, sprCorner, font, ParchmentSlot, 68f);

            // Mũi tên trái ◀ (52x56) & phải ▶ (52x56)
            Button prevBtn = CreatePureSpriteButton("PrevPageButton", panel.transform, sprArrowL, OrangeArrow, new Vector2(52f, 56f));
            SetAnchor(prevBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(52f, 56f), new Vector2(36f, 28f));

            Button nextBtn = CreatePureSpriteButton("NextPageButton", panel.transform, sprArrowR, OrangeArrow, new Vector2(52f, 56f));
            SetAnchor(nextBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(52f, 56f), new Vector2(-46f, 28f));

            // Nút OK vuông bên phải (92x74) nằm trên mũi tên ▶
            Button okBtn = CreateTextButton("OkButton", panel.transform, sprRounded, GreenBtn, font, "OK", 28f, Color.white);
            SetAnchor(okBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(92f, 74f), new Vector2(-24f, -68f));

            panel.SetActive(false);

            CraftingPanelView view = GetOrAdd<CraftingPanelView>(canvas.gameObject);
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("_panelRoot").objectReferenceValue = panel;
            so.FindProperty("_ribbonBgImage").objectReferenceValue = ribbonBg;
            so.FindProperty("_ribbonIconImage").objectReferenceValue = ribbonIcon;
            so.FindProperty("_pageNumberText").objectReferenceValue = pageText;
            so.FindProperty("_selectedInfoText").objectReferenceValue = infoText;
            so.FindProperty("_closeButton").objectReferenceValue = closeBtn;
            AssignArray(so.FindProperty("_gridSlots"), slots);
            so.FindProperty("_prevPageButton").objectReferenceValue = prevBtn;
            so.FindProperty("_nextPageButton").objectReferenceValue = nextBtn;
            so.FindProperty("_okButton").objectReferenceValue = okBtn;
            so.FindProperty("_okButtonBg").objectReferenceValue = okBtn.GetComponent<Image>();
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ==================== 3. MÁY LỌC NƯỚC 2 BÌNH D-19 (ẢNH PURIFIER) ====================

        private static WaterPurifierPanelView BuildTwoBottlePurifierPanel(
            Canvas canvas, TMP_FontAsset font, Sprite sprParchment, Sprite sprRounded, Sprite sprCircle,
            Sprite sprCorner, Sprite sprRibbon, Sprite sprDroplet, Sprite sprJug)
        {
            GameObject panel = CreateParchmentBox("WaterPurifierPanel", canvas.transform, sprParchment, new Vector2(736f, 256f));
            SetCenter(panel.GetComponent<RectTransform>(), new Vector2(736f, 256f), new Vector2(0f, 68f));

            // Ruy-băng vàng cam (ống nước + giọt xanh)
            Image ribbonBg = CreateImage("RibbonBanner", panel.transform, sprRibbon, YellowRibbon);
            SetAnchor(ribbonBg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(68f, 104f), new Vector2(-12f, 8f));
            Image ribbonIcon = CreateImage("RibbonIcon", ribbonBg.transform, sprDroplet, WaterBlue);
            SetCenter(ribbonIcon.rectTransform, new Vector2(36f, 36f), new Vector2(0f, 6f));

            // Nút đóng tròn đỏ X
            Button closeBtn = CreateCircleButton("CloseButton", panel.transform, sprCircle, RedBtn, font, "X", 48f);
            SetAnchor(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(48f, 48f), new Vector2(12f, 12f));

            // Khung lõm bên trái chứa 2 bình lọc nước (364x220)
            GameObject recess = CreateUI("TanksRecess", panel.transform);
            SetAnchor(recess.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(364f, 220f), new Vector2(68f, 0f));
            Image recImg = recess.AddComponent<Image>();
            recImg.sprite = sprRounded;
            recImg.type = Image.Type.Sliced;
            recImg.color = ParchmentRecess;

            // Bình trái: Drag Here (144x196) — nhận Kéo-Thả & Click đổ nhanh
            GameObject leftTank = CreateUI("RawWaterDragTank", recess.transform);
            SetAnchor(leftTank.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(144f, 196f), new Vector2(22f, 0f));
            Image leftImg = leftTank.AddComponent<Image>();
            leftImg.sprite = sprJug;
            leftImg.color = BottleSilhouette;
            Button dragHereBtn = leftTank.AddComponent<Button>();
            dragHereBtn.targetGraphic = leftImg;

            TMP_Text dragLbl = CreateTMP("DragHereText", leftTank.transform, font, "Drag\nHere", 22f, DarkInk, TextAlignmentOptions.Center, FontStyles.Bold);
            SetStretch(dragLbl.rectTransform, 10f, 10f, 20f, 10f);

            TMP_Text rawCount = CreateTMP("RawWaterCountText", recess.transform, font, "0", 24f, DarkInk, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            SetAnchor(rawCount.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(68f, 32f), new Vector2(14f, -10f));

            // Bình phải: Clean Water 0/10 (164x196)
            GameObject rightTank = CreateUI("CleanWaterTank", recess.transform);
            SetAnchor(rightTank.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(164f, 196f), new Vector2(-18f, 0f));
            Image rightBg = rightTank.AddComponent<Image>();
            rightBg.sprite = sprJug;
            rightBg.color = BottleSilhouette;
            rightBg.raycastTarget = false;

            Image cleanFill = CreateImage("CleanWaterFill", rightTank.transform, sprJug, WaterBlue);
            SetStretch(cleanFill.rectTransform, 6f, 6f, 8f, 6f);
            cleanFill.type = Image.Type.Filled;
            cleanFill.fillMethod = Image.FillMethod.Vertical;
            cleanFill.fillOrigin = (int)Image.OriginVertical.Bottom;
            cleanFill.fillAmount = 0f;

            TMP_Text cleanCount = CreateTMP("CleanWaterCountText", rightTank.transform, font, "0/10", 24f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetStretch(cleanCount.rectTransform, 8f, 8f, 18f, 8f);

            // Cột phải: 2 ô Chọn Chai (1 đv) / Xô (2 đv) + Trạng thái + Nút OK
            GameObject optRow = CreateUI("ContainerOptionsRow", panel.transform);
            SetAnchor(optRow.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(176f, 76f), new Vector2(-62f, -44f));
            HorizontalLayoutGroup ol = optRow.AddComponent<HorizontalLayoutGroup>();
            ol.spacing = 24f;
            ol.childAlignment = TextAnchor.MiddleCenter;
            ol.childControlWidth = false;
            ol.childControlHeight = false;

            HotbarSlotView bottleSlot = CreateSlot(optRow.transform, "BottleOptionSlot", sprRounded, sprCorner, font, ParchmentSlot, 76f);
            HotbarSlotView bucketSlot = CreateSlot(optRow.transform, "BucketOptionSlot", sprRounded, sprCorner, font, ParchmentSlot, 76f);

            TMP_Text hintText = CreateTMP("HintStatusText", panel.transform, font, "Kéo Chai/Xô nước bẩn thả vào bình trái", 13f, DarkInk, TextAlignmentOptions.Center, FontStyles.Normal);
            SetAnchor(hintText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(260f, 36f), new Vector2(-20f, -14f));

            Button okBtn = CreateTextButton("OkButton", panel.transform, sprRounded, GreenBtn, font, "OK", 28f, Color.white);
            SetAnchor(okBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(132f, 60f), new Vector2(-84f, 24f));

            panel.SetActive(false);

            WaterPurifierPanelView view = GetOrAdd<WaterPurifierPanelView>(canvas.gameObject);
            SerializedObject so = new SerializedObject(view);
            so.FindProperty("_panelRoot").objectReferenceValue = panel;
            so.FindProperty("_closeButton").objectReferenceValue = closeBtn;
            so.FindProperty("_dragHereBottleButton").objectReferenceValue = dragHereBtn;
            so.FindProperty("_rawWaterCountText").objectReferenceValue = rawCount;
            so.FindProperty("_cleanWaterFillImage").objectReferenceValue = cleanFill;
            so.FindProperty("_cleanWaterCountText").objectReferenceValue = cleanCount;
            so.FindProperty("_bottleOptionSlot").objectReferenceValue = bottleSlot;
            so.FindProperty("_bucketOptionSlot").objectReferenceValue = bucketSlot;
            so.FindProperty("_hintStatusText").objectReferenceValue = hintText;
            so.FindProperty("_okButton").objectReferenceValue = okBtn;
            so.FindProperty("_okButtonBg").objectReferenceValue = okBtn.GetComponent<Image>();
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static void WirePresenters(Canvas canvas, BackpackPanelView bagView, CraftingPanelView craftView, WaterPurifierPanelView purView)
        {
            PlayerInventoryController inv = Object.FindFirstObjectByType<PlayerInventoryController>();
            PlayerCraftingController craft = Object.FindFirstObjectByType<PlayerCraftingController>();
            PlayerTargetSelector sel = Object.FindFirstObjectByType<PlayerTargetSelector>();

            BackpackPresenter bagPres = GetOrAdd<BackpackPresenter>(canvas.gameObject);
            SerializedObject bSO = new SerializedObject(bagPres);
            bSO.FindProperty("_view").objectReferenceValue = bagView;
            bSO.FindProperty("_playerInventory").objectReferenceValue = inv;
            bSO.FindProperty("_playerCrafting").objectReferenceValue = craft;
            bSO.ApplyModifiedPropertiesWithoutUndo();

            CraftingPresenter craftPres = GetOrAdd<CraftingPresenter>(canvas.gameObject);
            SerializedObject cSO = new SerializedObject(craftPres);
            cSO.FindProperty("_view").objectReferenceValue = craftView;
            cSO.FindProperty("_backpackPresenter").objectReferenceValue = bagPres;
            cSO.FindProperty("_playerCrafting").objectReferenceValue = craft;
            cSO.FindProperty("_playerInventory").objectReferenceValue = inv;
            cSO.FindProperty("_targetSelector").objectReferenceValue = sel;
            cSO.ApplyModifiedPropertiesWithoutUndo();

            WaterPurifierPresenter purPres = GetOrAdd<WaterPurifierPresenter>(canvas.gameObject);
            SerializedObject pSO = new SerializedObject(purPres);
            pSO.FindProperty("_view").objectReferenceValue = purView;
            pSO.FindProperty("_backpackPresenter").objectReferenceValue = bagPres;
            pSO.FindProperty("_targetSelector").objectReferenceValue = sel;
            pSO.FindProperty("_playerInventory").objectReferenceValue = inv;
            pSO.ApplyModifiedPropertiesWithoutUndo();

            if (canvas.TryGetComponent(out PausePresenter pausePres))
            {
                SerializedObject ppSO = new SerializedObject(pausePres);
                ppSO.FindProperty("_backpackView").objectReferenceValue = bagView;
                ppSO.FindProperty("_craftingView").objectReferenceValue = craftView;
                ppSO.FindProperty("_purifierView").objectReferenceValue = purView;
                ppSO.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // ==================== TIỆN ÍCH UI & SPRITE ====================

        private static HotbarSlotView CreateInteractiveEquipSlot(
            Transform parent, string name, Vector2 centerOffset, Sprite bgSpr, Sprite cornerSpr, Sprite placeholderSpr,
            TMP_FontAsset font, out Image placeholder)
        {
            HotbarSlotView slot = CreateSlot(parent, name, bgSpr, cornerSpr, font, ParchmentSlot, 68f);
            SetCenter(slot.GetComponent<RectTransform>(), new Vector2(68f, 68f), centerOffset);

            placeholder = CreateImage("PlaceholderIcon", slot.transform, placeholderSpr, new Color(0.55f, 0.44f, 0.30f, 0.65f));
            SetCenter(placeholder.rectTransform, new Vector2(44f, 44f), Vector2.zero);
            placeholder.transform.SetSiblingIndex(0);
            return slot;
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
            SetStretch(icon.rectTransform, 10f, 10f, 10f, 10f);
            icon.preserveAspect = true;
            icon.enabled = false;

            TMP_Text fallback = CreateTMP("FallbackName", go.transform, font, string.Empty, 11f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            fallback.textWrappingMode = TextWrappingModes.Normal;
            SetStretch(fallback.rectTransform, 4f, 4f, 10f, 10f);
            fallback.enabled = false;

            TMP_Text qty = CreateTMP("QuantityText", go.transform, font, string.Empty, 13f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            SetStretch(qty.rectTransform, 5f, 4f, 3f, 4f);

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

        private static Sprite CreateRibbonBannerSprite(string path)
        {
            const int w = 64, h = 96;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1);
                    float notchY = (1f - Mathf.Abs(u - 0.5f) * 2f) * 20f;
                    tex.SetPixel(x, y, y >= notchY ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            return SaveUiSprite(tex, path);
        }

        private static Sprite CreateTriangleSprite(string path, bool pointRight)
        {
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float u = pointRight ? (x / (float)s) : (1f - x / (float)s);
                    float dv = Mathf.Abs((y / (float)s) - 0.5f);
                    bool inside = u >= 0.14f && u <= 0.88f && dv <= (0.88f - u) * 0.62f;
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            return SaveUiSprite(tex, path);
        }

        private static Sprite CreateWaterJugSprite(string path)
        {
            const int w = 96, h = 128;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float v = y / (float)h;
                    bool body = v >= 0.06f && v <= 0.80f && Mathf.Abs(u - 0.5f) <= 0.40f;
                    bool shoulder = v > 0.80f && v <= 0.88f && Mathf.Abs(u - 0.5f) <= Mathf.Lerp(0.40f, 0.14f, (v - 0.80f) / 0.08f);
                    bool neck = v > 0.88f && v <= 0.96f && Mathf.Abs(u - 0.5f) <= 0.14f;
                    tex.SetPixel(x, y, (body || shoulder || neck) ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            return SaveUiSprite(tex, path);
        }

        private static Sprite SaveUiSprite(Texture2D tex, string path)
        {
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.filterMode = FilterMode.Bilinear;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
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

        private static Button CreateTextButton(string name, Transform parent, Sprite bgSpr, Color bgColor, TMP_FontAsset font, string label, float fontSize, Color textColor)
        {
            GameObject go = CreateUI(name, parent);
            Image img = go.AddComponent<Image>();
            img.sprite = bgSpr;
            img.type = Image.Type.Sliced;
            img.color = bgColor;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            TMP_Text t = CreateTMP("Label", go.transform, font, label, fontSize, textColor, TextAlignmentOptions.Center, FontStyles.Bold);
            SetStretch(t.rectTransform, 4f, 4f, 2f, 2f);
            return btn;
        }

        private static Button CreateIconButton(string name, Transform parent, Sprite bgSpr, Color bgColor, Sprite iconSpr, Vector2 size)
        {
            GameObject go = CreateUI(name, parent);
            go.GetComponent<RectTransform>().sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = bgSpr;
            img.type = Image.Type.Sliced;
            img.color = bgColor;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            if (iconSpr != null)
            {
                Image ic = CreateImage("Icon", go.transform, iconSpr, Color.white);
                SetCenter(ic.rectTransform, new Vector2(40f, 40f), Vector2.zero);
            }
            return btn;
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

        private static Button CreatePureSpriteButton(string name, Transform parent, Sprite spr, Color color, Vector2 size)
        {
            GameObject go = CreateUI(name, parent);
            go.GetComponent<RectTransform>().sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = spr;
            img.color = color;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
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

        private static void DestroyChildIfExists(Transform parent, string name)
        {
            Transform tr = parent.Find(name);
            if (tr != null) Object.DestroyImmediate(tr.gameObject);
        }

        private static void BringChildToFront(Transform parent, string name)
        {
            Transform tr = parent.Find(name);
            if (tr != null) tr.SetAsLastSibling();
        }

        private static void AssignArray(SerializedProperty prop, Object[] objs)
        {
            prop.arraySize = objs.Length;
            for (int i = 0; i < objs.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = objs[i];
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            if (!go.TryGetComponent(out T c)) c = go.AddComponent<T>();
            return c;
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
        private static void SetTopStretch(RectTransform rt, float l, float r, float y, float h) { rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 1f); rt.anchoredPosition = new Vector2((l - r) * 0.5f, y); rt.sizeDelta = new Vector2(-(l + r), h); }
        private static void SetStretch(RectTransform rt, float l, float r, float t, float b) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t); }
        private static void EnsureFolder(string p) { if (!Directory.Exists(p)) { Directory.CreateDirectory(p); AssetDatabase.Refresh(); } }
    }
}