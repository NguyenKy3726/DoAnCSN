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
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Systems.Grid;
using SurvivalGame.Systems.Time;
using SurvivalGame.UI;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click cho Bước 12.5b:
    /// 1) Đồng bộ thông số HUD & La bàn Lều trong WorldConfig_Default (Zero-Hardcode).
    /// 2) Dựng HUD_FeedbackOverlay trên 02_Gameplay (1920x1080 tọa độ chẵn):
    ///    - Bể 8 chữ nổi nhặt đồ (+4 Gỗ, +2 Quặng Sắt...) Pooled 0 GC
    ///    - Nhãn CHOÁNG! (-40% tốc) bám đầu nhân vật
    ///    - Banner NGÀY THỨ X lúc 05:00 sáng
    ///    - Viên thuốc Toast thông báo ngắn & dòng nhắc tương tác GetPromptText()
    ///    - La bàn chỉ hướng & khoảng cách về Lều (Home Tent Compass) khi đi xa > 12m
    /// 3) Bổ sung Hộp xác nhận Chơi Mới + Hộp thông báo khôi phục Save lỗi (AC-101) + cập nhật bảng Hướng dẫn (?) trên 01_MainMenu.
    /// </summary>
    public static class Step125bHudFeedbackCompassMenuBuilderEditor
    {
        private const string SoConfig = "Assets/_Project/ScriptableObjects/Config";
        private const string SoItems = "Assets/_Project/ScriptableObjects/Items";
        private const string SoKits = SoItems + "/BuildingKits";
        private const string PrefabsBuildings = "Assets/_Project/Prefabs/Buildings";
        private const string PrefabsEntities = "Assets/_Project/Prefabs/Entities";
        private const string PrefabsWorld = "Assets/_Project/Prefabs/World";
        private const string UiArtFolder = "Assets/_Project/Art/UI/MineStyle";
        private const string MainMenuScenePath = "Assets/_Project/Scenes/01_MainMenu.unity";
        private const string GameplayScenePath = "Assets/_Project/Scenes/02_Gameplay.unity";

        private static readonly Color DarkPill = new Color(0.10f, 0.12f, 0.15f, 0.88f);
        private static readonly Color DarkInk = new Color(0.24f, 0.16f, 0.10f, 1f);
        private static readonly Color DimOverlay = new Color(0f, 0f, 0f, 0.58f);
        private static readonly Color GreenBtn = new Color(0.26f, 0.66f, 0.34f, 1f);
        private static readonly Color RedBtn = new Color(0.86f, 0.32f, 0.34f, 1f);
        private static readonly Color GoldBanner = new Color(0.86f, 0.58f, 0.16f, 0.96f);

        [MenuItem("SurvivalGame/Step 12.5b Setup/1. Dựng HUD Chữ nổi-Toast-Prompt-Banner Ngày-La bàn Lều & Xác nhận MainMenu")]
        public static void SetupStep125b()
        {
            if (Application.isPlaying)
            {
                Debug.LogWarning("[Step 12.5b] Hãy tắt Play Mode trước khi chạy công cụ cài đặt!");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (!Directory.Exists(UiArtFolder))
                Directory.CreateDirectory(UiArtFolder);

            WorldConfigSO worldConfig = EnsureWorldConfig();
            Sprite arrowSpr = CreateCompassArrowSprite(UiArtFolder + "/UI_CompassArrow.png");

            WirePlayerFootArrowOnPrefab(worldConfig, arrowSpr);
            WireTentPrefabRenderer();

            string prevScene = SceneManager.GetActiveScene().path;

            BuildGameplayFeedbackHud(worldConfig, arrowSpr);
            BuildMainMenuConfirmAndSaveDialogs();

            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene) && SceneManager.GetActiveScene().path != prevScene)
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Step 12.5b Builder] HOÀN TẤT! Đã dựng HUD Chữ nổi (+X Vật phẩm), Nhãn Choáng, Toast, Prompt công trình, Banner Ngày thứ X, La bàn Lều (02_Gameplay) & Hộp xác nhận Chơi Mới / AC-101 Save Notice (01_MainMenu)!");
        }

        [MenuItem("SurvivalGame/Step 12.5b Setup/2. Cấp đồ & Rơi vật phẩm Test 12.5b (Chữ nổi, Choáng, Lều & La bàn) khi Play")]
        public static void GrantStep125bTestKitInPlayMode()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[Step 12.5b Test] Hãy bấm Play ở 02_Gameplay trước rồi mới bấm lệnh này!");
                return;
            }

            PlayerInventoryController inv = Object.FindFirstObjectByType<PlayerInventoryController>();
            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            if (inv == null || inv.Model == null) return;

            AddItem(inv.Model, SoItems + "/Item_RawMeat.asset", 4);
            AddItem(inv.Model, SoKits + "/Kit_Tent.asset", 1);
            AddItem(inv.Model, SoItems + "/Item_Hearthstone.asset", 3);
            AddItem(inv.Model, SoKits + "/Kit_Campfire.asset", 1);
            AddItem(inv.Model, SoItems + "/Item_Wood.asset", 10);

            // Rơi trực tiếp 2 gói vật phẩm cạnh chân để thấy ngay chữ nổi "+5 Gỗ" & "+2 Kim Cương" bay lên đầu
            GameObject dropPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsWorld + "/ItemDrop.prefab");
            ItemDataSO wood = AssetDatabase.LoadAssetAtPath<ItemDataSO>(SoItems + "/Item_Wood.asset");
            ItemDataSO diamond = AssetDatabase.LoadAssetAtPath<ItemDataSO>(SoItems + "/Item_Diamond.asset");

            if (dropPrefab != null && player != null)
            {
                SpawnTestDrop(dropPrefab, wood, 5, player.transform, new Vector3(0.6f, 0.3f, 0f));
                SpawnTestDrop(dropPrefab, diamond, 2, player.transform, new Vector3(-0.6f, 0.4f, 0f));
            }

            GameEvents.RaiseHudToast("Đã cấp bộ đồ Test Bước 12.5b! Hãy thử nhặt đồ, ăn Thịt sống & đặt Lều đi xa >12m.", isWarning: false);
        }

        private static void SpawnTestDrop(GameObject dropPrefab, ItemDataSO item, int qty, Transform playerTr, Vector3 offset)
        {
            if (item == null) return;
            Vector3 pos = playerTr.position + offset;
            GameObject go = ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance.Spawn(ItemDropPickup.PoolKey, dropPrefab, pos, Quaternion.identity)
                : Object.Instantiate(dropPrefab, pos, Quaternion.identity);

            if (go != null && go.TryGetComponent(out ItemDropPickup pickup))
                pickup.Initialize(item, qty, playerTr);
        }

        // ==================== 1. WORLD CONFIG ====================

        private static WorldConfigSO EnsureWorldConfig()
        {
            WorldConfigSO cfg = AssetDatabase.LoadAssetAtPath<WorldConfigSO>(SoConfig + "/WorldConfig_Default.asset");
            if (cfg == null)
            {
                string[] guids = AssetDatabase.FindAssets("t:WorldConfigSO");
                if (guids.Length > 0)
                    cfg = AssetDatabase.LoadAssetAtPath<WorldConfigSO>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }

            if (cfg != null)
            {
                cfg.hudToastDurationSeconds = 2.2f;
                cfg.dawnDayBannerDurationSeconds = 2.6f;
                cfg.floatingPickupDurationSeconds = 1.1f;
                cfg.homeFootArrowRadius = 1.0f;
                cfg.homeFootArrowDurationSeconds = 5.0f;
                EditorUtility.SetDirty(cfg);
            }

            return cfg;
        }

        private static void WirePlayerFootArrowOnPrefab(WorldConfigSO worldConfig, Sprite arrowSpr)
        {
            string path = PrefabsEntities + "/Player.prefab";
            if (!File.Exists(path)) return;

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) return;

            try
            {
                PlayerHomeFootArrow2D footArrow = GetOrAddComponent<PlayerHomeFootArrow2D>(root);
                SerializedObject so = new SerializedObject(footArrow);
                if (worldConfig != null) so.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
                if (arrowSpr != null) so.FindProperty("_arrowSpriteOverride").objectReferenceValue = arrowSpr;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WireTentPrefabRenderer()
        {
            string path = PrefabsBuildings + "/Tent.prefab";
            if (!File.Exists(path)) return;

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) return;

            try
            {
                if (root.TryGetComponent(out TentBuilding tent))
                {
                    SpriteRenderer sr = null;
                    if (!root.TryGetComponent(out sr))
                        sr = root.GetComponentInChildren<SpriteRenderer>();

                    SerializedObject so = new SerializedObject(tent);
                    if (sr != null) so.FindProperty("_visualRenderer").objectReferenceValue = sr;
                    so.FindProperty("_isBeaconActive").boolValue = true;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ==================== 2. DỰNG HUD FEEDBACK TRÊN 02_GAMEPLAY ====================

        private static void BuildGameplayFeedbackHud(WorldConfigSO worldConfig, Sprite arrowSpr)
        {
            if (!File.Exists(GameplayScenePath)) return;

            Scene scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
            Canvas canvas = FindTargetCanvas("GameplayCanvas");
            if (canvas == null) return;

            TMP_FontAsset font = FindProjectVietnameseFont();
            Sprite pillSpr = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/UI_PillBar.png");
            Sprite roundedSpr = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/UI_RoundedBox.png");
            Sprite ribbonSpr = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/UI_RibbonBanner.png");
            Sprite homeSpr = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/Icon_Home.png");

            Transform oldOverlay = canvas.transform.Find("HUD_FeedbackOverlay");
            if (oldOverlay != null)
                Object.DestroyImmediate(oldOverlay.gameObject);

            GameObject overlay = CreateUIObject("HUD_FeedbackOverlay", canvas.transform);
            RectTransform overlayRt = overlay.GetComponent<RectTransform>();
            SetStretch(overlayRt, 0f, 0f, 0f, 0f);

            // Đặt ngay trước các Panel Modal để không đè lên bảng Ba lô / Trạm chế tạo / Pause khi mở
            Transform firstModal = canvas.transform.Find("UpgradePanel");
            if (firstModal != null)
                overlay.transform.SetSiblingIndex(firstModal.GetSiblingIndex());

            // A. Bể 8 chữ nổi nhặt đồ (+X Vật phẩm)
            GameObject floatPoolRoot = CreateUIObject("FloatingPickupPool", overlay.transform);
            SetStretch(floatPoolRoot.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            TMP_Text[] floatLabels = new TMP_Text[8];
            for (int i = 0; i < floatLabels.Length; i++)
            {
                TMP_Text ft = CreateTMP($"FloatingPickup_{i}", floatPoolRoot.transform, font, "+1 Gỗ", 20f, new Color(1f, 0.94f, 0.48f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
                SetAnchored(ft.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(280f, 32f), Vector2.zero);
                AddSoftOutline(ft.gameObject);
                ft.gameObject.SetActive(false);
                floatLabels[i] = ft;
            }

            // B. Huy hiệu CHOÁNG! bám đầu Nhân vật
            GameObject stunBadge = CreateUIObject("StunOverheadBadge", overlay.transform);
            RectTransform stunRt = stunBadge.GetComponent<RectTransform>();
            SetAnchored(stunRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(248f, 32f), Vector2.zero);
            Image stunBg = stunBadge.AddComponent<Image>();
            stunBg.sprite = pillSpr != null ? pillSpr : roundedSpr;
            stunBg.type = Image.Type.Sliced;
            stunBg.color = new Color(0.18f, 0.34f, 0.14f, 0.90f);
            stunBg.raycastTarget = false;

            TMP_Text stunTxt = CreateTMP("StunText", stunBadge.transform, font, "CHOÁNG! -40% tốc (5.0s)", 15f, new Color(0.76f, 1f, 0.56f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetStretch(stunTxt.rectTransform, 8f, 8f, 2f, 2f);
            stunBadge.SetActive(false);

            // C. Banner NGÀY THỨ X (giữa nửa trên màn hình, dưới cụm 5 chỉ số sinh tồn — toạ độ chẵn)
            GameObject dayBanner = CreateUIObject("DawnDayBanner", overlay.transform);
            RectTransform dayRt = dayBanner.GetComponent<RectTransform>();
            SetAnchored(dayRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(540f, 76f), new Vector2(0f, -210f));
            Image dayBg = dayBanner.AddComponent<Image>();
            dayBg.sprite = ribbonSpr != null ? ribbonSpr : (roundedSpr != null ? roundedSpr : pillSpr);
            dayBg.type = Image.Type.Sliced;
            dayBg.color = GoldBanner;
            dayBg.raycastTarget = false;
            CanvasGroup dayCg = dayBanner.AddComponent<CanvasGroup>();
            dayCg.interactable = false;
            dayCg.blocksRaycasts = false;

            TMP_Text dayTitle = CreateTMP("DayTitleText", dayBanner.transform, font, "NGÀY THỨ 1", 26f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(dayTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(496f, 34f), new Vector2(0f, 12f));
            AddSoftOutline(dayTitle.gameObject);

            TMP_Text daySub = CreateTMP("DaySubtitleText", dayBanner.transform, font, "Bình minh 05:00 • Đã tự động lưu", 15f, new Color(1f, 0.96f, 0.84f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(daySub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(496f, 24f), new Vector2(0f, -16f));
            dayBanner.SetActive(false);

            // D. Dòng nhắc Tương tác Công trình (ngay phía trên Hotbar — cao 36px, y = 116px)
            GameObject promptBar = CreateUIObject("InteractionPromptBar", overlay.transform);
            RectTransform promptRt = promptBar.GetComponent<RectTransform>();
            SetAnchored(promptRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(640f, 36f), new Vector2(0f, 118f));
            Image promptBg = promptBar.AddComponent<Image>();
            promptBg.sprite = pillSpr != null ? pillSpr : roundedSpr;
            promptBg.type = Image.Type.Sliced;
            promptBg.color = new Color(0.08f, 0.10f, 0.12f, 0.80f);
            promptBg.raycastTarget = false;

            TMP_Text promptTxt = CreateTMP("PromptText", promptBar.transform, font, string.Empty, 15f, new Color(0.96f, 0.94f, 0.84f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetStretch(promptTxt.rectTransform, 16f, 16f, 4f, 4f);
            promptBar.SetActive(false);

            // E. Thanh Toast Thông báo ngắn (phía trên PromptBar — cao 42px, y = 162px)
            GameObject toastBar = CreateUIObject("ToastBanner", overlay.transform);
            RectTransform toastRt = toastBar.GetComponent<RectTransform>();
            SetAnchored(toastRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(620f, 42f), new Vector2(0f, 162f));
            Image toastBg = toastBar.AddComponent<Image>();
            toastBg.sprite = pillSpr != null ? pillSpr : roundedSpr;
            toastBg.type = Image.Type.Sliced;
            toastBg.color = new Color(0.46f, 0.14f, 0.12f, 0.92f);
            toastBg.raycastTarget = false;
            CanvasGroup toastCg = toastBar.AddComponent<CanvasGroup>();
            toastCg.interactable = false;
            toastCg.blocksRaycasts = false;

            TMP_Text toastTxt = CreateTMP("ToastText", toastBar.transform, font, string.Empty, 16f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetStretch(toastTxt.rectTransform, 18f, 18f, 4f, 4f);
            toastBar.SetActive(false);

            // F. Nút La bàn chỉ hướng về Lều (dưới cụm Viên thuốc góc trên phải — 184x44, nhấn vào bật mũi tên 1m dưới chân 5s)
            GameObject compass = CreateUIObject("HomeTentCompass", overlay.transform);
            RectTransform compassRt = compass.GetComponent<RectTransform>();
            SetAnchored(compassRt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(184f, 44f), new Vector2(-20f, -118f));
            Image compassBg = compass.AddComponent<Image>();
            compassBg.sprite = pillSpr != null ? pillSpr : roundedSpr;
            compassBg.type = Image.Type.Sliced;
            compassBg.color = DarkPill;
            compassBg.raycastTarget = true;

            Button compassBtn = compass.AddComponent<Button>();
            compassBtn.targetGraphic = compassBg;

            GameObject homeIconObj = CreateUIObject("HomeIcon", compass.transform);
            SetAnchored(homeIconObj.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 28f), new Vector2(14f, 0f));
            Image homeImg = homeIconObj.AddComponent<Image>();
            homeImg.sprite = homeSpr;
            homeImg.color = new Color(1f, 0.88f, 0.46f, 1f);
            homeImg.raycastTarget = false;

            GameObject arrowObj = CreateUIObject("CompassArrow", compass.transform);
            RectTransform arrowRt = arrowObj.GetComponent<RectTransform>();
            SetAnchored(arrowRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 28f), new Vector2(50f, 0f));
            Image arrowImg = arrowObj.AddComponent<Image>();
            arrowImg.sprite = arrowSpr;
            arrowImg.color = new Color(0.46f, 0.98f, 0.56f, 1f);
            arrowImg.raycastTarget = false;

            TMP_Text compassDist = CreateTMP("DistanceText", compass.transform, font, "25m", 18f, Color.white, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            SetAnchored(compassDist.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(86f, 32f), new Vector2(-16f, 0f));
            compass.SetActive(false);

            // Gắn & nối dây GameplayFeedbackHudView + GameplayFeedbackPresenter
            GameplayFeedbackHudView view = GetOrAddComponent<GameplayFeedbackHudView>(overlay);
            SerializedObject vSO = new SerializedObject(view);
            vSO.FindProperty("_overlayRect").objectReferenceValue = overlayRt;
            SerializedProperty floatsProp = vSO.FindProperty("_floatingTexts");
            floatsProp.arraySize = floatLabels.Length;
            for (int i = 0; i < floatLabels.Length; i++)
                floatsProp.GetArrayElementAtIndex(i).objectReferenceValue = floatLabels[i];

            vSO.FindProperty("_stunBadgeRect").objectReferenceValue = stunRt;
            vSO.FindProperty("_stunBadgeText").objectReferenceValue = stunTxt;
            vSO.FindProperty("_dayBannerGroup").objectReferenceValue = dayCg;
            vSO.FindProperty("_dayBannerTitleText").objectReferenceValue = dayTitle;
            vSO.FindProperty("_dayBannerSubtitleText").objectReferenceValue = daySub;
            vSO.FindProperty("_toastGroup").objectReferenceValue = toastCg;
            vSO.FindProperty("_toastBgImage").objectReferenceValue = toastBg;
            vSO.FindProperty("_toastText").objectReferenceValue = toastTxt;
            vSO.FindProperty("_promptRoot").objectReferenceValue = promptBar;
            vSO.FindProperty("_promptText").objectReferenceValue = promptTxt;
            vSO.FindProperty("_compassRoot").objectReferenceValue = compass;
            vSO.FindProperty("_compassButton").objectReferenceValue = compassBtn;
            vSO.FindProperty("_compassBgImage").objectReferenceValue = compassBg;
            vSO.FindProperty("_compassArrowRect").objectReferenceValue = arrowRt;
            vSO.FindProperty("_compassDistanceText").objectReferenceValue = compassDist;
            vSO.ApplyModifiedPropertiesWithoutUndo();

            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            PlayerHomeFootArrow2D footArrow = null;
            if (player != null)
            {
                footArrow = GetOrAddComponent<PlayerHomeFootArrow2D>(player.gameObject);
                SerializedObject faSO = new SerializedObject(footArrow);
                if (worldConfig != null) faSO.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
                if (arrowSpr != null) faSO.FindProperty("_arrowSpriteOverride").objectReferenceValue = arrowSpr;
                faSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(footArrow);
            }

            PlayerTargetSelector selector = player != null ? player.GetComponent<PlayerTargetSelector>() : Object.FindFirstObjectByType<PlayerTargetSelector>();
            BuildingPlacementController placement = Object.FindFirstObjectByType<BuildingPlacementController>();
            TimeManager timeMgr = Object.FindFirstObjectByType<TimeManager>();

            GameplayFeedbackPresenter pres = GetOrAddComponent<GameplayFeedbackPresenter>(canvas.gameObject);
            SerializedObject pSO = new SerializedObject(pres);
            pSO.FindProperty("_view").objectReferenceValue = view;
            pSO.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
            pSO.FindProperty("_worldCamera").objectReferenceValue = Camera.main;
            pSO.FindProperty("_playerController").objectReferenceValue = player;
            pSO.FindProperty("_playerFootArrow").objectReferenceValue = footArrow;
            pSO.FindProperty("_targetSelector").objectReferenceValue = selector;
            pSO.FindProperty("_placementController").objectReferenceValue = placement;
            pSO.FindProperty("_timeManager").objectReferenceValue = timeMgr;
            pSO.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(canvas.gameObject);
            EditorSceneManager.SaveScene(scene, GameplayScenePath);
        }

        // ==================== 3. DỰNG HỘP XÁC NHẬN & THÔNG BÁO SAVE TRÊN 01_MAINMENU ====================

        private static void BuildMainMenuConfirmAndSaveDialogs()
        {
            if (!File.Exists(MainMenuScenePath)) return;

            Scene scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            MainMenuView menuView = Object.FindFirstObjectByType<MainMenuView>();
            if (menuView == null) return;

            Canvas canvas = menuView.GetComponentInParent<Canvas>();
            if (canvas == null) canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null) return;

            TMP_FontAsset font = FindProjectVietnameseFont();
            Sprite parchmentSpr = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/UI_Parchment.png");
            Sprite roundedSpr = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/UI_RoundedBox.png");

            // Cập nhật nội dung bảng Hướng dẫn (?) cho khớp 100% các tính năng mới nhất
            SerializedObject mvSO = new SerializedObject(menuView);
            GameObject helpRoot = mvSO.FindProperty("_helpPanelRoot").objectReferenceValue as GameObject;
            if (helpRoot != null)
            {
                TMP_Text[] texts = helpRoot.GetComponentsInChildren<TMP_Text>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    if (texts[i] != null && texts[i].name == "HelpBodyText")
                    {
                        texts[i].fontSize = 15f;
                        texts[i].text =
                            "• WASD / Mũi tên: Di chuyển 360° (Con trỏ chuột định hướng ngắm)\n" +
                            "• Chuột trái: Chặt cây, đào đá, chiến đấu, sửa (Cờ lê) & tháo công trình\n" +
                            "• Nhấn GIỮ Chuột trái (khi cầm Công trình): Chờ thanh xây đầy để đặt\n" +
                            "• Chuột phải: Mở Trạm/Rương/Nâng cấp, ăn uống, múc nước hồ, nướng thịt\n" +
                            "• Phím F: Ăn/Uống nhanh hoặc kích hoạt Đá Dịch Chuyển bay về Lều\n" +
                            "• Phím 1 - 8: Chọn nhanh 8 ô Hotbar  |  C / Tab: Mở Ba lô 32 ô\n" +
                            "• Phím Esc: Đóng bảng phụ / Tạm dừng & Lưu game";
                        EditorUtility.SetDirty(texts[i]);
                    }
                }
            }

            // Dọn bản cũ (nếu chạy lại nhiều lần) rồi dựng mới sạch sẽ
            Transform oldConfirm = canvas.transform.Find("ConfirmNewGamePanel");
            if (oldConfirm != null) Object.DestroyImmediate(oldConfirm.gameObject);

            Transform oldNotice = canvas.transform.Find("SaveNoticePanel");
            if (oldNotice != null) Object.DestroyImmediate(oldNotice.gameObject);

            // A. Hộp xác nhận CHƠI MỚI (540 x 300 — số nguyên chẵn)
            GameObject confirmOverlay = CreateModalOverlay("ConfirmNewGamePanel", canvas.transform, parchmentSpr, new Vector2(540f, 300f), out GameObject confirmBox);
            TMP_Text cfTitle = CreateTMP("TitleText", confirmBox.transform, font, "XÁC NHẬN CHƠI MỚI", 24f, DarkInk, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(cfTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(488f, 38f), new Vector2(0f, -20f));

            TMP_Text cfBody = CreateTMP(
                "BodyText", confirmBox.transform, font,
                "Bạn đang có một ván sinh tồn chưa kết thúc.\nBắt đầu CHƠI MỚI sẽ ghi đè tiến trình ván đang lưu.\nBạn có chắc chắn muốn bắt đầu ván mới không?",
                17f, DarkInk, TextAlignmentOptions.Center, FontStyles.Normal);
            SetStretch(cfBody.rectTransform, 28f, 28f, 70f, 88f);

            Button cfAcceptBtn = CreateDialogButton("AcceptNewGameButton", confirmBox.transform, roundedSpr, RedBtn, font, "BẮT ĐẦU MỚI", new Vector2(212f, 48f), new Vector2(-116f, 24f), out _);
            Button cfCancelBtn = CreateDialogButton("CancelNewGameButton", confirmBox.transform, roundedSpr, GreenBtn, font, "HỦY BỎ", new Vector2(212f, 48f), new Vector2(116f, 24f), out _);
            confirmOverlay.SetActive(false);

            // B. Hộp thông báo khôi phục Backup / Lỗi Local Save AC-101 (540 x 300)
            GameObject noticeOverlay = CreateModalOverlay("SaveNoticePanel", canvas.transform, parchmentSpr, new Vector2(540f, 300f), out GameObject noticeBox);
            TMP_Text ntTitle = CreateTMP("TitleText", noticeBox.transform, font, "THÔNG BÁO DỮ LIỆU LƯU", 23f, DarkInk, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(ntTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(488f, 38f), new Vector2(0f, -20f));

            TMP_Text ntBody = CreateTMP("BodyText", noticeBox.transform, font, string.Empty, 17f, DarkInk, TextAlignmentOptions.Center, FontStyles.Normal);
            SetStretch(ntBody.rectTransform, 28f, 28f, 70f, 88f);

            Button ntOkBtn = CreateDialogButton("ConfirmSaveNoticeButton", noticeBox.transform, roundedSpr, GreenBtn, font, "ĐÃ HIỂU", new Vector2(224f, 48f), new Vector2(0f, 24f), out TMP_Text ntOkLbl);
            noticeOverlay.SetActive(false);

            mvSO.FindProperty("_confirmNewGamePanelRoot").objectReferenceValue = confirmOverlay;
            mvSO.FindProperty("_confirmNewGameBodyText").objectReferenceValue = cfBody;
            mvSO.FindProperty("_confirmNewGameAcceptButton").objectReferenceValue = cfAcceptBtn;
            mvSO.FindProperty("_confirmNewGameCancelButton").objectReferenceValue = cfCancelBtn;

            mvSO.FindProperty("_saveNoticePanelRoot").objectReferenceValue = noticeOverlay;
            mvSO.FindProperty("_saveNoticeTitleText").objectReferenceValue = ntTitle;
            mvSO.FindProperty("_saveNoticeBodyText").objectReferenceValue = ntBody;
            mvSO.FindProperty("_saveNoticeConfirmButton").objectReferenceValue = ntOkBtn;
            mvSO.FindProperty("_saveNoticeConfirmLabel").objectReferenceValue = ntOkLbl;
            mvSO.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(menuView);
            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        // ==================== TIỆN ÍCH DỰNG UI & SPRITE ====================

        private static GameObject CreateModalOverlay(string name, Transform parent, Sprite parchmentSpr, Vector2 boxSize, out GameObject parchmentBox)
        {
            GameObject overlay = CreateUIObject(name, parent);
            SetStretch(overlay.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            Image dim = overlay.AddComponent<Image>();
            dim.color = DimOverlay;
            dim.raycastTarget = true;

            parchmentBox = CreateUIObject("ParchmentBox", overlay.transform);
            SetAnchored(parchmentBox.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), boxSize, Vector2.zero);
            Image bg = parchmentBox.AddComponent<Image>();
            bg.sprite = parchmentSpr;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            return overlay;
        }

        private static Button CreateDialogButton(
            string name, Transform parent, Sprite roundedSpr, Color bgColor,
            TMP_FontAsset font, string label, Vector2 size, Vector2 anchoredBottomPos, out TMP_Text labelText)
        {
            GameObject go = CreateUIObject(name, parent);
            SetAnchored(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), size, anchoredBottomPos);
            Image img = go.AddComponent<Image>();
            img.sprite = roundedSpr;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            labelText = CreateTMP("Label", go.transform, font, label, 18f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetStretch(labelText.rectTransform, 6f, 6f, 4f, 4f);
            return btn;
        }

        private static Sprite CreateCompassArrowSprite(string path)
        {
            const int s = 48;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float u = (x + 0.5f) / s;
                    float v = (y + 0.5f) / s;

                    // Mũi tên nhọn hướng lên trên (+Y)
                    float halfWidthAtV = Mathf.Lerp(0.36f, 0.02f, Mathf.InverseLerp(0.16f, 0.88f, v));
                    bool inHead = v >= 0.16f && v <= 0.88f && Mathf.Abs(u - 0.5f) <= halfWidthAtV;
                    bool notchCut = v < 0.30f && Mathf.Abs(u - 0.5f) < (0.30f - v) * 0.95f;
                    tex.SetPixel(x, y, (inHead && !notchCut) ? Color.white : Color.clear);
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
                imp.filterMode = FilterMode.Bilinear;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            int uiLayer = LayerMask.NameToLayer("UI");
            if (uiLayer >= 0) go.layer = uiLayer;
            go.transform.SetParent(parent, false);
            return go;
        }

        private static TMP_Text CreateTMP(
            string name, Transform parent, TMP_FontAsset font, string text,
            float size, Color color, TextAlignmentOptions align, FontStyles style)
        {
            GameObject go = CreateUIObject(name, parent);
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

        private static void AddSoftOutline(GameObject go)
        {
            Outline outline = GetOrAddComponent<Outline>(go);
            outline.effectColor = new Color(0.06f, 0.04f, 0.02f, 0.92f);
            outline.effectDistance = new Vector2(2f, -2f);
        }

        private static void SetStretch(RectTransform rt, float left, float right, float top, float bottom)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static void SetAnchored(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 size, Vector2 pos)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
        }

        private static Canvas FindTargetCanvas(string preferredName)
        {
            GameObject named = GameObject.Find(preferredName);
            if (named != null && named.TryGetComponent(out Canvas c))
                return c;
            return Object.FindFirstObjectByType<Canvas>();
        }

        private static TMP_FontAsset FindProjectVietnameseFont()
        {
            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            TMP_FontAsset fallback = null;
            for (int i = 0; i < guids.Length; i++)
            {
                TMP_FontAsset f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (f == null) continue;
                if (fallback == null) fallback = f;
                if (!f.name.Contains("LiberationSans")) return f;
            }
            return fallback != null ? fallback : TMP_Settings.defaultFontAsset;
        }

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            if (go.TryGetComponent(out T existing))
                return existing;
            return go.AddComponent<T>();
        }

        private static void AddItem(InventoryModel model, string path, int qty)
        {
            ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(path);
            if (item != null) model.AddItem(item, qty);
        }
    }
}

