using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Gameplay.Survival;
using SurvivalGame.Systems.Audio;
using SurvivalGame.Systems.Defense;
using SurvivalGame.Systems.SceneFlow;
using SurvivalGame.Systems.Time;
using SurvivalGame.Systems.Weather;
using SurvivalGame.UI;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click hợp nhất toàn bộ UI theo đúng phong cách 4 ảnh tham khảo:
    /// - Tự sinh bộ Sprite 2D sắc nét (Bán nguyệt HP, Vòng tròn chỉ số, Giấy da Parchment, Viên thuốc, Khung 4 góc xanh, Bộ Icon).
    /// - Dựng lại đồng bộ 00_Bootstrap, 01_MainMenu (Ảnh 1) và toàn bộ UI trong 02_Gameplay (Ảnh 2, 3, 4).
    /// - 100% kích thước & tọa độ số nguyên chẵn trên CanvasScaler 1920x1080.
    /// - Tự dọn Missing Scripts cũ (nếu vừa xóa PetRosterPresenter) và cập nhật hygieneChange (+) cho đồ ăn/uống.
    /// </summary>
    public static class MineStyleUiBuilderEditor
    {
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string BootstrapPath = ScenesFolder + "/00_Bootstrap.unity";
        private const string MainMenuPath = ScenesFolder + "/01_MainMenu.unity";
        private const string GameplayPath = ScenesFolder + "/02_Gameplay.unity";
        private const string UiArtFolder = "Assets/_Project/Art/UI/MineStyle";

        // Bảng màu chuẩn theo 4 ảnh tham khảo
        private static readonly Color ParchmentBg = new Color(0.96f, 0.90f, 0.77f, 1f);
        private static readonly Color ParchmentBorder = new Color(0.76f, 0.63f, 0.44f, 1f);
        private static readonly Color ParchmentRecess = new Color(0.89f, 0.79f, 0.63f, 1f);
        private static readonly Color ParchmentSlot = new Color(0.84f, 0.71f, 0.52f, 1f);
        private static readonly Color DarkInk = new Color(0.24f, 0.16f, 0.10f, 1f);

        private static readonly Color GoldBtn = new Color(0.99f, 0.78f, 0.12f, 1f);
        private static readonly Color GreenBtn = new Color(0.56f, 0.84f, 0.22f, 1f);
        private static readonly Color BlueBtn = new Color(0.32f, 0.66f, 0.94f, 1f);
        private static readonly Color RedBtn = new Color(0.88f, 0.30f, 0.32f, 1f);
        private static readonly Color DarkPill = new Color(0.10f, 0.12f, 0.10f, 0.74f);
        private static readonly Color HotbarSlotBg = new Color(0.26f, 0.34f, 0.18f, 0.62f);
        private static readonly Color LimeSelect = new Color(0.76f, 0.98f, 0.14f, 1f);
        private static readonly Color DimOverlay = new Color(0.03f, 0.04f, 0.05f, 0.64f);

        private struct UiSprites
        {
            public Sprite RoundedBox;
            public Sprite ParchmentPanel;
            public Sprite PillBar;
            public Sprite CircleSolid;
            public Sprite CircleRing;
            public Sprite SemiCircleBottom;
            public Sprite CornerBracket;
            public Sprite IconTemp;
            public Sprite IconHunger;
            public Sprite IconThirst;
            public Sprite IconHygiene;
            public Sprite IconBolt;
            public Sprite IconSpCoin;
            public Sprite IconBackpack;
            public Sprite IconPause;
            public Sprite IconPlay;
            public Sprite IconMusic;
            public Sprite IconSpeaker;
            public Sprite IconHome;
            public Sprite IconFloppy;
            public Sprite IconRestart;
            public Sprite IconTrash;
            public Sprite IconPet;
            public Sprite IconGear;
            public Sprite IconArmor;
            public Sprite IconShoes;
            public Sprite PreviewPlayer;
        }

        [MenuItem("SurvivalGame/UI MineStyle Setup/Dựng toàn bộ UI mới (Ảnh 1-4) cho cả 3 Scene")]
        public static void BuildCompleteMineStyleUI()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            string originalScenePath = SceneManager.GetActiveScene().path;
            EnsureFolder(ScenesFolder);
            EnsureFolder(UiArtFolder);

            // 1. Tạo trọn bộ Sprite UI sắc nét
            UiSprites sprites = GenerateAllUiSprites();

            // 2. Đồng bộ dữ liệu SO: đồ ăn/uống tăng Vệ sinh (+) vì thang Vệ sinh chạy 0 -> 150
            SyncConsumablesHygieneSign();

            // 3. Dựng 00_Bootstrap
            BuildBootstrapScene();

            // 4. Dựng 01_MainMenu (Ảnh 1)
            BuildMainMenuScene(sprites);

            // 5. Dựng toàn bộ UI 02_Gameplay (Ảnh 2, 3, 4)
            BuildGameplayUI(sprites);

            // 6. Đăng ký đủ 3 Scene trong Build Settings
            ConfigureBuildSettings();

            string returnPath = !string.IsNullOrEmpty(originalScenePath) && File.Exists(originalScenePath)
                ? originalScenePath
                : MainMenuPath;
            EditorSceneManager.OpenScene(returnPath, OpenSceneMode.Single);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MineStyle UI Builder] Hoàn tất! Đã dựng trọn bộ UI phong cách 4 ảnh cho cả 3 Scene (1920x1080 kích thước chẵn)!");
        }

        // ==================== ĐỒNG BỘ DATA VỆ SINH 0 -> 150 ====================

        private static void SyncConsumablesHygieneSign()
        {
            string[] guids = AssetDatabase.FindAssets("t:ItemDataSO");
            foreach (string guid in guids)
            {
                ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null && item.category == ItemCategory.Consumable && item.hygieneChange < 0f)
                {
                    item.hygieneChange = Mathf.Abs(item.hygieneChange); // +7.5 (+5%) khi ăn/uống
                    EditorUtility.SetDirty(item);
                }
            }
        }

        // ==================== 1. SCENE 00_BOOTSTRAP ====================

        private static void BuildBootstrapScene()
        {
            Scene scene = OpenOrCreateScene(BootstrapPath);
            if (Object.FindFirstObjectByType<BootstrapLoader>() == null)
            {
                GameObject go = new GameObject("BootstrapLoader");
                go.AddComponent<BootstrapLoader>();
            }
            EditorSceneManager.SaveScene(scene, BootstrapPath);
        }

        // ==================== 2. SCENE 01_MAINMENU (ẢNH 1) ====================

        private static void BuildMainMenuScene(UiSprites spr)
        {
            Scene scene = OpenOrCreateScene(MainMenuPath);

            Camera cam = Object.FindFirstObjectByType<Camera>();
            if (cam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                cam = camObj.AddComponent<Camera>();
                cam.orthographic = true;
                camObj.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.45f, 0.72f, 0.28f, 1f); // Nền đồng cỏ tươi sáng chờ ghép nền Art ở Bước 13

            EnsureNewInputEventSystem();
            EnsureAudioManager();

            Canvas canvas = Ensure1080pCanvas("MainMenuCanvas");
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(canvas.gameObject);
            TMP_FontAsset font = FindProjectVietnameseFont();

            ClearAllChildren(canvas.transform);

            // --- A. Thanh viên thuốc SP (Góc trên phải — giống thanh tiền tệ Ảnh 1) ---
            GameObject spPill = CreateUIObject("TopRight_SPPill", canvas.transform);
            SetAnchorTopRight(spPill.GetComponent<RectTransform>(), new Vector2(260f, 56f), new Vector2(-28f, -24f));
            Image spPillImg = spPill.AddComponent<Image>();
            spPillImg.sprite = spr.PillBar;
            spPillImg.type = Image.Type.Sliced;
            spPillImg.color = new Color(0.18f, 0.28f, 0.34f, 0.92f);

            Image spCoin = CreateImage("SpIcon", spPill.transform, spr.IconSpCoin, Color.white);
            SetAnchorRightMiddle(spCoin.rectTransform, new Vector2(40f, 40f), new Vector2(-10f, 0f));

            TMP_Text spText = CreateTMP("SPBalanceText", spPill.transform, font, "0", 26f, Color.white, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            SetStretchOffsets(spText.rectTransform, 18f, 60f, 0f, 0f);

            // --- B. Cột nút trái: Nút xanh mở Cửa hàng Thú cưng & Loadout 1/1 ---
            Button petShopBtn = CreateIconSquareButton("Left_PetShopButton", canvas.transform, spr.RoundedBox, BlueBtn, spr.IconPet, new Vector2(88f, 88f));
            SetAnchorTopLeft(petShopBtn.GetComponent<RectTransform>(), new Vector2(88f, 88f), new Vector2(36f, -120f));
            CreateTMP("PetTag", petShopBtn.transform, font, "PET", 14f, Color.white, TextAlignmentOptions.Bottom, FontStyles.Bold)
                .rectTransform.anchoredPosition = new Vector2(0f, 4f);

            // --- C. Sân khấu xem trước Nhân vật & Pet (Giữa trái Ảnh 1) ---
            GameObject previewStage = CreateUIObject("CharacterPreviewStage", canvas.transform);
            SetAnchorCenter(previewStage.GetComponent<RectTransform>(), new Vector2(380f, 340f), new Vector2(-320f, -20f));

            Image playerPreview = CreateImage("PlayerPreview", previewStage.transform, spr.PreviewPlayer, Color.white);
            SetAnchorCenter(playerPreview.rectTransform, new Vector2(160f, 160f), new Vector2(20f, 20f));

            Image petPreview = CreateImage("PetPreview", previewStage.transform, null, Color.white);
            SetAnchorCenter(petPreview.rectTransform, new Vector2(96f, 96f), new Vector2(-108f, -28f));
            petPreview.preserveAspect = true;
            petPreview.enabled = false;

            TMP_Text heroName = CreateTMP("HeroNameText", previewStage.transform, font, "SURVIVOR", 26f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchorCenter(heroName.rectTransform, new Vector2(320f, 36f), new Vector2(20f, -92f));

            TMP_Text petSummary = CreateTMP("SelectedPetSummaryText", previewStage.transform, font, "Thú cưng (0/1): Chưa chọn", 18f, new Color(1f, 0.96f, 0.72f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchorCenter(petSummary.rectTransform, new Vector2(360f, 32f), new Vector2(0f, -132f));

            // --- D. Tiêu đề + 2 nút vàng lớn NEW GAME & CONTINUE (Giữa phải Ảnh 1) ---
            TMP_Text logoTitle = CreateTMP("GameLogoText", canvas.transform, font, "SURVIVAL GAME", 44f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchorCenter(logoTitle.rectTransform, new Vector2(540f, 64f), new Vector2(280f, 220f));

            Button playBtn = CreateStyledButton("PlayButton", canvas.transform, spr.RoundedBox, GoldBtn, font, "CHƠI MỚI", 32f, Color.white, out _);
            SetAnchorCenter(playBtn.GetComponent<RectTransform>(), new Vector2(460f, 108f), new Vector2(280f, 70f));

            Button continueBtn = CreateStyledButton("ContinueButton", canvas.transform, spr.RoundedBox, GoldBtn, font, "TIẾP TỤC", 32f, Color.white, out _);
            SetAnchorCenter(continueBtn.GetComponent<RectTransform>(), new Vector2(460f, 108f), new Vector2(280f, -66f));

            // --- E. Hàng 3 nút tròn vàng góc dưới phải (⚙ Cài đặt, ? Hướng dẫn, ⏻ Thoát) ---
            GameObject bottomBtns = CreateUIObject("BottomRight_CircleButtons", canvas.transform);
            SetAnchorBottomRight(bottomBtns.GetComponent<RectTransform>(), new Vector2(296f, 88f), new Vector2(-48f, 36f));
            HorizontalLayoutGroup bLayout = bottomBtns.AddComponent<HorizontalLayoutGroup>();
            bLayout.spacing = 16f;
            bLayout.childControlWidth = false;
            bLayout.childControlHeight = false;

            Button settingsBtn = CreateCircleIconButton("SettingsButton", bottomBtns.transform, spr.CircleSolid, spr.CircleRing, GoldBtn, spr.IconGear, string.Empty, font, 88f);
            Button helpBtn = CreateCircleIconButton("HelpButton", bottomBtns.transform, spr.CircleSolid, spr.CircleRing, GoldBtn, null, "?", font, 88f);
            Button quitBtn = CreateCircleIconButton("QuitButton", bottomBtns.transform, spr.CircleSolid, spr.CircleRing, RedBtn, null, "X", font, 88f);

            // --- F. Bảng Cài đặt Âm lượng (Giấy da 540 x 360) ---
            GameObject settingsOverlay = CreateParchmentOverlay("SettingsPanel", canvas.transform, spr.ParchmentPanel, new Vector2(540f, 360f), out GameObject setBox);
            TMP_Text setTitle = CreateTMP("TitleText", setBox.transform, font, "CÀI ĐẶT ÂM LƯỢNG", 24f, DarkInk, TextAlignmentOptions.Center, FontStyles.Bold);
            SetTopStretch(setTitle.rectTransform, 24f, 24f, -20f, 38f);

            Slider masterSl = CreateParchmentVolumeRow(setBox.transform, "MasterRow", "Tổng (Master)", -80f, font, out TMP_Text masterVal);
            Slider bgmSl = CreateParchmentVolumeRow(setBox.transform, "BgmRow", "Nhạc nền (BGM)", -140f, font, out TMP_Text bgmVal);
            Slider sfxSl = CreateParchmentVolumeRow(setBox.transform, "SfxRow", "Hiệu ứng (SFX)", -200f, font, out TMP_Text sfxVal);

            Button closeSetBtn = CreateStyledButton("CloseSettingsButton", setBox.transform, spr.RoundedBox, RedBtn, font, "ĐÓNG", 20f, Color.white, out _);
            SetAnchorBottomCenter(closeSetBtn.GetComponent<RectTransform>(), new Vector2(180f, 48f), new Vector2(0f, 24f));
            settingsOverlay.SetActive(false);

            // --- G. Bảng Hướng dẫn Điều khiển PC (?) (Giấy da 560 x 400) ---
            GameObject helpOverlay = CreateParchmentOverlay("HelpPanel", canvas.transform, spr.ParchmentPanel, new Vector2(560f, 400f), out GameObject helpBox);
            TMP_Text helpTitle = CreateTMP("TitleText", helpBox.transform, font, "HƯỚNG DẪN ĐIỀU KHIỂN (PC)", 22f, DarkInk, TextAlignmentOptions.Center, FontStyles.Bold);
            SetTopStretch(helpTitle.rectTransform, 24f, 24f, -20f, 36f);

            string helpBody =
                "• WASD / Mũi tên: Di chuyển 360°\n" +
                "• Chuột trái: Chặt cây, đào đá, chiến đấu, sửa/tháo công trình\n" +
                "• Chuột phải: Tương tác trạm/công trình, ăn uống, múc nước hồ\n" +
                "• Phím 1 - 8: Chọn nhanh 8 ô Hotbar\n" +
                "• Phím C / Tab / Ba lô: Mở túi 32 ô & chế tạo tay không\n" +
                "• Phím F: Ăn/Uống nhanh vật phẩm đang cầm\n" +
                "• Phím Esc: Đóng bảng / Tạm dừng (Pause)";
            TMP_Text helpText = CreateTMP("HelpBodyText", helpBox.transform, font, helpBody, 17f, DarkInk, TextAlignmentOptions.TopLeft, FontStyles.Normal);
            SetStretchOffsets(helpText.rectTransform, 28f, 28f, 70f, 84f);

            Button closeHelpBtn = CreateStyledButton("CloseHelpButton", helpBox.transform, spr.RoundedBox, GreenBtn, font, "ĐÃ HIỂU", 20f, Color.white, out _);
            SetAnchorBottomCenter(closeHelpBtn.GetComponent<RectTransform>(), new Vector2(180f, 48f), new Vector2(0f, 24f));
            helpOverlay.SetActive(false);

            // --- H. Bảng Cửa hàng Thú cưng & Loadout 1/1 (Giấy da 680 x 480) ---
            PetRosterPanelView petShopView = BuildParchmentPetShopPanel(canvas, spr, font);

            // --- Nối dây MainMenuView & MainMenuPresenter ---
            MainMenuView menuView = canvas.GetComponent<MainMenuView>() ?? canvas.gameObject.AddComponent<MainMenuView>();
            SerializedObject vSO = new SerializedObject(menuView);
            vSO.FindProperty("_spBalanceText").objectReferenceValue = spText;
            vSO.FindProperty("_selectedPetSummaryText").objectReferenceValue = petSummary;
            vSO.FindProperty("_previewPetImage").objectReferenceValue = petPreview;
            vSO.FindProperty("_playButton").objectReferenceValue = playBtn;
            vSO.FindProperty("_continueButton").objectReferenceValue = continueBtn;
            vSO.FindProperty("_petShopButton").objectReferenceValue = petShopBtn;
            vSO.FindProperty("_settingsButton").objectReferenceValue = settingsBtn;
            vSO.FindProperty("_helpButton").objectReferenceValue = helpBtn;
            vSO.FindProperty("_quitButton").objectReferenceValue = quitBtn;
            vSO.FindProperty("_settingsPanelRoot").objectReferenceValue = settingsOverlay;
            vSO.FindProperty("_masterSlider").objectReferenceValue = masterSl;
            vSO.FindProperty("_masterValueText").objectReferenceValue = masterVal;
            vSO.FindProperty("_bgmSlider").objectReferenceValue = bgmSl;
            vSO.FindProperty("_bgmValueText").objectReferenceValue = bgmVal;
            vSO.FindProperty("_sfxSlider").objectReferenceValue = sfxSl;
            vSO.FindProperty("_sfxValueText").objectReferenceValue = sfxVal;
            vSO.FindProperty("_closeSettingsButton").objectReferenceValue = closeSetBtn;
            vSO.FindProperty("_helpPanelRoot").objectReferenceValue = helpOverlay;
            vSO.FindProperty("_closeHelpButton").objectReferenceValue = closeHelpBtn;
            vSO.ApplyModifiedPropertiesWithoutUndo();

            MainMenuPresenter pres = canvas.GetComponent<MainMenuPresenter>() ?? canvas.gameObject.AddComponent<MainMenuPresenter>();
            List<PetDataSO> pets = FindCanonicalLobbyPets();
            SerializedObject pSO = new SerializedObject(pres);
            pSO.FindProperty("_menuView").objectReferenceValue = menuView;
            pSO.FindProperty("_petShopView").objectReferenceValue = petShopView;
            SerializedProperty petsProp = pSO.FindProperty("_lobbyPets");
            petsProp.arraySize = pets.Count;
            for (int i = 0; i < pets.Count; i++)
                petsProp.GetArrayElementAtIndex(i).objectReferenceValue = pets[i];
            pSO.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, MainMenuPath);
        }

        // ==================== 3. TOÀN BỘ UI 02_GAMEPLAY (ẢNH 2, 3, 4) ====================

        private static void BuildGameplayUI(UiSprites spr)
        {
            if (!File.Exists(GameplayPath)) return;

            Scene scene = EditorSceneManager.OpenScene(GameplayPath, OpenSceneMode.Single);
            Canvas canvas = Ensure1080pCanvas("GameplayCanvas");
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(canvas.gameObject);
            TMP_FontAsset font = FindProjectVietnameseFont();

            // Dọn toàn bộ UI cũ trên Canvas để dựng lại sạch sẽ 100% theo chuẩn mới
            ClearAllChildren(canvas.transform);

            // 1. Nút Pause || góc trên trái + Cụm Viên thuốc góc trên phải (Ảnh 2 & 4)
            BuildTopCornersHud(canvas.transform, spr, font, out WorldStatusHudView worldView, out DefenseCapView capView);

            // 2. Cụm 5 Chỉ số Sinh tồn giữa cạnh trên: Bán nguyệt HP + 4 Vòng tròn chữ V (Ảnh 2 & 4)
            SurvivalHudView survivalView = BuildTopCenterVHud(canvas.transform, spr, font);

            // 3. Hotbar 8 ô + Nút Ba lô giữa cạnh dưới (Ảnh 2 & 4)
            HotbarView hotbarView = BuildBottomHotbar(canvas.transform, spr, font);

            // 4. Bảng Ba lô 24 ô + Chế tạo Tay không Tier 0 phong cách Giấy da (Ảnh 2)
            BackpackPanelView backpackView = BuildParchmentBackpackPanel(canvas, spr, font);

            // 5. Bảng Chế tạo Trạm T1-T4 phong cách Giấy da
            CraftingPanelView craftingView = BuildParchmentStationCraftingPanel(canvas, spr, font);

            // 6. Bảng Nâng cấp Công trình phong cách Giấy da
            UpgradePanelView upgradeView = BuildParchmentUpgradePanel(canvas, spr, font);

            // 7. Bảng Máy lọc nước phong cách Giấy da
            WaterPurifierPanelView purifierView = BuildParchmentWaterPurifierPanel(canvas, spr, font);

            // 8. Menu Pause lệch trái phong cách Giấy da (Ảnh 3)
            PausePanelView pauseView = BuildParchmentPausePanel(canvas, spr, font);

            // 9. Bảng Game Over phong cách Giấy da
            GameOverPanelView gameOverView = BuildParchmentGameOverPanel(canvas, spr, font);

            // 10. Nối dây đủ 7 Presenter trên Canvas
            WireAllGameplayPresenters(
                canvas, survivalView, worldView, capView, hotbarView,
                backpackView, craftingView, upgradeView, purifierView, pauseView, gameOverView);

            EditorUtility.SetDirty(canvas.gameObject);
            EditorSceneManager.SaveScene(scene, GameplayPath);
        }

        // --- HUD Góc Trên Trái (Pause ||) & Góc Trên Phải (Viên thuốc Cap | DAY | Clock | Thời tiết + SP) ---
        private static void BuildTopCornersHud(
            Transform canvasTr, UiSprites spr, TMP_FontAsset font,
            out WorldStatusHudView worldView, out DefenseCapView capView)
        {
            GameObject root = CreateUIObject("HUD_TopCorners", canvasTr);
            SetStretchOffsets(root.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);

            // Nút vuông mờ || góc trên trái (64x64)
            Button pauseBtn = CreateIconSquareButton("PauseButton", root.transform, spr.RoundedBox, DarkPill, spr.IconPause, new Vector2(64f, 64f));
            SetAnchorTopLeft(pauseBtn.GetComponent<RectTransform>(), new Vector2(64f, 64f), new Vector2(20f, -16f));

            // Viên thuốc hàng 1 góc trên phải: [0/120 ⚡ | DAY 1 | 05:00 | Nắng] (480x44)
            GameObject pillTop = CreateUIObject("TopRight_StatusPill", root.transform);
            SetAnchorTopRight(pillTop.GetComponent<RectTransform>(), new Vector2(480f, 44f), new Vector2(-20f, -16f));
            Image pillTopImg = pillTop.AddComponent<Image>();
            pillTopImg.sprite = spr.PillBar;
            pillTopImg.type = Image.Type.Sliced;
            pillTopImg.color = DarkPill;
            pillTopImg.raycastTarget = false;

            TMP_Text capText = CreateTMP("CapText", pillTop.transform, font, "0 / 120", 20f, Color.white, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            SetAnchorLeftMiddle(capText.rectTransform, new Vector2(108f, 36f), new Vector2(16f, 0f));

            Image boltIcon = CreateImage("BoltIcon", pillTop.transform, spr.IconBolt, Color.white);
            SetAnchorLeftMiddle(boltIcon.rectTransform, new Vector2(24f, 24f), new Vector2(128f, 0f));

            TMP_Text dayText = CreateTMP("DayText", pillTop.transform, font, "DAY 1", 20f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchorLeftMiddle(dayText.rectTransform, new Vector2(104f, 36f), new Vector2(166f, 0f));

            TMP_Text clockText = CreateTMP("ClockText", pillTop.transform, font, "05:00", 20f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchorLeftMiddle(clockText.rectTransform, new Vector2(96f, 36f), new Vector2(280f, 0f));

            TMP_Text weatherText = CreateTMP("WeatherText", pillTop.transform, font, "Nắng", 18f, new Color(1f, 0.94f, 0.62f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchorRightMiddle(weatherText.rectTransform, new Vector2(76f, 36f), new Vector2(-14f, 0f));

            // Viên thuốc hàng 2: Ví SP (180x40)
            GameObject pillSp = CreateUIObject("TopRight_SpPill", root.transform);
            SetAnchorTopRight(pillSp.GetComponent<RectTransform>(), new Vector2(180f, 40f), new Vector2(-20f, -68f));
            Image pillSpImg = pillSp.AddComponent<Image>();
            pillSpImg.sprite = spr.PillBar;
            pillSpImg.type = Image.Type.Sliced;
            pillSpImg.color = DarkPill;
            pillSpImg.raycastTarget = false;

            Image spIcon = CreateImage("SpCoinIcon", pillSp.transform, spr.IconSpCoin, Color.white);
            SetAnchorRightMiddle(spIcon.rectTransform, new Vector2(30f, 30f), new Vector2(-8f, 0f));

            TMP_Text spText = CreateTMP("SpValueText", pillSp.transform, font, "0", 20f, new Color(1f, 0.88f, 0.35f), TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            SetStretchOffsets(spText.rectTransform, 14f, 46f, 0f, 0f);

            worldView = root.AddComponent<WorldStatusHudView>();
            SerializedObject wSO = new SerializedObject(worldView);
            wSO.FindProperty("_dayText").objectReferenceValue = dayText;
            wSO.FindProperty("_clockText").objectReferenceValue = clockText;
            wSO.FindProperty("_weatherText").objectReferenceValue = weatherText;
            wSO.FindProperty("_spText").objectReferenceValue = spText;
            wSO.FindProperty("_pauseButton").objectReferenceValue = pauseBtn;
            wSO.ApplyModifiedPropertiesWithoutUndo();

            capView = root.AddComponent<DefenseCapView>();
            SerializedObject cSO = new SerializedObject(capView);
            cSO.FindProperty("_capText").objectReferenceValue = capText;
            cSO.ApplyModifiedPropertiesWithoutUndo();
        }

        // --- HUD Giữa Cạnh Trên: Bán nguyệt HP (150/150) + 4 Vòng tròn chữ V (Ảnh 2 & 4) ---
        private static SurvivalHudView BuildTopCenterVHud(Transform canvasTr, UiSprites spr, TMP_FontAsset font)
        {
            GameObject root = CreateUIObject("HUD_SurvivalArc", canvasTr);
            SetAnchorTopCenter(root.GetComponent<RectTransform>(), new Vector2(480f, 152f), Vector2.zero);

            SurvivalHudView view = root.AddComponent<SurvivalHudView>();
            SerializedObject vSO = new SerializedObject(view);

            // 1. Bán nguyệt HP chính giữa sát cạnh trên (156 x 78)
            GameObject hpObj = CreateUIObject("Meter_HP_SemiCircle", root.transform);
            SetAnchorTopCenter(hpObj.GetComponent<RectTransform>(), new Vector2(156f, 78f), Vector2.zero);

            Image hpBg = CreateImage("Bg", hpObj.transform, spr.SemiCircleBottom, new Color(0.18f, 0.16f, 0.20f, 0.92f));
            SetStretchOffsets(hpBg.rectTransform, 0f, 0f, 0f, 0f);

            Image hpFill = CreateImage("Fill", hpObj.transform, spr.SemiCircleBottom, new Color(0.92f, 0.24f, 0.24f, 1f));
            SetStretchOffsets(hpFill.rectTransform, 6f, 6f, 0f, 6f);
            hpFill.type = Image.Type.Filled;
            hpFill.fillMethod = Image.FillMethod.Vertical;
            hpFill.fillOrigin = (int)Image.OriginVertical.Bottom;
            hpFill.fillAmount = 1f;

            TMP_Text hpText = CreateTMP("ValueText", hpObj.transform, font, "150 / 150", 20f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetStretchOffsets(hpText.rectTransform, 8f, 8f, 4f, 14f);

            SerializedProperty hpProp = vSO.FindProperty("_hpMeter");
            hpProp.FindPropertyRelative("fillImage").objectReferenceValue = hpFill;
            hpProp.FindPropertyRelative("valueText").objectReferenceValue = hpText;

            // 2. 4 Vòng tròn xếp chữ V đối xứng (74 x 74 chẵn)
            CreateCircularStatMeter(root.transform, "Meter_Temp", new Vector2(-180f, -44f), spr, spr.IconTemp, new Color(0.88f, 0.22f, 0.22f), 1f, vSO, "_temperatureMeter");
            CreateCircularStatMeter(root.transform, "Meter_Hunger", new Vector2(-98f, -94f), spr, spr.IconHunger, new Color(0.46f, 0.78f, 0.24f), 1f, vSO, "_hungerMeter");
            CreateCircularStatMeter(root.transform, "Meter_Thirst", new Vector2(98f, -94f), spr, spr.IconThirst, new Color(0.22f, 0.72f, 0.96f), 1f, vSO, "_thirstMeter");
            CreateCircularStatMeter(root.transform, "Meter_Hygiene", new Vector2(180f, -44f), spr, spr.IconHygiene, new Color(0.74f, 0.50f, 0.20f), 0f, vSO, "_hygieneMeter");

            vSO.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static void CreateCircularStatMeter(
            Transform parent, string name, Vector2 topCenterOffset, UiSprites spr,
            Sprite centerIcon, Color fillColor, float initialFill, SerializedObject viewSO, string propName)
        {
            GameObject go = CreateUIObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(76f, 76f);
            rt.anchoredPosition = topCenterOffset;

            Image bg = CreateImage("Bg", go.transform, spr.CircleSolid, new Color(0.14f, 0.16f, 0.18f, 0.88f));
            SetStretchOffsets(bg.rectTransform, 4f, 4f, 4f, 4f);

            Image fill = CreateImage("Fill", go.transform, spr.CircleSolid, fillColor);
            SetStretchOffsets(fill.rectTransform, 6f, 6f, 6f, 6f);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Vertical;
            fill.fillOrigin = (int)Image.OriginVertical.Bottom;
            fill.fillAmount = initialFill;

            Image icon = CreateImage("Icon", go.transform, centerIcon, Color.white);
            SetAnchorCenter(icon.rectTransform, new Vector2(44f, 44f), Vector2.zero);

            Image ring = CreateImage("Ring", go.transform, spr.CircleRing, Color.white);
            SetStretchOffsets(ring.rectTransform, 0f, 0f, 0f, 0f);

            SerializedProperty prop = viewSO.FindProperty(propName);
            prop.FindPropertyRelative("fillImage").objectReferenceValue = fill;
            prop.FindPropertyRelative("warningRing").objectReferenceValue = ring;
        }

        // --- Hotbar 8 ô + Nút Ba lô giữa cạnh dưới (Ảnh 2 & 4) ---
        private static HotbarView BuildBottomHotbar(Transform canvasTr, UiSprites spr, TMP_FontAsset font)
        {
            GameObject root = CreateUIObject("HUD_Hotbar", canvasTr);
            SetAnchorBottomCenter(root.GetComponent<RectTransform>(), new Vector2(720f, 112f), new Vector2(0f, 16f));

            TMP_Text nameText = CreateTMP("SelectedItemNameText", root.transform, font, "Tay không", 18f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetTopStretch(nameText.rectTransform, 0f, 0f, 0f, 26f);

            GameObject row = CreateUIObject("SlotsAndBagRow", root.transform);
            SetAnchorBottomCenter(row.GetComponent<RectTransform>(), new Vector2(720f, 76f), Vector2.zero);
            HorizontalLayoutGroup hLayout = row.AddComponent<HorizontalLayoutGroup>();
            hLayout.spacing = 8f;
            hLayout.childAlignment = TextAnchor.MiddleCenter;
            hLayout.childControlWidth = false;
            hLayout.childControlHeight = false;

            HotbarSlotView[] slots = new HotbarSlotView[8];
            for (int i = 0; i < 8; i++)
                slots[i] = CreateMineSlot(row.transform, $"Slot_{i + 1}", i, spr, font, HotbarSlotBg, showKeyNumber: true, size: 72f);

            // Nút Ba lô bên phải 8 ô Hotbar
            Button bagBtn = CreateIconSquareButton("BackpackButton", row.transform, spr.RoundedBox, new Color(0.86f, 0.34f, 0.24f, 1f), spr.IconBackpack, new Vector2(72f, 72f));

            HotbarView view = root.AddComponent<HotbarView>();
            SerializedObject hSO = new SerializedObject(view);
            SerializedProperty arr = hSO.FindProperty("_slots");
            arr.arraySize = 8;
            for (int i = 0; i < 8; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
            hSO.FindProperty("_backpackButton").objectReferenceValue = bagBtn;
            hSO.FindProperty("_selectedItemNameText").objectReferenceValue = nameText;
            hSO.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // --- Bảng Ba lô 24 ô + Chế tạo Tay không Tier 0 phong cách Giấy da (Ảnh 2) ---
        private static BackpackPanelView BuildParchmentBackpackPanel(Canvas canvas, UiSprites spr, TMP_FontAsset font)
        {
            GameObject root = CreateUIObject("BackpackPanel", canvas.transform);
            SetAnchorCenter(root.GetComponent<RectTransform>(), new Vector2(736f, 444f), new Vector2(0f, -12f));

            // 1. Khung trên trái: 2 ô Trang bị (Giáp & Giày) (188 x 148)
            GameObject equipBox = CreateParchmentBox("EquipBox", root.transform, spr.ParchmentPanel, new Vector2(188f, 148f));
            SetAnchorTopLeft(equipBox.GetComponent<RectTransform>(), new Vector2(188f, 148f), Vector2.zero);

            TMP_Text eqLbl = CreateTMP("Title", equipBox.transform, font, "TRANG BỊ", 14f, DarkInk, TextAlignmentOptions.Center, FontStyles.Bold);
            SetTopStretch(eqLbl.rectTransform, 8f, 8f, -10f, 22f);

            Image armorSlot = CreateImage("ArmorSlot", equipBox.transform, spr.RoundedBox, ParchmentSlot);
            SetAnchorCenter(armorSlot.rectTransform, new Vector2(68f, 68f), new Vector2(-40f, -14f));
            Image armorIcon = CreateImage("Icon", armorSlot.transform, spr.IconArmor, new Color(0.55f, 0.44f, 0.30f, 0.7f));
            SetAnchorCenter(armorIcon.rectTransform, new Vector2(44f, 44f), Vector2.zero);

            Image shoesSlot = CreateImage("ShoesSlot", equipBox.transform, spr.RoundedBox, ParchmentSlot);
            SetAnchorCenter(shoesSlot.rectTransform, new Vector2(68f, 68f), new Vector2(40f, -14f));
            Image shoesIcon = CreateImage("Icon", shoesSlot.transform, spr.IconShoes, new Color(0.55f, 0.44f, 0.30f, 0.7f));
            SetAnchorCenter(shoesIcon.rectTransform, new Vector2(44f, 44f), Vector2.zero);

            // 2. Khung trên phải: Chế tạo tay không Tier 0 + Nút OK (536 x 148)
            GameObject craftBox = CreateParchmentBox("HandcraftBox", root.transform, spr.ParchmentPanel, new Vector2(536f, 148f));
            SetAnchorTopRight(craftBox.GetComponent<RectTransform>(), new Vector2(536f, 148f), Vector2.zero);

            GameObject craftRow = CreateUIObject("RecipeIconsRow", craftBox.transform);
            SetAnchorTopLeft(craftRow.GetComponent<RectTransform>(), new Vector2(504f, 68f), new Vector2(16f, -14f));
            HorizontalLayoutGroup crLayout = craftRow.AddComponent<HorizontalLayoutGroup>();
            crLayout.spacing = 10f;
            crLayout.childControlWidth = false;
            crLayout.childControlHeight = false;

            HotbarSlotView[] craftSlots = new HotbarSlotView[6];
            for (int i = 0; i < 6; i++)
                craftSlots[i] = CreateMineSlot(craftRow.transform, $"Tier0_{i + 1}", i, spr, font, ParchmentSlot, showKeyNumber: false, size: 64f);

            TMP_Text recipeInfo = CreateTMP("RecipeInfoText", craftBox.transform, font, "Chọn vật phẩm để chế tạo", 15f, DarkInk, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            SetAnchorBottomLeft(recipeInfo.rectTransform, new Vector2(380f, 44f), new Vector2(16f, 14f));

            Button okBtn = CreateStyledButton("CraftOkButton", craftBox.transform, spr.RoundedBox, GreenBtn, font, "OK", 22f, Color.white, out _);
            SetAnchorBottomRight(okBtn.GetComponent<RectTransform>(), new Vector2(116f, 46f), new Vector2(-16f, 14f));

            // 3. Khung dưới: Lưới 24 ô Ba lô (3 hàng x 8 cột) + Cột nút Thùng rác & 1/2 (736 x 284)
            GameObject bagBox = CreateParchmentBox("BagGridBox", root.transform, spr.ParchmentPanel, new Vector2(736f, 284f));
            SetAnchorBottomCenter(bagBox.GetComponent<RectTransform>(), new Vector2(736f, 284f), Vector2.zero);

            GameObject gridObj = CreateUIObject("SlotsGrid", bagBox.transform);
            SetAnchorLeftMiddle(gridObj.GetComponent<RectTransform>(), new Vector2(616f, 236f), new Vector2(18f, 0f));
            GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(68f, 68f);
            grid.spacing = new Vector2(10f, 12f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 8;

            HotbarSlotView[] bagSlots = new HotbarSlotView[24];
            for (int i = 0; i < 24; i++)
                bagSlots[i] = CreateMineSlot(gridObj.transform, $"BagSlot_{i + 1}", i, spr, font, ParchmentSlot, showKeyNumber: false, size: 68f);

            // Cột phải trong Ba lô: Thùng rác & 1/2
            Button trashBtn = CreateIconSquareButton("TrashButton", bagBox.transform, spr.RoundedBox, RedBtn, spr.IconTrash, new Vector2(68f, 68f));
            SetAnchorRightMiddle(trashBtn.GetComponent<RectTransform>(), new Vector2(68f, 68f), new Vector2(-18f, 40f));

            Button splitBtn = CreateStyledButton("SplitHalfButton", bagBox.transform, spr.RoundedBox, GoldBtn, font, "1/2", 24f, Color.white, out _);
            SetAnchorRightMiddle(splitBtn.GetComponent<RectTransform>(), new Vector2(68f, 68f), new Vector2(-18f, -44f));

            root.SetActive(false);

            BackpackPanelView view = canvas.GetComponent<BackpackPanelView>() ?? canvas.gameObject.AddComponent<BackpackPanelView>();
            SerializedObject vSO = new SerializedObject(view);
            vSO.FindProperty("_panelRoot").objectReferenceValue = root;
            SerializedProperty cArr = vSO.FindProperty("_handcraftSlots");
            cArr.arraySize = craftSlots.Length;
            for (int i = 0; i < craftSlots.Length; i++) cArr.GetArrayElementAtIndex(i).objectReferenceValue = craftSlots[i];
            vSO.FindProperty("_selectedRecipeInfoText").objectReferenceValue = recipeInfo;
            vSO.FindProperty("_craftOkButton").objectReferenceValue = okBtn;
            vSO.FindProperty("_craftOkButtonBg").objectReferenceValue = okBtn.GetComponent<Image>();

            SerializedProperty bArr = vSO.FindProperty("_bagSlots");
            bArr.arraySize = bagSlots.Length;
            for (int i = 0; i < bagSlots.Length; i++) bArr.GetArrayElementAtIndex(i).objectReferenceValue = bagSlots[i];
            vSO.FindProperty("_trashButton").objectReferenceValue = trashBtn;
            vSO.FindProperty("_splitHalfButton").objectReferenceValue = splitBtn;
            vSO.ApplyModifiedPropertiesWithoutUndo();

            return view;
        }

        // --- Bảng Chế tạo Trạm T1-T4 phong cách Giấy da ---
        private static CraftingPanelView BuildParchmentStationCraftingPanel(Canvas canvas, UiSprites spr, TMP_FontAsset font)
        {
            GameObject panel = CreateParchmentBox("CraftingPanel", canvas.transform, spr.ParchmentPanel, new Vector2(620f, 420f));
            SetAnchorCenter(panel.GetComponent<RectTransform>(), new Vector2(620f, 420f), Vector2.zero);

            GameObject header = CreateUIObject("HeaderRow", panel.transform);
            SetTopStretch(header.GetComponent<RectTransform>(), 16f, 16f, -12f, 40f);

            TMP_Text title = CreateTMP("HeaderTitleText", header.transform, font, "BÀN CHẾ TẠO", 20f, DarkInk, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            SetStretchOffsets(title.rectTransform, 4f, 200f, 0f, 0f);

            TMP_Text spText = CreateTMP("SPBalanceText", header.transform, font, "SP: 0", 18f, new Color(0.68f, 0.42f, 0.04f), TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            SetAnchorRightMiddle(spText.rectTransform, new Vector2(104f, 32f), new Vector2(-84f, 0f));

            Button closeBtn = CreateStyledButton("CloseButton", header.transform, spr.RoundedBox, RedBtn, font, "X", 18f, Color.white, out _);
            SetAnchorRightMiddle(closeBtn.GetComponent<RectTransform>(), new Vector2(72f, 34f), Vector2.zero);

            GameObject scrollObj = CreateUIObject("RecipeScrollView", panel.transform);
            SetStretchOffsets(scrollObj.GetComponent<RectTransform>(), 16f, 16f, 60f, 16f);
            Image scrollBg = scrollObj.AddComponent<Image>();
            scrollBg.sprite = spr.RoundedBox;
            scrollBg.type = Image.Type.Sliced;
            scrollBg.color = ParchmentRecess;
            scrollObj.AddComponent<RectMask2D>();

            ScrollRect sr = scrollObj.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 28f;

            GameObject container = CreateUIObject("RecipeListContainer", scrollObj.transform);
            RectTransform cRt = container.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.sizeDelta = Vector2.zero;

            VerticalLayoutGroup vLayout = container.AddComponent<VerticalLayoutGroup>();
            vLayout.padding = new RectOffset(10, 10, 10, 10);
            vLayout.spacing = 8f;
            vLayout.childControlWidth = true;
            vLayout.childControlHeight = false;
            vLayout.childForceExpandWidth = true;
            vLayout.childForceExpandHeight = false;
            container.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.content = cRt;
            sr.viewport = scrollObj.GetComponent<RectTransform>();

            TMP_Text emptyText = CreateTMP("EmptyStateText", scrollObj.transform, font, "Chưa có công thức tại trạm này.", 16f, DarkInk, TextAlignmentOptions.Center, FontStyles.Italic);
            SetStretchOffsets(emptyText.rectTransform, 12f, 12f, 12f, 12f);

            CraftingRecipeRowView rowTpl = CreateParchmentRecipeRow(panel.transform, spr, font);
            rowTpl.gameObject.SetActive(false);

            panel.SetActive(false);

            CraftingPanelView view = canvas.GetComponent<CraftingPanelView>() ?? canvas.gameObject.AddComponent<CraftingPanelView>();
            SerializedObject vSO = new SerializedObject(view);
            vSO.FindProperty("_panelRoot").objectReferenceValue = panel;
            vSO.FindProperty("_headerTitleText").objectReferenceValue = title;
            vSO.FindProperty("_spBalanceText").objectReferenceValue = spText;
            vSO.FindProperty("_closeButton").objectReferenceValue = closeBtn;
            vSO.FindProperty("_recipeListContainer").objectReferenceValue = container.transform;
            vSO.FindProperty("_recipeRowTemplate").objectReferenceValue = rowTpl;
            vSO.FindProperty("_emptyStateText").objectReferenceValue = emptyText;
            vSO.FindProperty("_tierTabButtons").arraySize = 0;
            vSO.FindProperty("_tierTabBackgrounds").arraySize = 0;
            vSO.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static CraftingRecipeRowView CreateParchmentRecipeRow(Transform parent, UiSprites spr, TMP_FontAsset font)
        {
            GameObject row = CreateUIObject("RecipeRow_Template", parent);
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(560f, 70f);
            LayoutElement le = row.AddComponent<LayoutElement>();
            le.minHeight = 70f;
            le.preferredHeight = 70f;

            Image bg = row.AddComponent<Image>();
            bg.sprite = spr.RoundedBox;
            bg.type = Image.Type.Sliced;
            bg.color = ParchmentBg;
            bg.raycastTarget = false;

            Image icon = CreateImage("Icon", row.transform, null, Color.white);
            SetAnchorLeftMiddle(icon.rectTransform, new Vector2(48f, 48f), new Vector2(12f, 0f));
            icon.preserveAspect = true;

            TMP_Text title = CreateTMP("TitleText", row.transform, font, "Vật phẩm", 16f, DarkInk, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            title.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            title.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            title.rectTransform.offsetMin = new Vector2(72f, 0f);
            title.rectTransform.offsetMax = new Vector2(-148f, 0f);

            TMP_Text ing = CreateTMP("IngredientsText", row.transform, font, "Gỗ: 0/4", 13f, DarkInk, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            ing.rectTransform.anchorMin = new Vector2(0f, 0.06f);
            ing.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            ing.rectTransform.offsetMin = new Vector2(72f, 0f);
            ing.rectTransform.offsetMax = new Vector2(-148f, 0f);

            TMP_Text spCost = CreateTMP("SPCostText", row.transform, font, "SP: 0", 13f, new Color(0.62f, 0.36f, 0.04f), TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            SetAnchorTopRight(spCost.rectTransform, new Vector2(128f, 22f), new Vector2(-12f, -4f));

            Button craftBtn = CreateStyledButton("CraftButton", row.transform, spr.RoundedBox, GreenBtn, font, "Chế tạo", 14f, Color.white, out TMP_Text craftLbl);
            SetAnchorBottomRight(craftBtn.GetComponent<RectTransform>(), new Vector2(128f, 36f), new Vector2(-12f, 6f));

            CraftingRecipeRowView rv = row.AddComponent<CraftingRecipeRowView>();
            SerializedObject rSO = new SerializedObject(rv);
            rSO.FindProperty("_iconImage").objectReferenceValue = icon;
            rSO.FindProperty("_titleText").objectReferenceValue = title;
            rSO.FindProperty("_ingredientsText").objectReferenceValue = ing;
            rSO.FindProperty("_spCostText").objectReferenceValue = spCost;
            rSO.FindProperty("_craftButton").objectReferenceValue = craftBtn;
            rSO.FindProperty("_craftButtonLabel").objectReferenceValue = craftLbl;
            rSO.ApplyModifiedPropertiesWithoutUndo();
            return rv;
        }

        // --- Bảng Nâng cấp Công trình phong cách Giấy da ---
        private static UpgradePanelView BuildParchmentUpgradePanel(Canvas canvas, UiSprites spr, TMP_FontAsset font)
        {
            GameObject panel = CreateParchmentBox("UpgradePanel", canvas.transform, spr.ParchmentPanel, new Vector2(460f, 310f));
            SetAnchorCenter(panel.GetComponent<RectTransform>(), new Vector2(460f, 310f), Vector2.zero);

            TMP_Text title = CreateTMP("TitleText", panel.transform, font, "Nâng cấp công trình", 20f, DarkInk, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            SetTopStretch(title.rectTransform, 18f, 18f, -14f, 32f);

            TMP_Text stats = CreateTMP("StatsCompareText", panel.transform, font, "HP: 300 -> 600", 16f, DarkInk, TextAlignmentOptions.TopLeft, FontStyles.Normal);
            SetTopStretch(stats.rectTransform, 18f, 18f, -52f, 54f);

            GameObject matBox = CreateUIObject("MaterialsBox", panel.transform);
            SetStretchOffsets(matBox.GetComponent<RectTransform>(), 18f, 18f, 114f, 74f);
            Image matBg = matBox.AddComponent<Image>();
            matBg.sprite = spr.RoundedBox;
            matBg.type = Image.Type.Sliced;
            matBg.color = ParchmentRecess;

            TMP_Text matText = CreateTMP("MaterialsText", matBox.transform, font, "Nguyên liệu", 15f, DarkInk, TextAlignmentOptions.TopLeft, FontStyles.Normal);
            SetStretchOffsets(matText.rectTransform, 12f, 12f, 10f, 10f);

            GameObject btnRow = CreateUIObject("ButtonsRow", panel.transform);
            SetAnchorBottomCenter(btnRow.GetComponent<RectTransform>(), new Vector2(424f, 44f), new Vector2(0f, 16f));
            HorizontalLayoutGroup bl = btnRow.AddComponent<HorizontalLayoutGroup>();
            bl.spacing = 12f;
            bl.childControlWidth = true;
            bl.childControlHeight = true;
            bl.childForceExpandWidth = true;
            bl.childForceExpandHeight = true;

            Button upgBtn = CreateStyledButton("UpgradeButton", btnRow.transform, spr.RoundedBox, GreenBtn, font, "Nâng cấp", 16f, Color.white, out TMP_Text upgLbl);
            Button closeBtn = CreateStyledButton("CloseButton", btnRow.transform, spr.RoundedBox, RedBtn, font, "Đóng", 16f, Color.white, out _);
            panel.SetActive(false);

            UpgradePanelView view = canvas.GetComponent<UpgradePanelView>() ?? canvas.gameObject.AddComponent<UpgradePanelView>();
            SerializedObject vSO = new SerializedObject(view);
            vSO.FindProperty("_panelRoot").objectReferenceValue = panel;
            vSO.FindProperty("_titleText").objectReferenceValue = title;
            vSO.FindProperty("_statsCompareText").objectReferenceValue = stats;
            vSO.FindProperty("_materialsText").objectReferenceValue = matText;
            vSO.FindProperty("_upgradeButton").objectReferenceValue = upgBtn;
            vSO.FindProperty("_upgradeButtonLabel").objectReferenceValue = upgLbl;
            vSO.FindProperty("_closeButton").objectReferenceValue = closeBtn;
            vSO.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // --- Bảng Máy lọc nước phong cách Giấy da ---
        private static WaterPurifierPanelView BuildParchmentWaterPurifierPanel(Canvas canvas, UiSprites spr, TMP_FontAsset font)
        {
            GameObject panel = CreateParchmentBox("WaterPurifierPanel", canvas.transform, spr.ParchmentPanel, new Vector2(500f, 320f));
            SetAnchorCenter(panel.GetComponent<RectTransform>(), new Vector2(500f, 320f), Vector2.zero);

            TMP_Text title = CreateTMP("TitleText", panel.transform, font, "MÁY LỌC NƯỚC", 20f, DarkInk, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            SetAnchorTopLeft(title.rectTransform, new Vector2(360f, 32f), new Vector2(18f, -14f));

            Button closeBtn = CreateStyledButton("CloseButton", panel.transform, spr.RoundedBox, RedBtn, font, "X", 16f, Color.white, out _);
            SetAnchorTopRight(closeBtn.GetComponent<RectTransform>(), new Vector2(52f, 32f), new Vector2(-16f, -14f));

            TMP_Text status = CreateTMP("StatusText", panel.transform, font, "Đang rảnh...", 15f, DarkInk, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            SetTopStretch(status.rectTransform, 18f, 18f, -54f, 26f);

            GameObject barBg = CreateUIObject("ProgressBg", panel.transform);
            SetTopStretch(barBg.GetComponent<RectTransform>(), 18f, 18f, -84f, 22f);
            Image bgImg = barBg.AddComponent<Image>();
            bgImg.sprite = spr.RoundedBox;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = ParchmentRecess;

            Image progressFill = CreateImage("ProgressFill", barBg.transform, spr.RoundedBox, BlueBtn);
            SetStretchOffsets(progressFill.rectTransform, 2f, 2f, 2f, 2f);
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillAmount = 0f;

            GameObject infoBox = CreateUIObject("InfoBox", panel.transform);
            SetStretchOffsets(infoBox.GetComponent<RectTransform>(), 18f, 18f, 116f, 122f);
            Image iBg = infoBox.AddComponent<Image>();
            iBg.sprite = spr.RoundedBox;
            iBg.type = Image.Type.Sliced;
            iBg.color = ParchmentRecess;

            TMP_Text inputInfo = CreateTMP("InputInfoText", infoBox.transform, font, "Đầu vào: Nước bẩn", 14f, DarkInk, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            SetTopStretch(inputInfo.rectTransform, 12f, 12f, -8f, 28f);

            TMP_Text outputInfo = CreateTMP("OutputInfoText", infoBox.transform, font, "Thành phẩm: Nước sạch x0", 14f, DarkInk, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            SetTopStretch(outputInfo.rectTransform, 12f, 12f, -40f, 28f);

            Button enqBtn = CreateStyledButton("EnqueueButton", panel.transform, spr.RoundedBox, BlueBtn, font, "Nạp 1 Nước bẩn", 16f, Color.white, out TMP_Text enqLbl);
            SetAnchorBottomCenter(enqBtn.GetComponent<RectTransform>(), new Vector2(464f, 40f), new Vector2(0f, 66f));

            GameObject actRow = CreateUIObject("BottomRow", panel.transform);
            SetAnchorBottomCenter(actRow.GetComponent<RectTransform>(), new Vector2(464f, 42f), new Vector2(0f, 16f));
            HorizontalLayoutGroup hl = actRow.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 12f;
            hl.childControlWidth = true;
            hl.childControlHeight = true;
            hl.childForceExpandWidth = true;
            hl.childForceExpandHeight = true;

            Button colBtn = CreateStyledButton("CollectButton", actRow.transform, spr.RoundedBox, GreenBtn, font, "Lấy tất cả", 15f, Color.white, out TMP_Text colLbl);
            Button drkBtn = CreateStyledButton("DrinkButton", actRow.transform, spr.RoundedBox, GoldBtn, font, "Uống ngay", 15f, Color.white, out TMP_Text drkLbl);

            panel.SetActive(false);

            WaterPurifierPanelView view = canvas.GetComponent<WaterPurifierPanelView>() ?? canvas.gameObject.AddComponent<WaterPurifierPanelView>();
            SerializedObject vSO = new SerializedObject(view);
            vSO.FindProperty("_panelRoot").objectReferenceValue = panel;
            vSO.FindProperty("_titleText").objectReferenceValue = title;
            vSO.FindProperty("_statusText").objectReferenceValue = status;
            vSO.FindProperty("_progressFill").objectReferenceValue = progressFill;
            vSO.FindProperty("_inputInfoText").objectReferenceValue = inputInfo;
            vSO.FindProperty("_outputInfoText").objectReferenceValue = outputInfo;
            vSO.FindProperty("_enqueueButton").objectReferenceValue = enqBtn;
            vSO.FindProperty("_enqueueButtonLabel").objectReferenceValue = enqLbl;
            vSO.FindProperty("_collectButton").objectReferenceValue = colBtn;
            vSO.FindProperty("_collectButtonLabel").objectReferenceValue = colLbl;
            vSO.FindProperty("_drinkButton").objectReferenceValue = drkBtn;
            vSO.FindProperty("_drinkButtonLabel").objectReferenceValue = drkLbl;
            vSO.FindProperty("_closeButton").objectReferenceValue = closeBtn;
            vSO.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // --- Menu Pause lệch trái phong cách Giấy da (Ảnh 3) ---
        private static PausePanelView BuildParchmentPausePanel(Canvas canvas, UiSprites spr, TMP_FontAsset font)
        {
            GameObject overlay = CreateUIObject("PausePanel", canvas.transform);
            SetStretchOffsets(overlay.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            Image dim = overlay.AddComponent<Image>();
            dim.color = DimOverlay;
            dim.raycastTarget = true;

            // Khung giấy da dựng dọc lệch bên trái (360 x 476)
            GameObject box = CreateParchmentBox("PauseCard", overlay.transform, spr.ParchmentPanel, new Vector2(360f, 476f));
            SetAnchorLeftMiddle(box.GetComponent<RectTransform>(), new Vector2(360f, 476f), new Vector2(88f, -12f));

            // 1. Nút lớn màu xanh lá ▶ (Tiếp tục)
            Button resumeBtn = CreateIconSquareButton("ResumeButton", box.transform, spr.RoundedBox, GreenBtn, spr.IconPlay, new Vector2(280f, 96f));
            SetAnchorTopCenter(resumeBtn.GetComponent<RectTransform>(), new Vector2(280f, 96f), new Vector2(0f, -34f));

            // 2. Khung lõm giữa: 2 nút tròn vàng Bật/Tắt nhanh BGM & SFX
            GameObject audioRecess = CreateUIObject("AudioToggleBox", box.transform);
            SetAnchorCenter(audioRecess.GetComponent<RectTransform>(), new Vector2(288f, 128f), new Vector2(0f, 16f));
            Image recBg = audioRecess.AddComponent<Image>();
            recBg.sprite = spr.RoundedBox;
            recBg.type = Image.Type.Sliced;
            recBg.color = ParchmentRecess;

            Button bgmBtn = CreateCircleIconButton("BgmToggleBtn", audioRecess.transform, spr.CircleSolid, spr.CircleRing, GoldBtn, spr.IconMusic, string.Empty, font, 82f);
            SetAnchorCenter(bgmBtn.GetComponent<RectTransform>(), new Vector2(82f, 82f), new Vector2(-64f, 10f));
            TMP_Text bgmLbl = CreateTMP("BgmLabel", audioRecess.transform, font, "BGM: BẬT", 13f, DarkInk, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchorCenter(bgmLbl.rectTransform, new Vector2(120f, 22f), new Vector2(-64f, -46f));

            Button sfxBtn = CreateCircleIconButton("SfxToggleBtn", audioRecess.transform, spr.CircleSolid, spr.CircleRing, GoldBtn, spr.IconSpeaker, string.Empty, font, 82f);
            SetAnchorCenter(sfxBtn.GetComponent<RectTransform>(), new Vector2(82f, 82f), new Vector2(64f, 10f));
            TMP_Text sfxLbl = CreateTMP("SfxLabel", audioRecess.transform, font, "SFX: BẬT", 13f, DarkInk, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchorCenter(sfxLbl.rectTransform, new Vector2(120f, 22f), new Vector2(64f, -46f));

            // 3. Hàng dưới cùng: Nút vuông vàng Ngôi nhà (+ icon Đĩa mềm 💾 bên dưới) & Nút xanh lá Chơi lại (↻)
            Button homeBtn = CreateIconSquareButton("MainMenuButton", box.transform, spr.RoundedBox, GoldBtn, spr.IconHome, new Vector2(104f, 104f));
            SetAnchorBottomCenter(homeBtn.GetComponent<RectTransform>(), new Vector2(104f, 104f), new Vector2(-72f, 52f));

            Image floppyBadge = CreateImage("SaveFloppyBadge", box.transform, spr.IconFloppy, Color.white);
            SetAnchorBottomCenter(floppyBadge.rectTransform, new Vector2(30f, 30f), new Vector2(-72f, 14f));

            Button restartBtn = CreateIconSquareButton("RestartButton", box.transform, spr.RoundedBox, GreenBtn, spr.IconRestart, new Vector2(104f, 104f));
            SetAnchorBottomCenter(restartBtn.GetComponent<RectTransform>(), new Vector2(104f, 104f), new Vector2(72f, 52f));

            overlay.SetActive(false);

            PausePanelView view = canvas.GetComponent<PausePanelView>() ?? canvas.gameObject.AddComponent<PausePanelView>();
            SerializedObject vSO = new SerializedObject(view);
            vSO.FindProperty("_panelRoot").objectReferenceValue = overlay;
            vSO.FindProperty("_resumeButton").objectReferenceValue = resumeBtn;
            vSO.FindProperty("_bgmToggleButton").objectReferenceValue = bgmBtn;
            vSO.FindProperty("_bgmToggleBg").objectReferenceValue = bgmBtn.GetComponent<Image>();
            vSO.FindProperty("_bgmStateLabel").objectReferenceValue = bgmLbl;
            vSO.FindProperty("_sfxToggleButton").objectReferenceValue = sfxBtn;
            vSO.FindProperty("_sfxToggleBg").objectReferenceValue = sfxBtn.GetComponent<Image>();
            vSO.FindProperty("_sfxStateLabel").objectReferenceValue = sfxLbl;
            vSO.FindProperty("_mainMenuButton").objectReferenceValue = homeBtn;
            vSO.FindProperty("_restartButton").objectReferenceValue = restartBtn;
            vSO.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // --- Bảng Game Over phong cách Giấy da ---
        private static GameOverPanelView BuildParchmentGameOverPanel(Canvas canvas, UiSprites spr, TMP_FontAsset font)
        {
            GameObject overlay = CreateParchmentOverlay("GameOverPanel", canvas.transform, spr.ParchmentPanel, new Vector2(560f, 392f), out GameObject box);

            TMP_Text title = CreateTMP("TitleText", box.transform, font, "BẠN ĐÃ GỤC NGÃ", 30f, RedBtn, TextAlignmentOptions.Center, FontStyles.Bold);
            SetTopStretch(title.rectTransform, 24f, 24f, -24f, 44f);

            TMP_Text stats = CreateTMP("StatsSummaryText", box.transform, font, "Ngày đạt được: Ngày 1", 18f, DarkInk, TextAlignmentOptions.Center, FontStyles.Normal);
            SetTopStretch(stats.rectTransform, 24f, 24f, -84f, 104f);

            TMP_Text reward = CreateTMP("RewardText", box.transform, font, "Nhận được +0 Điểm Sinh Tồn (SP)!", 19f, new Color(0.68f, 0.38f, 0.04f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetTopStretch(reward.rectTransform, 24f, 24f, -200f, 72f);

            GameObject row = CreateUIObject("ButtonsRow", box.transform);
            SetAnchorBottomCenter(row.GetComponent<RectTransform>(), new Vector2(496f, 52f), new Vector2(0f, 24f));
            HorizontalLayoutGroup hl = row.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 16f;
            hl.childControlWidth = true;
            hl.childControlHeight = true;
            hl.childForceExpandWidth = true;
            hl.childForceExpandHeight = true;

            Button retryBtn = CreateStyledButton("RetryButton", row.transform, spr.RoundedBox, GreenBtn, font, "CHƠI LẠI", 20f, Color.white, out _);
            Button menuBtn = CreateStyledButton("MainMenuButton", row.transform, spr.RoundedBox, GoldBtn, font, "VỀ SẢNH", 20f, Color.white, out _);

            overlay.SetActive(false);

            GameOverPanelView view = canvas.GetComponent<GameOverPanelView>() ?? canvas.gameObject.AddComponent<GameOverPanelView>();
            SerializedObject vSO = new SerializedObject(view);
            vSO.FindProperty("_panelRoot").objectReferenceValue = overlay;
            vSO.FindProperty("_titleText").objectReferenceValue = title;
            vSO.FindProperty("_statsSummaryText").objectReferenceValue = stats;
            vSO.FindProperty("_rewardText").objectReferenceValue = reward;
            vSO.FindProperty("_retryButton").objectReferenceValue = retryBtn;
            vSO.FindProperty("_mainMenuButton").objectReferenceValue = menuBtn;
            vSO.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // --- Cửa hàng Pet phong cách Giấy da cho 01_MainMenu ---
        private static PetRosterPanelView BuildParchmentPetShopPanel(Canvas canvas, UiSprites spr, TMP_FontAsset font)
        {
            GameObject overlay = CreateParchmentOverlay("PetRosterPanel", canvas.transform, spr.ParchmentPanel, new Vector2(680f, 480f), out GameObject box);

            GameObject header = CreateUIObject("HeaderRow", box.transform);
            SetTopStretch(header.GetComponent<RectTransform>(), 16f, 16f, -14f, 40f);

            TMP_Text headerTitle = CreateTMP("HeaderTitleText", header.transform, font, "CỬA HÀNG THÚ CƯNG (0/1)", 17f, DarkInk, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            SetStretchOffsets(headerTitle.rectTransform, 4f, 276f, 0f, 0f);

            TMP_Text spText = CreateTMP("SPBalanceText", header.transform, font, "SP: 0", 16f, new Color(0.68f, 0.38f, 0.04f), TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            SetAnchorRightMiddle(spText.rectTransform, new Vector2(96f, 32f), new Vector2(-176f, 0f));

            Button dismissBtn = CreateStyledButton("DismissButton", header.transform, spr.RoundedBox, GoldBtn, font, "Bỏ chọn", 14f, Color.white, out _);
            SetAnchorRightMiddle(dismissBtn.GetComponent<RectTransform>(), new Vector2(88f, 34f), new Vector2(-80f, 0f));

            Button closeBtn = CreateStyledButton("CloseButton", header.transform, spr.RoundedBox, RedBtn, font, "Đóng", 14f, Color.white, out _);
            SetAnchorRightMiddle(closeBtn.GetComponent<RectTransform>(), new Vector2(72f, 34f), Vector2.zero);

            GameObject listObj = CreateUIObject("PetListContainer", box.transform);
            SetStretchOffsets(listObj.GetComponent<RectTransform>(), 16f, 16f, 62f, 16f);
            VerticalLayoutGroup vl = listObj.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 10f;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = true;

            PetRowView[] rows = new PetRowView[4];
            for (int i = 0; i < 4; i++)
                rows[i] = CreateParchmentPetRow(listObj.transform, i, spr, font);

            overlay.SetActive(false);

            PetRosterPanelView view = canvas.GetComponent<PetRosterPanelView>() ?? canvas.gameObject.AddComponent<PetRosterPanelView>();
            SerializedObject vSO = new SerializedObject(view);
            vSO.FindProperty("_panelRoot").objectReferenceValue = overlay;
            vSO.FindProperty("_headerTitleText").objectReferenceValue = headerTitle;
            vSO.FindProperty("_spBalanceText").objectReferenceValue = spText;
            vSO.FindProperty("_dismissButton").objectReferenceValue = dismissBtn;
            vSO.FindProperty("_closeButton").objectReferenceValue = closeBtn;
            SerializedProperty arr = vSO.FindProperty("_petRows");
            arr.arraySize = 4;
            for (int i = 0; i < 4; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = rows[i];
            vSO.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static PetRowView CreateParchmentPetRow(Transform parent, int index, UiSprites spr, TMP_FontAsset font)
        {
            GameObject row = CreateUIObject($"PetRow_{index + 1}", parent);
            Image bg = row.AddComponent<Image>();
            bg.sprite = spr.RoundedBox;
            bg.type = Image.Type.Sliced;
            bg.color = ParchmentRecess;
            bg.raycastTarget = false;

            Image icon = CreateImage("Icon", row.transform, null, Color.white);
            SetAnchorLeftMiddle(icon.rectTransform, new Vector2(56f, 56f), new Vector2(12f, 0f));
            icon.preserveAspect = true;

            TMP_Text title = CreateTMP("TitleText", row.transform, font, "Tên Pet", 16f, DarkInk, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            title.rectTransform.anchorMin = new Vector2(0f, 0.56f);
            title.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            title.rectTransform.offsetMin = new Vector2(80f, 0f);
            title.rectTransform.offsetMax = new Vector2(-176f, 0f);

            TMP_Text desc = CreateTMP("DescText", row.transform, font, "Mô tả", 13f, DarkInk, TextAlignmentOptions.TopLeft, FontStyles.Normal);
            desc.textWrappingMode = TextWrappingModes.Normal;
            desc.rectTransform.anchorMin = new Vector2(0f, 0.06f);
            desc.rectTransform.anchorMax = new Vector2(1f, 0.56f);
            desc.rectTransform.offsetMin = new Vector2(80f, 0f);
            desc.rectTransform.offsetMax = new Vector2(-176f, 0f);

            TMP_Text status = CreateTMP("StatusText", row.transform, font, "1000 SP", 13f, DarkInk, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            SetAnchorTopRight(status.rectTransform, new Vector2(156f, 24f), new Vector2(-12f, -6f));

            Button btn = CreateStyledButton("ActionButton", row.transform, spr.RoundedBox, GreenBtn, font, "Mua (1000 SP)", 14f, Color.white, out TMP_Text btnLbl);
            SetAnchorBottomRight(btn.GetComponent<RectTransform>(), new Vector2(156f, 38f), new Vector2(-12f, 8f));

            PetRowView rv = row.AddComponent<PetRowView>();
            SerializedObject rSO = new SerializedObject(rv);
            rSO.FindProperty("_iconImage").objectReferenceValue = icon;
            rSO.FindProperty("_titleText").objectReferenceValue = title;
            rSO.FindProperty("_descriptionText").objectReferenceValue = desc;
            rSO.FindProperty("_statusText").objectReferenceValue = status;
            rSO.FindProperty("_actionButton").objectReferenceValue = btn;
            rSO.FindProperty("_actionButtonBg").objectReferenceValue = btn.GetComponent<Image>();
            rSO.FindProperty("_actionButtonLabel").objectReferenceValue = btnLbl;
            rSO.ApplyModifiedPropertiesWithoutUndo();
            return rv;
        }

        // ==================== NỐI DÂY 7 PRESENTER TRÊN CANVAS 02_GAMEPLAY ====================

        private static void WireAllGameplayPresenters(
            Canvas canvas, SurvivalHudView survivalView, WorldStatusHudView worldView, DefenseCapView capView,
            HotbarView hotbarView, BackpackPanelView backpackView, CraftingPanelView craftingView,
            UpgradePanelView upgradeView, WaterPurifierPanelView purifierView,
            PausePanelView pauseView, GameOverPanelView gameOverView)
        {
            PlayerSurvivalController playerSurvival = Object.FindFirstObjectByType<PlayerSurvivalController>();
            PlayerInventoryController playerInv = Object.FindFirstObjectByType<PlayerInventoryController>();
            PlayerCraftingController playerCraft = Object.FindFirstObjectByType<PlayerCraftingController>();
            PlayerTargetSelector selector = Object.FindFirstObjectByType<PlayerTargetSelector>();
            TimeManager timeMgr = Object.FindFirstObjectByType<TimeManager>();
            WeatherManager weatherMgr = Object.FindFirstObjectByType<WeatherManager>();
            DefenseCapManager capMgr = Object.FindFirstObjectByType<DefenseCapManager>();
            WorldConfigSO worldConfig = FindFirstAsset<WorldConfigSO>();

            // 1. PausePresenter
            PausePresenter pausePres = canvas.GetComponent<PausePresenter>() ?? canvas.gameObject.AddComponent<PausePresenter>();
            SerializedObject ppSO = new SerializedObject(pausePres);
            ppSO.FindProperty("_view").objectReferenceValue = pauseView;
            ppSO.FindProperty("_gameOverView").objectReferenceValue = gameOverView;
            ppSO.FindProperty("_backpackView").objectReferenceValue = backpackView;
            ppSO.FindProperty("_craftingView").objectReferenceValue = craftingView;
            ppSO.FindProperty("_purifierView").objectReferenceValue = purifierView;
            ppSO.FindProperty("_upgradeView").objectReferenceValue = upgradeView;
            ppSO.ApplyModifiedPropertiesWithoutUndo();

            // 2. GameplayHudPresenter
            GameplayHudPresenter hudPres = canvas.GetComponent<GameplayHudPresenter>() ?? canvas.gameObject.AddComponent<GameplayHudPresenter>();
            SerializedObject hudSO = new SerializedObject(hudPres);
            hudSO.FindProperty("_survivalView").objectReferenceValue = survivalView;
            hudSO.FindProperty("_worldStatusView").objectReferenceValue = worldView;
            hudSO.FindProperty("_defenseCapView").objectReferenceValue = capView;
            hudSO.FindProperty("_pausePresenter").objectReferenceValue = pausePres;
            hudSO.FindProperty("_playerSurvival").objectReferenceValue = playerSurvival;
            hudSO.FindProperty("_timeManager").objectReferenceValue = timeMgr;
            hudSO.FindProperty("_weatherManager").objectReferenceValue = weatherMgr;
            hudSO.FindProperty("_defenseCapManager").objectReferenceValue = capMgr;
            hudSO.ApplyModifiedPropertiesWithoutUndo();

            // 3. BackpackPresenter
            BackpackPresenter bagPres = canvas.GetComponent<BackpackPresenter>() ?? canvas.gameObject.AddComponent<BackpackPresenter>();
            SerializedObject bagSO = new SerializedObject(bagPres);
            bagSO.FindProperty("_view").objectReferenceValue = backpackView;
            bagSO.FindProperty("_playerInventory").objectReferenceValue = playerInv;
            bagSO.FindProperty("_playerCrafting").objectReferenceValue = playerCraft;
            bagSO.ApplyModifiedPropertiesWithoutUndo();

            // 4. HotbarPresenter
            HotbarPresenter hotPres = canvas.GetComponent<HotbarPresenter>() ?? canvas.gameObject.AddComponent<HotbarPresenter>();
            SerializedObject hotSO = new SerializedObject(hotPres);
            hotSO.FindProperty("_view").objectReferenceValue = hotbarView;
            hotSO.FindProperty("_playerInventory").objectReferenceValue = playerInv;
            hotSO.FindProperty("_backpackPresenter").objectReferenceValue = bagPres;
            hotSO.ApplyModifiedPropertiesWithoutUndo();

            // 5. CraftingPresenter (Trạm T1-T4)
            CraftingPresenter craftPres = canvas.GetComponent<CraftingPresenter>() ?? canvas.gameObject.AddComponent<CraftingPresenter>();
            SerializedObject crSO = new SerializedObject(craftPres);
            crSO.FindProperty("_view").objectReferenceValue = craftingView;
            crSO.FindProperty("_playerCrafting").objectReferenceValue = playerCraft;
            crSO.FindProperty("_playerInventory").objectReferenceValue = playerInv;
            crSO.FindProperty("_targetSelector").objectReferenceValue = selector;
            crSO.ApplyModifiedPropertiesWithoutUndo();

            // 6. BuildingUpgradePresenter
            BuildingUpgradePresenter upgPres = canvas.GetComponent<BuildingUpgradePresenter>() ?? canvas.gameObject.AddComponent<BuildingUpgradePresenter>();
            SerializedObject upgSO = new SerializedObject(upgPres);
            upgSO.FindProperty("_view").objectReferenceValue = upgradeView;
            upgSO.FindProperty("_targetSelector").objectReferenceValue = selector;
            upgSO.FindProperty("_playerInventory").objectReferenceValue = playerInv;
            upgSO.ApplyModifiedPropertiesWithoutUndo();

            // 7. WaterPurifierPresenter
            WaterPurifierPresenter purPres = canvas.GetComponent<WaterPurifierPresenter>() ?? canvas.gameObject.AddComponent<WaterPurifierPresenter>();
            SerializedObject purSO = new SerializedObject(purPres);
            purSO.FindProperty("_view").objectReferenceValue = purifierView;
            purSO.FindProperty("_targetSelector").objectReferenceValue = selector;
            purSO.FindProperty("_playerInventory").objectReferenceValue = playerInv;
            purSO.FindProperty("_playerSurvival").objectReferenceValue = playerSurvival;
            purSO.ApplyModifiedPropertiesWithoutUndo();

            // 8. GameOverPresenter
            GameOverPresenter overPres = canvas.GetComponent<GameOverPresenter>() ?? canvas.gameObject.AddComponent<GameOverPresenter>();
            SerializedObject overSO = new SerializedObject(overPres);
            overSO.FindProperty("_view").objectReferenceValue = gameOverView;
            overSO.FindProperty("_pauseView").objectReferenceValue = pauseView;
            overSO.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            overSO.FindProperty("_timeManager").objectReferenceValue = timeMgr;
            overSO.FindProperty("_playerCrafting").objectReferenceValue = playerCraft;
            overSO.ApplyModifiedPropertiesWithoutUndo();
        }

        // ==================== TẠO Ô SLOT PHONG CÁCH ẢNH 2 & 4 ====================

        private static HotbarSlotView CreateMineSlot(
            Transform parent, string name, int index, UiSprites spr, TMP_FontAsset font,
            Color bgColor, bool showKeyNumber, float size)
        {
            GameObject slotObj = CreateUIObject(name, parent);
            slotObj.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);

            Image bg = slotObj.AddComponent<Image>();
            bg.sprite = spr.RoundedBox;
            bg.type = Image.Type.Sliced;
            bg.color = bgColor;
            bg.raycastTarget = true;

            Button btn = slotObj.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;

            // Khung 4 góc xanh dạ quang (Ảnh 2 & 4)
            Image border = CreateImage("SelectionBorder", slotObj.transform, spr.CornerBracket, LimeSelect);
            border.type = Image.Type.Sliced;
            SetStretchOffsets(border.rectTransform, -2f, -2f, -2f, -2f);
            border.enabled = false;

            Image icon = CreateImage("Icon", slotObj.transform, null, Color.white);
            SetStretchOffsets(icon.rectTransform, 10f, 10f, 10f, 10f);
            icon.preserveAspect = true;
            icon.enabled = false;

            TMP_Text fallback = CreateTMP("FallbackName", slotObj.transform, font, string.Empty, 12f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            fallback.textWrappingMode = TextWrappingModes.Normal;
            SetStretchOffsets(fallback.rectTransform, 4f, 4f, 12f, 12f);
            fallback.enabled = false;

            // Số lượng ở góc trên trái giống Ảnh 4
            TMP_Text qty = CreateTMP("QuantityText", slotObj.transform, font, string.Empty, 14f, Color.white, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            SetStretchOffsets(qty.rectTransform, 6f, 4f, 4f, 4f);

            TMP_Text keyNum = null;
            if (showKeyNumber)
            {
                keyNum = CreateTMP("KeyNumberText", slotObj.transform, font, (index + 1).ToString(), 12f, new Color(1f, 1f, 1f, 0.7f), TextAlignmentOptions.BottomRight, FontStyles.Bold);
                SetStretchOffsets(keyNum.rectTransform, 4f, 6f, 4f, 3f);
            }

            HotbarSlotView view = slotObj.AddComponent<HotbarSlotView>();
            SerializedObject sSO = new SerializedObject(view);
            sSO.FindProperty("_slotButton").objectReferenceValue = btn;
            sSO.FindProperty("_backgroundImage").objectReferenceValue = bg;
            sSO.FindProperty("_selectionBorder").objectReferenceValue = border;
            sSO.FindProperty("_iconImage").objectReferenceValue = icon;
            sSO.FindProperty("_keyNumberText").objectReferenceValue = keyNum;
            sSO.FindProperty("_quantityText").objectReferenceValue = qty;
            sSO.FindProperty("_fallbackNameText").objectReferenceValue = fallback;
            sSO.FindProperty("_normalBgColor").colorValue = bgColor;
            sSO.FindProperty("_selectedBgColor").colorValue = new Color(bgColor.r + 0.08f, bgColor.g + 0.08f, bgColor.b + 0.06f, Mathf.Min(1f, bgColor.a + 0.12f));
            sSO.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ==================== SINH BỘ SPRITE 2D PROCEDURAL SẮC NÉT ====================

        private static UiSprites GenerateAllUiSprites()
        {
            UiSprites s = new UiSprites();
            s.RoundedBox = MakeRoundedRectSprite(UiArtFolder + "/UI_RoundedBox.png", 64, 64, 12, Color.white, Color.white, 0, true);
            s.ParchmentPanel = MakeRoundedRectSprite(UiArtFolder + "/UI_Parchment.png", 96, 96, 12, ParchmentBg, ParchmentBorder, 5, true);
            s.PillBar = MakeRoundedRectSprite(UiArtFolder + "/UI_PillBar.png", 96, 48, 22, Color.white, Color.white, 0, true);
            s.CircleSolid = MakeCircleSprite(UiArtFolder + "/UI_CircleSolid.png", 96, fill: true, ringThickness: 0);
            s.CircleRing = MakeCircleSprite(UiArtFolder + "/UI_CircleRing.png", 96, fill: false, ringThickness: 5);
            s.SemiCircleBottom = MakeBottomSemiCircleSprite(UiArtFolder + "/UI_SemiCircleHP.png", 160, 80);
            s.CornerBracket = MakeCornerBracketSprite(UiArtFolder + "/UI_CornerBracket.png", 64, 16, 4);

            // Bộ Icon sắc nét
            s.IconTemp = MakeSimpleIcon(UiArtFolder + "/Icon_Temp.png", IconKind.Thermometer);
            s.IconHunger = MakeSimpleIcon(UiArtFolder + "/Icon_Hunger.png", IconKind.Cutlery);
            s.IconThirst = MakeSimpleIcon(UiArtFolder + "/Icon_Thirst.png", IconKind.Droplet);
            s.IconHygiene = MakeSimpleIcon(UiArtFolder + "/Icon_Hygiene.png", IconKind.Hygiene);
            s.IconBolt = MakeSimpleIcon(UiArtFolder + "/Icon_Bolt.png", IconKind.Bolt);
            s.IconSpCoin = MakeSimpleIcon(UiArtFolder + "/Icon_SpCoin.png", IconKind.Coin);
            s.IconBackpack = MakeSimpleIcon(UiArtFolder + "/Icon_Backpack.png", IconKind.Backpack);
            s.IconPause = MakeSimpleIcon(UiArtFolder + "/Icon_Pause.png", IconKind.Pause);
            s.IconPlay = MakeSimpleIcon(UiArtFolder + "/Icon_Play.png", IconKind.Play);
            s.IconMusic = MakeSimpleIcon(UiArtFolder + "/Icon_Music.png", IconKind.Music);
            s.IconSpeaker = MakeSimpleIcon(UiArtFolder + "/Icon_Speaker.png", IconKind.Speaker);
            s.IconHome = MakeSimpleIcon(UiArtFolder + "/Icon_Home.png", IconKind.Home);
            s.IconFloppy = MakeSimpleIcon(UiArtFolder + "/Icon_Floppy.png", IconKind.Floppy);
            s.IconRestart = MakeSimpleIcon(UiArtFolder + "/Icon_Restart.png", IconKind.Restart);
            s.IconTrash = MakeSimpleIcon(UiArtFolder + "/Icon_Trash.png", IconKind.Trash);
            s.IconPet = MakeSimpleIcon(UiArtFolder + "/Icon_Pet.png", IconKind.Pet);
            s.IconGear = MakeSimpleIcon(UiArtFolder + "/Icon_Gear.png", IconKind.Gear);
            s.IconArmor = MakeSimpleIcon(UiArtFolder + "/Icon_Armor.png", IconKind.Armor);
            s.IconShoes = MakeSimpleIcon(UiArtFolder + "/Icon_Shoes.png", IconKind.Shoes);
            s.PreviewPlayer = MakeSimpleIcon(UiArtFolder + "/Preview_PlayerChibi.png", IconKind.ChibiPlayer);
            return s;
        }

        private enum IconKind
        {
            Thermometer, Cutlery, Droplet, Hygiene, Bolt, Coin, Backpack,
            Pause, Play, Music, Speaker, Home, Floppy, Restart, Trash, Pet, Gear, Armor, Shoes, ChibiPlayer
        }

        private static Sprite MakeRoundedRectSprite(string path, int w, int h, int r, Color fill, Color border, int borderW, bool sliced)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(r - x, x - (w - 1 - r)));
                    float dy = Mathf.Max(0, Mathf.Max(r - y, y - (h - 1 - r)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > r) tex.SetPixel(x, y, Color.clear);
                    else if (borderW > 0 && (dist > r - borderW || x < borderW || x >= w - borderW || y < borderW || y >= h - borderW))
                        tex.SetPixel(x, y, border);
                    else tex.SetPixel(x, y, fill);
                }
            }
            tex.Apply();
            Vector4 slice = sliced ? new Vector4(r + 2, r + 2, r + 2, r + 2) : Vector4.zero;
            return SaveUiSprite(tex, path, slice);
        }

        private static Sprite MakeCircleSprite(string path, int size, bool fill, int ringThickness)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = (size - 1) * 0.5f;
            float r = c - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    bool inside = fill ? d <= r : (d <= r && d >= r - ringThickness);
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            return SaveUiSprite(tex, path, Vector4.zero);
        }

        private static Sprite MakeBottomSemiCircleSprite(string path, int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2((w - 1) * 0.5f, h - 1f);
            float r = (w - 2) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center);
                    tex.SetPixel(x, y, d <= r ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            return SaveUiSprite(tex, path, Vector4.zero);
        }

        private static Sprite MakeCornerBracketSprite(string path, int size, int arm, int thick)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool left = x < arm;
                    bool right = x >= size - arm;
                    bool bottom = y < arm;
                    bool top = y >= size - arm;
                    bool onEdge = x < thick || x >= size - thick || y < thick || y >= size - thick;
                    bool inCorner = (left || right) && (top || bottom);
                    tex.SetPixel(x, y, (inCorner && onEdge) ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            return SaveUiSprite(tex, path, new Vector4(arm + 2, arm + 2, arm + 2, arm + 2));
        }

        private static Sprite MakeSimpleIcon(string path, IconKind kind)
        {
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, EvaluateIconPixel(kind, x / (float)s, y / (float)s));

            tex.Apply();
            return SaveUiSprite(tex, path, Vector4.zero);
        }

        private static Color EvaluateIconPixel(IconKind kind, float u, float v)
        {
            float du = u - 0.5f;
            float dv = v - 0.5f;
            switch (kind)
            {
                case IconKind.Thermometer:
                    bool bulb = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.25f)) < 0.16f;
                    bool stem = Mathf.Abs(du) < 0.08f && v > 0.25f && v < 0.84f;
                    return (bulb || stem) ? Color.white : Color.clear;

                case IconKind.Cutlery:
                    bool leftDiag = Mathf.Abs((u - 0.5f) - (v - 0.5f)) < 0.07f && u > 0.22f && u < 0.78f;
                    bool rightDiag = Mathf.Abs((u - 0.5f) + (v - 0.5f)) < 0.07f && u > 0.22f && u < 0.78f;
                    return (leftDiag || rightDiag) ? Color.white : Color.clear;

                case IconKind.Droplet:
                    bool bot = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.36f)) < 0.22f;
                    bool tip = v >= 0.36f && v <= 0.82f && Mathf.Abs(du) < (0.82f - v) * 0.48f;
                    return (bot || tip) ? Color.white : Color.clear;

                case IconKind.Hygiene:
                    bool b1 = Mathf.Abs(du) < 0.28f && v > 0.18f && v < 0.36f;
                    bool b2 = Mathf.Abs(du) < 0.21f && v >= 0.36f && v < 0.54f;
                    bool b3 = Mathf.Abs(du) < 0.13f && v >= 0.54f && v < 0.70f;
                    bool tipH = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.73f)) < 0.09f;
                    return (b1 || b2 || b3 || tipH) ? Color.white : Color.clear;

                case IconKind.Bolt:
                    bool upper = v >= 0.45f && v <= 0.88f && u >= 0.35f + (0.88f - v) * -0.4f && u <= 0.62f + (0.88f - v) * -0.4f;
                    bool lower = v >= 0.12f && v <= 0.52f && u >= 0.42f - (v - 0.12f) * -0.4f && u <= 0.68f - (v - 0.12f) * -0.4f;
                    return (upper || lower) ? new Color(1f, 0.90f, 0.25f, 1f) : Color.clear;

                case IconKind.Coin:
                    float dc = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                    if (dc > 0.44f) return Color.clear;
                    if (dc > 0.36f) return new Color(0.84f, 0.56f, 0.06f, 1f);
                    return new Color(1f, 0.84f, 0.18f, 1f);

                case IconKind.Backpack:
                    bool body = u > 0.20f && u < 0.80f && v > 0.14f && v < 0.76f;
                    bool pocket = u > 0.30f && u < 0.70f && v > 0.20f && v < 0.46f;
                    bool handle = u > 0.34f && u < 0.66f && v >= 0.76f && v < 0.88f && (u < 0.42f || u > 0.58f || v > 0.81f);
                    if (pocket) return new Color(1f, 0.82f, 0.32f, 1f);
                    if (body || handle) return Color.white;
                    return Color.clear;

                case IconKind.Pause:
                    bool barL = u > 0.26f && u < 0.42f && v > 0.20f && v < 0.80f;
                    bool barR = u > 0.58f && u < 0.74f && v > 0.20f && v < 0.80f;
                    return (barL || barR) ? Color.white : Color.clear;

                case IconKind.Play:
                    bool tri = u >= 0.28f && u <= 0.78f && Mathf.Abs(dv) <= (0.78f - u) * 0.64f;
                    return tri ? Color.white : Color.clear;

                case IconKind.Music:
                    bool head = Vector2.Distance(new Vector2(u, v), new Vector2(0.38f, 0.28f)) < 0.13f;
                    bool pole = u > 0.46f && u < 0.56f && v > 0.28f && v < 0.80f;
                    bool flag = u >= 0.56f && u < 0.74f && v > 0.64f && v < 0.80f;
                    return (head || pole || flag) ? Color.white : Color.clear;

                case IconKind.Speaker:
                    bool box = u > 0.22f && u < 0.40f && v > 0.36f && v < 0.64f;
                    bool cone = u >= 0.40f && u < 0.62f && Mathf.Abs(dv) < 0.14f + (u - 0.40f) * 0.9f;
                    float dw = Vector2.Distance(new Vector2(u, v), new Vector2(0.58f, 0.5f));
                    bool wave = u > 0.66f && dw > 0.12f && dw < 0.22f && Mathf.Abs(dv) < 0.22f;
                    return (box || cone || wave) ? Color.white : Color.clear;

                case IconKind.Home:
                    bool roof = v >= 0.48f && v <= 0.84f && Mathf.Abs(du) <= (0.86f - v) * 1.1f;
                    bool wall = u > 0.24f && u < 0.76f && v > 0.16f && v < 0.52f;
                    bool door = u > 0.42f && u < 0.58f && v > 0.16f && v < 0.38f;
                    return ((roof || wall) && !door) ? Color.white : Color.clear;

                case IconKind.Floppy:
                    bool fBody = u > 0.16f && u < 0.84f && v > 0.16f && v < 0.84f;
                    bool label = u > 0.28f && u < 0.72f && v > 0.52f && v < 0.78f;
                    if (!fBody) return Color.clear;
                    return label ? Color.white : new Color(0.45f, 0.52f, 0.88f, 1f);

                case IconKind.Restart:
                    float dr = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                    bool arc = dr > 0.22f && dr < 0.36f && !(u > 0.52f && v > 0.56f);
                    bool arrow = u > 0.52f && u < 0.78f && v > 0.54f && v < 0.78f && (u + v < 1.38f);
                    return (arc || arrow) ? Color.white : Color.clear;

                case IconKind.Trash:
                    bool lid = u > 0.22f && u < 0.78f && v > 0.70f && v < 0.80f;
                    bool bin = u > 0.28f && u < 0.72f && v > 0.18f && v < 0.66f;
                    bool stripe = (Mathf.Abs(u - 0.42f) < 0.03f || Mathf.Abs(u - 0.58f) < 0.03f) && v > 0.26f && v < 0.58f;
                    return ((lid || bin) && !stripe) ? Color.white : Color.clear;

                case IconKind.Pet:
                    bool face = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.42f)) < 0.26f;
                    bool earL = Vector2.Distance(new Vector2(u, v), new Vector2(0.28f, 0.70f)) < 0.12f;
                    bool earR = Vector2.Distance(new Vector2(u, v), new Vector2(0.72f, 0.70f)) < 0.12f;
                    bool eye = Vector2.Distance(new Vector2(u, v), new Vector2(0.40f, 0.46f)) < 0.045f
                            || Vector2.Distance(new Vector2(u, v), new Vector2(0.60f, 0.46f)) < 0.045f;
                    if (eye) return new Color(0.18f, 0.34f, 0.52f, 1f);
                    return (face || earL || earR) ? Color.white : Color.clear;

                case IconKind.Gear:
                    float dg = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                    float ang = Mathf.Atan2(dv, du);
                    float tooth = Mathf.Sin(ang * 8f) * 0.06f;
                    return (dg < 0.34f + tooth && dg > 0.14f) ? Color.white : Color.clear;

                case IconKind.Armor:
                    bool torso = u > 0.26f && u < 0.74f && v > 0.18f && v < 0.78f;
                    bool sleeve = u > 0.16f && u < 0.84f && v > 0.54f && v < 0.78f;
                    bool neck = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.80f)) < 0.12f;
                    return ((torso || sleeve) && !neck) ? Color.white : Color.clear;

                case IconKind.Shoes:
                    bool bootL = (u > 0.18f && u < 0.44f && v > 0.24f && v < 0.68f) || (u > 0.14f && u < 0.46f && v > 0.20f && v < 0.36f);
                    bool bootR = (u > 0.56f && u < 0.82f && v > 0.24f && v < 0.68f) || (u > 0.54f && u < 0.86f && v > 0.20f && v < 0.36f);
                    return (bootL || bootR) ? Color.white : Color.clear;

                case IconKind.ChibiPlayer:
                    float dp = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.52f));
                    float handL = Vector2.Distance(new Vector2(u, v), new Vector2(0.18f, 0.42f));
                    float handR = Vector2.Distance(new Vector2(u, v), new Vector2(0.82f, 0.42f));
                    bool pEye = Vector2.Distance(new Vector2(u, v), new Vector2(0.40f, 0.56f)) < 0.055f
                             || Vector2.Distance(new Vector2(u, v), new Vector2(0.60f, 0.56f)) < 0.055f;
                    if (pEye) return new Color(0.14f, 0.14f, 0.18f, 1f);
                    if (dp < 0.30f) return dp > 0.26f ? new Color(0.45f, 0.32f, 0.20f, 1f) : new Color(0.98f, 0.84f, 0.66f, 1f);
                    if (handL < 0.10f || handR < 0.10f) return new Color(0.96f, 0.80f, 0.60f, 1f);
                    return Color.clear;

                default:
                    return Color.clear;
            }
        }

        private static Sprite SaveUiSprite(Texture2D tex, string path, Vector4 border)
        {
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spriteBorder = border;
                imp.filterMode = FilterMode.Bilinear;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ==================== TIỆN ÍCH UI & SCENE ====================

        private static void ConfigureBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
            string[] paths = { BootstrapPath, MainMenuPath, GameplayPath };
            foreach (string p in paths)
                if (File.Exists(p)) scenes.Add(new EditorBuildSettingsScene(p, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static Scene OpenOrCreateScene(string path)
        {
            if (File.Exists(path)) return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            Scene s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(s, path);
            return s;
        }

        private static void EnsureNewInputEventSystem()
        {
            EventSystem es = Object.FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                GameObject go = new GameObject("EventSystem");
                go.AddComponent<EventSystem>();
                go.AddComponent<InputSystemUIInputModule>();
            }
            else if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                StandaloneInputModule oldMod = es.GetComponent<StandaloneInputModule>();
                if (oldMod != null) Object.DestroyImmediate(oldMod);
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private static void EnsureAudioManager()
        {
            AudioManager mgr = Object.FindFirstObjectByType<AudioManager>();
            if (mgr == null) mgr = new GameObject("AudioManager").AddComponent<AudioManager>();
            AudioConfigSO cfg = FindFirstAsset<AudioConfigSO>();
            if (cfg != null)
            {
                SerializedObject so = new SerializedObject(mgr);
                so.FindProperty("_audioConfig").objectReferenceValue = cfg;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static Canvas Ensure1080pCanvas(string name)
        {
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject go = new GameObject(name);
                go.layer = LayerMask.NameToLayer("UI");
                canvas = go.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>() ?? canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            if (canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static void ClearAllChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(parent.GetChild(i).gameObject);
        }

        private static GameObject CreateParchmentBox(string name, Transform parent, Sprite parchmentSpr, Vector2 size)
        {
            GameObject go = CreateUIObject(name, parent);
            go.GetComponent<RectTransform>().sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = parchmentSpr;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = true;
            return go;
        }

        private static GameObject CreateParchmentOverlay(string name, Transform parent, Sprite parchmentSpr, Vector2 boxSize, out GameObject box)
        {
            GameObject overlay = CreateUIObject(name, parent);
            SetStretchOffsets(overlay.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            Image dim = overlay.AddComponent<Image>();
            dim.color = DimOverlay;
            dim.raycastTarget = true;

            box = CreateParchmentBox("ContentBox", overlay.transform, parchmentSpr, boxSize);
            SetAnchorCenter(box.GetComponent<RectTransform>(), boxSize, Vector2.zero);
            return overlay;
        }

        private static Slider CreateParchmentVolumeRow(Transform parent, string name, string label, float yOffset, TMP_FontAsset font, out TMP_Text valueText)
        {
            GameObject row = CreateUIObject(name, parent);
            SetTopStretch(row.GetComponent<RectTransform>(), 28f, 28f, yOffset, 42f);

            TMP_Text lbl = CreateTMP("Label", row.transform, font, label, 17f, DarkInk, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            SetAnchorLeftMiddle(lbl.rectTransform, new Vector2(160f, 36f), Vector2.zero);

            GameObject slObj = CreateUIObject("Slider", row.transform);
            RectTransform rt = slObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.offsetMin = new Vector2(166f, -12f);
            rt.offsetMax = new Vector2(-66f, 12f);

            Slider sl = slObj.AddComponent<Slider>();
            sl.minValue = 0f;
            sl.maxValue = 1f;
            sl.value = 0.8f;

            GameObject bg = CreateUIObject("Bg", slObj.transform);
            SetStretchOffsets(bg.GetComponent<RectTransform>(), 0f, 0f, 6f, 6f);
            bg.AddComponent<Image>().color = ParchmentSlot;

            GameObject fillArea = CreateUIObject("FillArea", slObj.transform);
            SetStretchOffsets(fillArea.GetComponent<RectTransform>(), 0f, 0f, 6f, 6f);
            GameObject fill = CreateUIObject("Fill", fillArea.transform);
            SetStretchOffsets(fill.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            fill.AddComponent<Image>().color = GreenBtn;

            GameObject handleArea = CreateUIObject("HandleArea", slObj.transform);
            SetStretchOffsets(handleArea.GetComponent<RectTransform>(), 10f, 10f, 0f, 0f);
            GameObject handle = CreateUIObject("Handle", handleArea.transform);
            handle.GetComponent<RectTransform>().sizeDelta = new Vector2(22f, 26f);
            Image hImg = handle.AddComponent<Image>();
            hImg.color = GoldBtn;

            sl.fillRect = fill.GetComponent<RectTransform>();
            sl.handleRect = handle.GetComponent<RectTransform>();
            sl.targetGraphic = hImg;

            valueText = CreateTMP("Value", row.transform, font, "80%", 16f, DarkInk, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            SetAnchorRightMiddle(valueText.rectTransform, new Vector2(58f, 36f), Vector2.zero);
            return sl;
        }

        private static Button CreateStyledButton(string name, Transform parent, Sprite bgSpr, Color bgColor, TMP_FontAsset font, string label, float fontSize, Color textColor, out TMP_Text lbl)
        {
            GameObject go = CreateUIObject(name, parent);
            Image img = go.AddComponent<Image>();
            img.sprite = bgSpr;
            img.type = Image.Type.Sliced;
            img.color = bgColor;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            lbl = CreateTMP("Label", go.transform, font, label, fontSize, textColor, TextAlignmentOptions.Center, FontStyles.Bold);
            SetStretchOffsets(lbl.rectTransform, 6f, 6f, 2f, 2f);
            return btn;
        }

        private static Button CreateIconSquareButton(string name, Transform parent, Sprite bgSpr, Color bgColor, Sprite iconSpr, Vector2 size)
        {
            GameObject go = CreateUIObject(name, parent);
            go.GetComponent<RectTransform>().sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = bgSpr;
            img.type = Image.Type.Sliced;
            img.color = bgColor;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            if (iconSpr != null)
            {
                float iconSide = Mathf.Floor(Mathf.Min(size.x, size.y) * 0.62f / 2f) * 2f;
                Image ic = CreateImage("Icon", go.transform, iconSpr, Color.white);
                SetAnchorCenter(ic.rectTransform, new Vector2(iconSide, iconSide), Vector2.zero);
            }
            return btn;
        }

        private static Button CreateCircleIconButton(string name, Transform parent, Sprite circleSpr, Sprite ringSpr, Color fillColor, Sprite iconSpr, string fallbackText, TMP_FontAsset font, float size)
        {
            GameObject go = CreateUIObject(name, parent);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);
            Image bg = go.AddComponent<Image>();
            bg.sprite = circleSpr;
            bg.color = fillColor;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;

            Image ring = CreateImage("Ring", go.transform, ringSpr, Color.white);
            SetStretchOffsets(ring.rectTransform, 0f, 0f, 0f, 0f);

            if (iconSpr != null)
            {
                float icSide = Mathf.Floor(size * 0.56f / 2f) * 2f;
                Image ic = CreateImage("Icon", go.transform, iconSpr, Color.white);
                SetAnchorCenter(ic.rectTransform, new Vector2(icSide, icSide), Vector2.zero);
            }
            else if (!string.IsNullOrEmpty(fallbackText))
            {
                TMP_Text t = CreateTMP("Glyph", go.transform, font, fallbackText, size * 0.48f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
                SetStretchOffsets(t.rectTransform, 0f, 0f, 0f, 0f);
            }
            return btn;
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
        {
            GameObject go = CreateUIObject(name, parent);
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return go;
        }

        private static TMP_Text CreateTMP(string name, Transform parent, TMP_FontAsset font, string text, float fontSize, Color color, TextAlignmentOptions alignment, FontStyles style)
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

        private static List<PetDataSO> FindCanonicalLobbyPets()
        {
            string[] names = { "Pet_Miner", "Pet_Lucky", "Pet_Mechanic", "Pet_Combat" };
            List<PetDataSO> res = new List<PetDataSO>();
            foreach (string n in names)
            {
                PetDataSO p = AssetDatabase.LoadAssetAtPath<PetDataSO>($"Assets/_Project/ScriptableObjects/Pets/{n}.asset");
                if (p != null) res.Add(p);
            }
            return res;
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

        private static T FindFirstAsset<T>() where T : Object
        {
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        private static void EnsureFolder(string path)
        {
            if (!Directory.Exists(path)) { Directory.CreateDirectory(path); AssetDatabase.Refresh(); }
        }

        private static void SetAnchorCenter(RectTransform rt, Vector2 size, Vector2 pos) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = size; rt.anchoredPosition = pos; }
        private static void SetAnchorTopCenter(RectTransform rt, Vector2 size, Vector2 pos) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f); rt.sizeDelta = size; rt.anchoredPosition = pos; }
        private static void SetAnchorBottomCenter(RectTransform rt, Vector2 size, Vector2 pos) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f); rt.sizeDelta = size; rt.anchoredPosition = pos; }
        private static void SetAnchorTopLeft(RectTransform rt, Vector2 size, Vector2 pos) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f); rt.sizeDelta = size; rt.anchoredPosition = pos; }
        private static void SetAnchorTopRight(RectTransform rt, Vector2 size, Vector2 pos) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f); rt.sizeDelta = size; rt.anchoredPosition = pos; }
        private static void SetAnchorBottomLeft(RectTransform rt, Vector2 size, Vector2 pos) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0f); rt.sizeDelta = size; rt.anchoredPosition = pos; }
        private static void SetAnchorBottomRight(RectTransform rt, Vector2 size, Vector2 pos) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f); rt.sizeDelta = size; rt.anchoredPosition = pos; }
        private static void SetAnchorLeftMiddle(RectTransform rt, Vector2 size, Vector2 pos) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f); rt.sizeDelta = size; rt.anchoredPosition = pos; }
        private static void SetAnchorRightMiddle(RectTransform rt, Vector2 size, Vector2 pos) { rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0.5f); rt.sizeDelta = size; rt.anchoredPosition = pos; }
        private static void SetTopStretch(RectTransform rt, float l, float r, float y, float h) { rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 1f); rt.anchoredPosition = new Vector2((l - r) * 0.5f, y); rt.sizeDelta = new Vector2(-(l + r), h); }
        private static void SetStretchOffsets(RectTransform rt, float l, float r, float t, float b) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t); }
    }
}
