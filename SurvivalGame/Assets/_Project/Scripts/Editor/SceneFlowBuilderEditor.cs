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
using SurvivalGame.Systems.Audio;
using SurvivalGame.Systems.SceneFlow;
using SurvivalGame.Systems.Time;
using SurvivalGame.UI;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click cho Bước 12.1:
    /// 1) Đăng ký đủ 3 Scene (00_Bootstrap, 01_MainMenu, 02_Gameplay) vào Build Settings.
    /// 2) Dựng 00_Bootstrap với BootstrapLoader.
    /// 3) Dựng trọn bộ 01_MainMenu (UI 1080p kích thước chẵn, Shop Pet 1.000 SP, Cài đặt âm lượng, AudioManager).
    /// 4) Dựng PausePanel & GameOverPanel (UI 1080p kích thước chẵn) trên Canvas của 02_Gameplay và nối dây MVP.
    /// </summary>
    public static class SceneFlowBuilderEditor
    {
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string BootstrapPath = ScenesFolder + "/00_Bootstrap.unity";
        private const string MainMenuPath = ScenesFolder + "/01_MainMenu.unity";
        private const string GameplayPath = ScenesFolder + "/02_Gameplay.unity";

        private static readonly Color DimOverlayColor = new Color(0.03f, 0.04f, 0.06f, 0.76f);
        private static readonly Color PanelBgColor = new Color(0.09f, 0.11f, 0.15f, 0.96f);
        private static readonly Color CardBgColor = new Color(0.14f, 0.16f, 0.22f, 0.96f);
        private static readonly Color PrimaryGreen = new Color(0.20f, 0.54f, 0.32f, 1f);
        private static readonly Color AccentBlue = new Color(0.22f, 0.44f, 0.68f, 1f);
        private static readonly Color AccentAmber = new Color(0.72f, 0.48f, 0.14f, 1f);
        private static readonly Color DangerRed = new Color(0.66f, 0.22f, 0.22f, 1f);
        private static readonly Color NeutralSlate = new Color(0.26f, 0.29f, 0.36f, 1f);

        [MenuItem("SurvivalGame/Step 12.1 Setup/Chạy trọn bộ Setup Bước 12.1 (Cả 3 Scene & Build Settings)")]
        public static void RunFullStep121Setup()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            string originalScenePath = SceneManager.GetActiveScene().path;
            EnsureFolder(ScenesFolder);

            // 0. Đảm bảo thông số Zero-Hardcode (1.000 SP/Pet & 10 SP/ngày sống sót)
            EnsureZeroHardcodeDefaults();

            // 1. Dựng 00_Bootstrap
            BuildBootstrapScene();

            // 2. Dựng 01_MainMenu
            BuildMainMenuScene();

            // 3. Dựng PausePanel & GameOverPanel trong 02_Gameplay
            BuildGameplayOverlays();

            // 4. Đăng ký đủ 3 Scene vào Build Settings theo đúng thứ tự 0 -> 1 -> 2
            ConfigureBuildSettings();

            // Quay lại Scene gốc hoặc 01_MainMenu
            string returnPath = !string.IsNullOrEmpty(originalScenePath) && File.Exists(originalScenePath)
                ? originalScenePath
                : MainMenuPath;
            EditorSceneManager.OpenScene(returnPath, OpenSceneMode.Single);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Step 12.1 Builder] Hoàn tất! Đã cấu hình 00_Bootstrap, 01_MainMenu (Shop Pet 1.000 SP), Pause & Game Over trong 02_Gameplay và Build Settings!");
        }

        private static void EnsureZeroHardcodeDefaults()
        {
            WorldConfigSO worldConfig = FindFirstAsset<WorldConfigSO>();
            if (worldConfig != null)
            {
                worldConfig.dawnHour = 5;
                if (worldConfig.survivalSpRewardPerDay <= 0)
                    worldConfig.survivalSpRewardPerDay = 10;
                EditorUtility.SetDirty(worldConfig);
            }

            List<PetDataSO> pets = FindCanonicalLobbyPets();
            foreach (PetDataSO pet in pets)
            {
                if (pet.unlockSpCost != 1000)
                {
                    pet.unlockSpCost = 1000;
                    EditorUtility.SetDirty(pet);
                }
            }
        }

        // ==================== 1. SCENE 00_BOOTSTRAP ====================

        private static void BuildBootstrapScene()
        {
            Scene scene = OpenOrCreateScene(BootstrapPath);

            BootstrapLoader loader = Object.FindFirstObjectByType<BootstrapLoader>();
            if (loader == null)
            {
                GameObject go = new GameObject("BootstrapLoader");
                go.AddComponent<BootstrapLoader>();
            }

            EditorSceneManager.SaveScene(scene, BootstrapPath);
        }

        // ==================== 2. SCENE 01_MAINMENU ====================

        private static void BuildMainMenuScene()
        {
            Scene scene = OpenOrCreateScene(MainMenuPath);

            // Đảm bảo có Camera nền tối sạch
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
            cam.backgroundColor = new Color(0.06f, 0.08f, 0.12f, 1f);

            // EventSystem dùng New Input System
            EnsureNewInputEventSystem();

            // Gắn AudioManager với AudioConfig_Default để phát BGM_MainMenu & chỉnh Volume
            AudioManager audioMgr = Object.FindFirstObjectByType<AudioManager>();
            if (audioMgr == null)
            {
                GameObject audioObj = new GameObject("AudioManager");
                audioMgr = audioObj.AddComponent<AudioManager>();
            }
            AudioConfigSO audioConfig = FindFirstAsset<AudioConfigSO>();
            if (audioConfig != null)
            {
                SerializedObject audioSO = new SerializedObject(audioMgr);
                audioSO.FindProperty("_audioConfig").objectReferenceValue = audioConfig;
                audioSO.ApplyModifiedPropertiesWithoutUndo();
            }

            // Canvas chuẩn 1920x1080
            Canvas canvas = Ensure1080pCanvas("MainMenuCanvas");
            TMP_FontAsset uiFont = FindProjectVietnameseFont();

            DestroyChildIfExists(canvas.transform, "MainMenuRoot");
            DestroyChildIfExists(canvas.transform, "SettingsPanel");
            DestroyChildIfExists(canvas.transform, "PetRosterPanel");

            // --- Khung Menu Chính (kích thước chẵn: 560 x 540) ---
            GameObject menuRoot = CreateUIObject("MainMenuRoot", canvas.transform);
            SetAnchorCenter(menuRoot.GetComponent<RectTransform>(), new Vector2(560f, 540f), Vector2.zero);
            Image menuBg = menuRoot.AddComponent<Image>();
            menuBg.color = PanelBgColor;

            TMP_Text gameTitle = CreateTMP("GameTitleText", menuRoot.transform, uiFont, "SURVIVAL GAME", 36f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetTopStretch(gameTitle.rectTransform, 24f, 24f, -24f, 48f);

            TMP_Text spBalanceText = CreateTMP("SPBalanceText", menuRoot.transform, uiFont, "Ví Điểm Sinh Tồn (SP): 0", 18f, new Color(1f, 0.88f, 0.4f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetTopStretch(spBalanceText.rectTransform, 24f, 24f, -84f, 30f);

            TMP_Text petSummaryText = CreateTMP("SelectedPetSummaryText", menuRoot.transform, uiFont, "Loadout Thú cưng (0/1): Chưa chọn", 16f, new Color(0.76f, 0.88f, 1f), TextAlignmentOptions.Center, FontStyles.Normal);
            SetTopStretch(petSummaryText.rectTransform, 24f, 24f, -118f, 28f);

            // Cột 5 nút chính (padding & spacing chẵn)
            GameObject btnCol = CreateUIObject("ButtonsColumn", menuRoot.transform);
            SetStretchOffsets(btnCol.GetComponent<RectTransform>(), 60f, 60f, 166f, 28f);
            VerticalLayoutGroup colLayout = btnCol.AddComponent<VerticalLayoutGroup>();
            colLayout.spacing = 14f;
            colLayout.childControlWidth = true;
            colLayout.childControlHeight = true;
            colLayout.childForceExpandWidth = true;
            colLayout.childForceExpandHeight = true;

            Button playBtn = CreateButton("PlayButton", btnCol.transform, uiFont, "Chơi mới", 20f, PrimaryGreen, out _);
            Button continueBtn = CreateButton("ContinueButton", btnCol.transform, uiFont, "Tiếp tục (Bước 12.2)", 18f, NeutralSlate, out _);
            Button petShopBtn = CreateButton("PetShopButton", btnCol.transform, uiFont, "Cửa hàng Thú cưng & Loadout", 18f, AccentAmber, out _);
            Button settingsBtn = CreateButton("SettingsButton", btnCol.transform, uiFont, "Cài đặt Âm lượng", 18f, AccentBlue, out _);
            Button quitBtn = CreateButton("QuitButton", btnCol.transform, uiFont, "Thoát game", 18f, DangerRed, out _);

            // --- Bảng Cài đặt Âm lượng (nền che toàn màn hình + khung 520 x 340) ---
            GameObject settingsOverlay = CreateOverlayPanel("SettingsPanel", canvas.transform, new Vector2(520f, 340f), out GameObject settingsBox);
            TMP_Text settingsTitle = CreateTMP("TitleText", settingsBox.transform, uiFont, "CÀI ĐẶT ÂM LƯỢNG", 22f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetTopStretch(settingsTitle.rectTransform, 20f, 20f, -18f, 36f);

            Slider masterSlider = CreateVolumeRow(settingsBox.transform, "MasterRow", "Tổng (Master)", -76f, uiFont, out TMP_Text masterVal);
            Slider bgmSlider = CreateVolumeRow(settingsBox.transform, "BgmRow", "Nhạc nền (BGM)", -134f, uiFont, out TMP_Text bgmVal);
            Slider sfxSlider = CreateVolumeRow(settingsBox.transform, "SfxRow", "Hiệu ứng (SFX)", -192f, uiFont, out TMP_Text sfxVal);

            Button closeSettingsBtn = CreateButton("CloseSettingsButton", settingsBox.transform, uiFont, "Đóng", 18f, DangerRed, out _);
            RectTransform closeSetRt = closeSettingsBtn.GetComponent<RectTransform>();
            closeSetRt.anchorMin = new Vector2(0.5f, 0f);
            closeSetRt.anchorMax = new Vector2(0.5f, 0f);
            closeSetRt.pivot = new Vector2(0.5f, 0f);
            closeSetRt.anchoredPosition = new Vector2(0f, 24f);
            closeSetRt.sizeDelta = new Vector2(180f, 44f);
            settingsOverlay.SetActive(false);

            // --- Bảng Cửa hàng Thú cưng & Loadout 1/1 (640 x 460 chẵn) ---
            PetRosterPanelView petShopView = BuildLobbyPetShopPanel(canvas, uiFont);

            // --- Gắn MainMenuView & MainMenuPresenter ---
            MainMenuView menuView = canvas.GetComponent<MainMenuView>() ?? canvas.gameObject.AddComponent<MainMenuView>();
            SerializedObject viewSO = new SerializedObject(menuView);
            viewSO.FindProperty("_spBalanceText").objectReferenceValue = spBalanceText;
            viewSO.FindProperty("_selectedPetSummaryText").objectReferenceValue = petSummaryText;
            viewSO.FindProperty("_playButton").objectReferenceValue = playBtn;
            viewSO.FindProperty("_continueButton").objectReferenceValue = continueBtn;
            viewSO.FindProperty("_petShopButton").objectReferenceValue = petShopBtn;
            viewSO.FindProperty("_settingsButton").objectReferenceValue = settingsBtn;
            viewSO.FindProperty("_quitButton").objectReferenceValue = quitBtn;
            viewSO.FindProperty("_settingsPanelRoot").objectReferenceValue = settingsOverlay;
            viewSO.FindProperty("_masterSlider").objectReferenceValue = masterSlider;
            viewSO.FindProperty("_masterValueText").objectReferenceValue = masterVal;
            viewSO.FindProperty("_bgmSlider").objectReferenceValue = bgmSlider;
            viewSO.FindProperty("_bgmValueText").objectReferenceValue = bgmVal;
            viewSO.FindProperty("_sfxSlider").objectReferenceValue = sfxSlider;
            viewSO.FindProperty("_sfxValueText").objectReferenceValue = sfxVal;
            viewSO.FindProperty("_closeSettingsButton").objectReferenceValue = closeSettingsBtn;
            viewSO.ApplyModifiedPropertiesWithoutUndo();

            MainMenuPresenter presenter = canvas.GetComponent<MainMenuPresenter>() ?? canvas.gameObject.AddComponent<MainMenuPresenter>();
            List<PetDataSO> lobbyPets = FindCanonicalLobbyPets();
            SerializedObject presSO = new SerializedObject(presenter);
            presSO.FindProperty("_menuView").objectReferenceValue = menuView;
            presSO.FindProperty("_petShopView").objectReferenceValue = petShopView;
            SerializedProperty petsProp = presSO.FindProperty("_lobbyPets");
            petsProp.arraySize = lobbyPets.Count;
            for (int i = 0; i < lobbyPets.Count; i++)
                petsProp.GetArrayElementAtIndex(i).objectReferenceValue = lobbyPets[i];
            presSO.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, MainMenuPath);
        }

        private static PetRosterPanelView BuildLobbyPetShopPanel(Canvas canvas, TMP_FontAsset uiFont)
        {
            GameObject overlay = CreateOverlayPanel("PetRosterPanel", canvas.transform, new Vector2(660f, 460f), out GameObject box);

            GameObject headerRow = CreateUIObject("HeaderRow", box.transform);
            SetTopStretch(headerRow.GetComponent<RectTransform>(), 16f, 16f, -12f, 38f);

            TMP_Text headerTitle = CreateTMP("HeaderTitleText", headerRow.transform, uiFont, "CỬA HÀNG THÚ CƯNG (0/1)", 16f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            SetStretchOffsets(headerTitle.rectTransform, 4f, 268f, 0f, 0f);

            TMP_Text spText = CreateTMP("SPBalanceText", headerRow.transform, uiFont, "SP: 0", 16f, new Color(1f, 0.88f, 0.4f), TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            SetRightAnchored(spText.rectTransform, -172f, 0f, 92f, 32f);

            Button dismissBtn = CreateButton("DismissButton", headerRow.transform, uiFont, "Bỏ chọn", 14f, AccentAmber, out _);
            SetRightAnchored(dismissBtn.GetComponent<RectTransform>(), -82f, 0f, 82f, 32f);

            Button closeBtn = CreateButton("CloseButton", headerRow.transform, uiFont, "Đóng", 14f, DangerRed, out _);
            SetRightAnchored(closeBtn.GetComponent<RectTransform>(), 0f, 0f, 74f, 32f);

            GameObject listObj = CreateUIObject("PetListContainer", box.transform);
            SetStretchOffsets(listObj.GetComponent<RectTransform>(), 16f, 16f, 58f, 16f);
            VerticalLayoutGroup vLayout = listObj.AddComponent<VerticalLayoutGroup>();
            vLayout.spacing = 10f;
            vLayout.childControlWidth = true;
            vLayout.childControlHeight = true;
            vLayout.childForceExpandWidth = true;
            vLayout.childForceExpandHeight = true;

            PetRowView[] rows = new PetRowView[4];
            for (int i = 0; i < 4; i++)
                rows[i] = CreatePetShopRow(listObj.transform, i, uiFont);

            overlay.SetActive(false);

            PetRosterPanelView view = canvas.GetComponent<PetRosterPanelView>() ?? canvas.gameObject.AddComponent<PetRosterPanelView>();
            SerializedObject viewSO = new SerializedObject(view);
            viewSO.FindProperty("_panelRoot").objectReferenceValue = overlay;
            viewSO.FindProperty("_headerTitleText").objectReferenceValue = headerTitle;
            viewSO.FindProperty("_spBalanceText").objectReferenceValue = spText;
            viewSO.FindProperty("_dismissButton").objectReferenceValue = dismissBtn;
            viewSO.FindProperty("_closeButton").objectReferenceValue = closeBtn;

            SerializedProperty rowsProp = viewSO.FindProperty("_petRows");
            rowsProp.arraySize = 4;
            for (int i = 0; i < 4; i++)
                rowsProp.GetArrayElementAtIndex(i).objectReferenceValue = rows[i];

            viewSO.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static PetRowView CreatePetShopRow(Transform parent, int index, TMP_FontAsset uiFont)
        {
            GameObject rowObj = CreateUIObject($"PetRow_{index + 1}", parent);
            Image bg = rowObj.AddComponent<Image>();
            bg.color = CardBgColor;
            bg.raycastTarget = false;

            GameObject iconObj = CreateUIObject("Icon", rowObj.transform);
            RectTransform iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(12f, 0f);
            iconRt.sizeDelta = new Vector2(56f, 56f);
            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            TMP_Text titleText = CreateTMP("TitleText", rowObj.transform, uiFont, "Tên Pet", 16f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            titleText.rectTransform.anchorMin = new Vector2(0f, 0.56f);
            titleText.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            titleText.rectTransform.offsetMin = new Vector2(80f, 0f);
            titleText.rectTransform.offsetMax = new Vector2(-176f, 0f);

            TMP_Text descText = CreateTMP("DescText", rowObj.transform, uiFont, "Mô tả kỹ năng", 13f, new Color(0.84f, 0.88f, 0.94f), TextAlignmentOptions.TopLeft, FontStyles.Normal);
            descText.textWrappingMode = TextWrappingModes.Normal;
            descText.rectTransform.anchorMin = new Vector2(0f, 0.06f);
            descText.rectTransform.anchorMax = new Vector2(1f, 0.56f);
            descText.rectTransform.offsetMin = new Vector2(80f, 0f);
            descText.rectTransform.offsetMax = new Vector2(-176f, 0f);

            TMP_Text statusText = CreateTMP("StatusText", rowObj.transform, uiFont, "Giá: 1000 SP", 13f, Color.white, TextAlignmentOptions.MidlineRight, FontStyles.Normal);
            RectTransform stRt = statusText.rectTransform;
            stRt.anchorMin = new Vector2(1f, 1f);
            stRt.anchorMax = new Vector2(1f, 1f);
            stRt.pivot = new Vector2(1f, 1f);
            stRt.anchoredPosition = new Vector2(-12f, -6f);
            stRt.sizeDelta = new Vector2(156f, 24f);

            Button actionBtn = CreateButton("ActionButton", rowObj.transform, uiFont, "Mua (1000 SP)", 13f, PrimaryGreen, out TMP_Text btnLabel);
            RectTransform btnRt = actionBtn.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(1f, 0f);
            btnRt.anchorMax = new Vector2(1f, 0f);
            btnRt.pivot = new Vector2(1f, 0f);
            btnRt.anchoredPosition = new Vector2(-12f, 8f);
            btnRt.sizeDelta = new Vector2(156f, 36f);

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

        // ==================== 3. PAUSE & GAME OVER TRONG 02_GAMEPLAY ====================

        private static void BuildGameplayOverlays()
        {
            if (!File.Exists(GameplayPath))
            {
                Debug.LogWarning($"[Step 12.1 Builder] Không tìm thấy {GameplayPath}!");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(GameplayPath, OpenSceneMode.Single);
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogWarning("[Step 12.1 Builder] Không tìm thấy Canvas trong 02_Gameplay!");
                return;
            }

            TMP_FontAsset uiFont = FindPreferredFont(canvas);
            DestroyChildIfExists(canvas.transform, "PausePanel");
            DestroyChildIfExists(canvas.transform, "GameOverPanel");

            // --- PausePanel (nền mờ chặn click + khung chẵn 520 x 460) ---
            GameObject pauseOverlay = CreateOverlayPanel("PausePanel", canvas.transform, new Vector2(520f, 460f), out GameObject pauseBox);
            TMP_Text pauseTitle = CreateTMP("TitleText", pauseBox.transform, uiFont, "TẠM DỪNG (PAUSE)", 24f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetTopStretch(pauseTitle.rectTransform, 20f, 20f, -18f, 38f);

            Slider pMaster = CreateVolumeRow(pauseBox.transform, "MasterRow", "Tổng (Master)", -74f, uiFont, out TMP_Text pMasterVal);
            Slider pBgm = CreateVolumeRow(pauseBox.transform, "BgmRow", "Nhạc nền (BGM)", -130f, uiFont, out TMP_Text pBgmVal);
            Slider pSfx = CreateVolumeRow(pauseBox.transform, "SfxRow", "Hiệu ứng (SFX)", -186f, uiFont, out TMP_Text pSfxVal);

            GameObject pauseBtns = CreateUIObject("PauseButtons", pauseBox.transform);
            SetStretchOffsets(pauseBtns.GetComponent<RectTransform>(), 56f, 56f, 248f, 24f);
            VerticalLayoutGroup pLayout = pauseBtns.AddComponent<VerticalLayoutGroup>();
            pLayout.spacing = 12f;
            pLayout.childControlWidth = true;
            pLayout.childControlHeight = true;
            pLayout.childForceExpandWidth = true;
            pLayout.childForceExpandHeight = true;

            Button resumeBtn = CreateButton("ResumeButton", pauseBtns.transform, uiFont, "Tiếp tục chơi", 18f, PrimaryGreen, out _);
            Button manualSaveBtn = CreateButton("ManualSaveButton", pauseBtns.transform, uiFont, "Lưu tay (Bước 12.2)", 16f, NeutralSlate, out _);
            Button pauseMenuBtn = CreateButton("MainMenuButton", pauseBtns.transform, uiFont, "Về Menu Chính", 18f, DangerRed, out _);
            pauseOverlay.SetActive(false);

            // --- GameOverPanel (nền mờ chặn click + khung chẵn 540 x 380) ---
            GameObject overOverlay = CreateOverlayPanel("GameOverPanel", canvas.transform, new Vector2(540f, 380f), out GameObject overBox);
            TMP_Text overTitle = CreateTMP("TitleText", overBox.transform, uiFont, "BẠN ĐÃ GỤC NGÃ", 28f, new Color(1f, 0.36f, 0.36f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetTopStretch(overTitle.rectTransform, 20f, 20f, -22f, 44f);

            TMP_Text overStats = CreateTMP("StatsSummaryText", overBox.transform, uiFont, "Ngày đạt được: Ngày 1\nZombie đã tiêu diệt: 0", 17f, Color.white, TextAlignmentOptions.Center, FontStyles.Normal);
            SetTopStretch(overStats.rectTransform, 24f, 24f, -84f, 96f);

            TMP_Text overReward = CreateTMP("RewardText", overBox.transform, uiFont, "Nhận được +0 Điểm Sinh Tồn (SP)!", 18f, new Color(1f, 0.88f, 0.4f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetTopStretch(overReward.rectTransform, 24f, 24f, -196f, 68f);

            GameObject overBtnRow = CreateUIObject("ButtonsRow", overBox.transform);
            RectTransform overBtnRt = overBtnRow.GetComponent<RectTransform>();
            overBtnRt.anchorMin = new Vector2(0f, 0f);
            overBtnRt.anchorMax = new Vector2(1f, 0f);
            overBtnRt.pivot = new Vector2(0.5f, 0f);
            overBtnRt.anchoredPosition = new Vector2(0f, 24f);
            overBtnRt.sizeDelta = new Vector2(-48f, 48f);

            HorizontalLayoutGroup overLayout = overBtnRow.AddComponent<HorizontalLayoutGroup>();
            overLayout.spacing = 16f;
            overLayout.childControlWidth = true;
            overLayout.childControlHeight = true;
            overLayout.childForceExpandWidth = true;
            overLayout.childForceExpandHeight = true;

            Button retryBtn = CreateButton("RetryButton", overBtnRow.transform, uiFont, "Chơi lại", 18f, PrimaryGreen, out _);
            Button overMenuBtn = CreateButton("MainMenuButton", overBtnRow.transform, uiFont, "Về Menu Chính", 18f, AccentBlue, out _);
            overOverlay.SetActive(false);

            // --- Gắn View & Presenter lên Canvas ---
            PausePanelView pauseView = canvas.GetComponent<PausePanelView>() ?? canvas.gameObject.AddComponent<PausePanelView>();
            SerializedObject pvSO = new SerializedObject(pauseView);
            pvSO.FindProperty("_panelRoot").objectReferenceValue = pauseOverlay;
            pvSO.FindProperty("_masterSlider").objectReferenceValue = pMaster;
            pvSO.FindProperty("_masterValueText").objectReferenceValue = pMasterVal;
            pvSO.FindProperty("_bgmSlider").objectReferenceValue = pBgm;
            pvSO.FindProperty("_bgmValueText").objectReferenceValue = pBgmVal;
            pvSO.FindProperty("_sfxSlider").objectReferenceValue = pSfx;
            pvSO.FindProperty("_sfxValueText").objectReferenceValue = pSfxVal;
            pvSO.FindProperty("_resumeButton").objectReferenceValue = resumeBtn;
            pvSO.FindProperty("_manualSaveButton").objectReferenceValue = manualSaveBtn;
            pvSO.FindProperty("_mainMenuButton").objectReferenceValue = pauseMenuBtn;
            pvSO.ApplyModifiedPropertiesWithoutUndo();

            GameOverPanelView overView = canvas.GetComponent<GameOverPanelView>() ?? canvas.gameObject.AddComponent<GameOverPanelView>();
            SerializedObject ovSO = new SerializedObject(overView);
            ovSO.FindProperty("_panelRoot").objectReferenceValue = overOverlay;
            ovSO.FindProperty("_titleText").objectReferenceValue = overTitle;
            ovSO.FindProperty("_statsSummaryText").objectReferenceValue = overStats;
            ovSO.FindProperty("_rewardText").objectReferenceValue = overReward;
            ovSO.FindProperty("_retryButton").objectReferenceValue = retryBtn;
            ovSO.FindProperty("_mainMenuButton").objectReferenceValue = overMenuBtn;
            ovSO.ApplyModifiedPropertiesWithoutUndo();

            PausePresenter pausePres = canvas.GetComponent<PausePresenter>() ?? canvas.gameObject.AddComponent<PausePresenter>();
            SerializedObject ppSO = new SerializedObject(pausePres);
            ppSO.FindProperty("_view").objectReferenceValue = pauseView;
            ppSO.FindProperty("_gameOverView").objectReferenceValue = overView;
            ppSO.FindProperty("_craftingView").objectReferenceValue = canvas.GetComponent<CraftingPanelView>();
            ppSO.FindProperty("_purifierView").objectReferenceValue = canvas.GetComponent<WaterPurifierPanelView>();
            ppSO.FindProperty("_upgradeView").objectReferenceValue = canvas.GetComponent<UpgradePanelView>();
            ppSO.ApplyModifiedPropertiesWithoutUndo();

            GameOverPresenter overPres = canvas.GetComponent<GameOverPresenter>() ?? canvas.gameObject.AddComponent<GameOverPresenter>();
            SerializedObject opSO = new SerializedObject(overPres);
            opSO.FindProperty("_view").objectReferenceValue = overView;
            opSO.FindProperty("_pauseView").objectReferenceValue = pauseView;
            opSO.FindProperty("_worldConfig").objectReferenceValue = FindFirstAsset<WorldConfigSO>();
            opSO.FindProperty("_timeManager").objectReferenceValue = Object.FindFirstObjectByType<TimeManager>();
            opSO.FindProperty("_playerCrafting").objectReferenceValue = Object.FindFirstObjectByType<PlayerCraftingController>();
            opSO.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, GameplayPath);
        }

        // ==================== 4. BUILD SETTINGS ====================

        private static void ConfigureBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
            string[] orderedPaths = { BootstrapPath, MainMenuPath, GameplayPath };

            foreach (string path in orderedPaths)
            {
                if (File.Exists(path))
                    scenes.Add(new EditorBuildSettingsScene(path, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ==================== TIỆN ÍCH DỰNG UI KÍCH THƯỚC CHẴN ====================

        private static Scene OpenOrCreateScene(string path)
        {
            if (File.Exists(path))
                return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(newScene, path);
            return newScene;
        }

        private static void EnsureNewInputEventSystem()
        {
            EventSystem es = Object.FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                es = esObj.AddComponent<EventSystem>();
                esObj.AddComponent<InputSystemUIInputModule>();
            }
            else if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                StandaloneInputModule oldMod = es.GetComponent<StandaloneInputModule>();
                if (oldMod != null) Object.DestroyImmediate(oldMod);
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private static Canvas Ensure1080pCanvas(string canvasName)
        {
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasObj = new GameObject(canvasName);
                canvasObj.layer = LayerMask.NameToLayer("UI");
                canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>() ?? canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (canvas.GetComponent<GraphicRaycaster>() == null)
                canvas.gameObject.AddComponent<GraphicRaycaster>();

            return canvas;
        }

        private static GameObject CreateOverlayPanel(string name, Transform parent, Vector2 boxSize, out GameObject innerBox)
        {
            GameObject overlay = CreateUIObject(name, parent);
            SetStretchOffsets(overlay.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            Image dim = overlay.AddComponent<Image>();
            dim.color = DimOverlayColor;
            dim.raycastTarget = true;

            innerBox = CreateUIObject("ContentBox", overlay.transform);
            SetAnchorCenter(innerBox.GetComponent<RectTransform>(), boxSize, Vector2.zero);
            Image bg = innerBox.AddComponent<Image>();
            bg.color = PanelBgColor;
            bg.raycastTarget = true;

            return overlay;
        }

        private static Slider CreateVolumeRow(Transform parent, string name, string label, float yOffset, TMP_FontAsset uiFont, out TMP_Text valueText)
        {
            GameObject row = CreateUIObject(name, parent);
            SetTopStretch(row.GetComponent<RectTransform>(), 24f, 24f, yOffset, 40f);

            TMP_Text lbl = CreateTMP("Label", row.transform, uiFont, label, 16f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            SetLeftAnchored(lbl.rectTransform, 0f, 0f, 152f, 36f);

            GameObject sliderObj = CreateUIObject("Slider", row.transform);
            RectTransform slRt = sliderObj.GetComponent<RectTransform>();
            slRt.anchorMin = new Vector2(0f, 0.5f);
            slRt.anchorMax = new Vector2(1f, 0.5f);
            slRt.pivot = new Vector2(0.5f, 0.5f);
            slRt.offsetMin = new Vector2(158f, -12f);
            slRt.offsetMax = new Vector2(-64f, 12f);

            Slider slider = sliderObj.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.8f;

            GameObject bgObj = CreateUIObject("Background", sliderObj.transform);
            SetStretchOffsets(bgObj.GetComponent<RectTransform>(), 0f, 0f, 6f, 6f);
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.18f, 0.20f, 0.26f, 1f);

            GameObject fillArea = CreateUIObject("Fill Area", sliderObj.transform);
            SetStretchOffsets(fillArea.GetComponent<RectTransform>(), 0f, 0f, 6f, 6f);
            GameObject fillObj = CreateUIObject("Fill", fillArea.transform);
            SetStretchOffsets(fillObj.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            Image fillImg = fillObj.AddComponent<Image>();
            fillImg.color = new Color(0.28f, 0.68f, 0.94f, 1f);

            GameObject handleArea = CreateUIObject("Handle Slide Area", sliderObj.transform);
            SetStretchOffsets(handleArea.GetComponent<RectTransform>(), 10f, 10f, 0f, 0f);
            GameObject handleObj = CreateUIObject("Handle", handleArea.transform);
            handleObj.GetComponent<RectTransform>().sizeDelta = new Vector2(20f, 24f);
            Image handleImg = handleObj.AddComponent<Image>();
            handleImg.color = Color.white;

            slider.fillRect = fillObj.GetComponent<RectTransform>();
            slider.handleRect = handleObj.GetComponent<RectTransform>();
            slider.targetGraphic = handleImg;

            valueText = CreateTMP("ValueText", row.transform, uiFont, "80%", 15f, new Color(0.9f, 0.94f, 1f), TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            SetRightAnchored(valueText.rectTransform, 0f, 0f, 56f, 36f);

            return slider;
        }

        private static List<PetDataSO> FindCanonicalLobbyPets()
        {
            string[] orderedNames = { "Pet_Miner", "Pet_Lucky", "Pet_Mechanic", "Pet_Combat" };
            List<PetDataSO> result = new List<PetDataSO>();

            foreach (string petName in orderedNames)
            {
                PetDataSO asset = AssetDatabase.LoadAssetAtPath<PetDataSO>($"Assets/_Project/ScriptableObjects/Pets/{petName}.asset");
                if (asset != null) result.Add(asset);
            }

            if (result.Count == 0)
            {
                string[] guids = AssetDatabase.FindAssets("t:PetDataSO");
                foreach (string guid in guids)
                {
                    PetDataSO p = AssetDatabase.LoadAssetAtPath<PetDataSO>(AssetDatabase.GUIDToAssetPath(guid));
                    if (p != null) result.Add(p);
                }
            }
            return result;
        }

        private static TMP_FontAsset FindProjectVietnameseFont()
        {
            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            TMP_FontAsset fallback = null;
            foreach (string guid in guids)
            {
                TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (font == null) continue;
                if (fallback == null) fallback = font;
                if (!font.name.Contains("LiberationSans")) return font;
            }
            return fallback != null ? fallback : TMP_Settings.defaultFontAsset;
        }

        private static TMP_FontAsset FindPreferredFont(Canvas canvas)
        {
            TMP_Text[] texts = canvas.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text t in texts)
            {
                if (t != null && t.font != null && !t.font.name.Contains("LiberationSans"))
                    return t.font;
            }
            return FindProjectVietnameseFont();
        }

        private static T FindFirstAsset<T>() where T : Object
        {
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            if (guids.Length == 0) return null;
            return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        private static void DestroyChildIfExists(Transform parent, string childName)
        {
            Transform existing = parent.Find(childName);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
        }

        private static void EnsureFolder(string path)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
                AssetDatabase.Refresh();
            }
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

        private static void SetAnchorCenter(RectTransform rt, Vector2 size, Vector2 pos)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
        }

        private static void SetLeftAnchored(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void SetRightAnchored(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(1f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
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
