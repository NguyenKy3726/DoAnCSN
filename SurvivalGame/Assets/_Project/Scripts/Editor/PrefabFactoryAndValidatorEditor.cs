#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using SurvivalGame.Data;
using SurvivalGame.Gameplay;
using SurvivalGame.Gameplay.Animals;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Gameplay.Resources;
using SurvivalGame.UI;

namespace SurvivalGame.Editor
{
    /// <summary>
    /// Bộ công cụ Editor cốt lõi phục vụ kiểm định, khởi tạo bù tham chiếu Scene & tạo Prefab chuẩn hóa:
    /// 1. Validate, Clean Scenes, Repair Lobby (6 Nhân vật + 4 Thú cưng) & Sync SaveCatalog (1-Click):
    ///    - Quét dọn 100% Missing Script trên toàn bộ Prefab & 3 Scene cốt lõi.
    ///    - Xóa sạch bảng dọc cũ (PetRosterPanel / PetShopPanel) còn sót bất kỳ đâu trong 01_MainMenu.
    ///    - Tự động nạp đủ 6 CharacterDataSO (Char_Survivor đứng đầu) & 4 PetDataSO vào MainMenuPresenter,
    ///      nối lại MainMenuView, LobbyCollectionPanelView (8 ô CarouselSlot_0..7), cập nhật PlayerPreview
    ///      ngoài Edit Mode sang Chibi mới và đồng bộ 6 Nhân vật sang Player.prefab & 02_Gameplay.unity.
    ///    - Đồng bộ SaveCatalog_Default.asset.
    /// 2. Prefab Creator Wizard: Tạo nhanh Prefab chuẩn hóa (Công trình 1x1 / Cửa / Mỏ tài nguyên / Động vật).
    /// </summary>
    public class PrefabFactoryAndValidatorEditor : EditorWindow
    {
        public enum PrefabTemplateKind
        {
            Building1x1 = 0,
            ResourceNode = 1,
            WildAnimal = 2
        }

        private const string MainMenuScenePath = "Assets/_Project/Scenes/01_MainMenu.unity";
        private const string GameplayScenePath = "Assets/_Project/Scenes/02_Gameplay.unity";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Entities/Player.prefab";

        private const string FontsFolderPath = "Assets/_Project/Art/Fonts";
        private const string ChibiSourceFontPath = "Assets/_Project/Art/Fonts/Nunito-Bold.ttf";
        private const string ChibiFontAssetPath = "Assets/_Project/Art/Fonts/Nunito-Bold SDF.asset";
        private const string ChibiSymbolsFallbackPath = "Assets/_Project/Art/Fonts/ChibiVN_Symbols SDF.asset";
        private const string TmpSettingsAssetPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string DefaultLiberationSdfPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        private const string PrewarmVietnameseCharset =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯư" +
            "ẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặẸẹẺẻẼẽẾếỀềỂểỄễỆệ" +
            "ỈỉỊịỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợỤụỦủỨứỪừỬửỮữỰự" +
            "ỲỳỴỵỶỷỸỹ—–…•°×±÷%‰“”‘’«»‹›";

        private const string PrewarmUiSymbolsCharset = "⚡◀▶⚙⏻✓✔✕✖★☆▲▼◄►•—–…°×";

        private static readonly string[] CoreScenes =
        {
            "Assets/_Project/Scenes/00_Bootstrap.unity",
            MainMenuScenePath,
            GameplayScenePath
        };

        private static readonly string[] PreferredCharacterOrder =
        {
            "Char_Survivor",
            "Char_Warrior",
            "Char_Scout",
            "Char_Engineer",
            "Char_Prospector",
            "Char_FrostGuard"
        };

        private PrefabTemplateKind _kind = PrefabTemplateKind.Building1x1;
        private string _prefabName = "NewEntityPrefab";
        private Sprite _sprite;
        private BuildingDataSO _buildingData;
        private ResourceNodeDataSO _resourceData;
        private AnimalDataSO _animalData;

        [MenuItem("SurvivalGame/Tools/1. Validate, Clean Scenes & Sync SaveCatalog (1-Click)", false, 10)]
        public static void ValidateCleanAndSyncAll()
        {
            if (Application.isPlaying)
            {
                Debug.LogWarning("[Validator] Hãy tắt Play Mode trước khi chạy quét & đồng bộ tài nguyên.");
                return;
            }

            string prevScene = SceneManager.GetActiveScene().path;
            List<string> lobbyReport = new List<string>();

            int cleanedPrefabs = CleanAndAuditAllPrefabs(out int prefabTotal);
            int cleanedScenes = CleanLegacyNodesAndMissingScriptsInScenes();
            RepairLobbyAndGameplayCharacterWiring(lobbyReport);
            UpgradeAndBindCrispVietnameseFont(lobbyReport);
            SyncSaveCatalog(out string catalogSummary);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene) &&
                SceneManager.GetActiveScene().path != prevScene)
            {
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
            }

            Debug.Log(
                $"[Validator] KIỂM TRA, SỬA SẢNH CHỜ & ĐỒNG BỘ HOÀN TẤT (0 Missing Scripts)!\n" +
                $"• Prefab đã quét: {prefabTotal} (đã gỡ {cleanedPrefabs} khe script cũ nếu có)\n" +
                $"• 3 Scene chuẩn: Đã dọn {cleanedScenes} thành phần thừa/cũ (PetRosterPanel/PetShopPanel)\n" +
                $"{string.Join("\n", lobbyReport)}\n" +
                $"• SaveCatalog_Default: {catalogSummary}");
        }

        [MenuItem("SurvivalGame/Tools/2. Prefab Creator Wizard (Tạo Prefab Chuẩn)", false, 11)]
        public static void OpenWizard()
        {
            PrefabFactoryAndValidatorEditor win = GetWindow<PrefabFactoryAndValidatorEditor>("Prefab Creator");
            win.minSize = new Vector2(440f, 300f);
            win.Show();
        }

        // ==================== KIỂM TRA & KHỞI TẠO ĐẦY ĐỦ SẢNH CHỜ 6 NHÂN VẬT + 4 THÚ CƯNG ====================

        /// <summary>
        /// Kiểm tra và bù toàn bộ tham chiếu còn thiếu ở 01_MainMenu.unity, Player.prefab và 02_Gameplay.unity.
        /// Được gọi chung bởi cả Menu 1 (Validate & Clean) lẫn Menu 3 (Import & Auto-Bind Art).
        /// </summary>
        public static void RepairLobbyAndGameplayCharacterWiring(List<string> report = null)
        {
            // QUAN TRỌNG: Phải gọi LoadSortedCharacters / LoadSortedPets SAU MỖI LỆNH EditorSceneManager.OpenScene(..., Single)
            // vì OpenScene(Single) tự gọi UnloadUnusedAssets() sẽ hủy native pointer của các ScriptableObject chưa được Scene cũ tham chiếu!

            // 1. Mở 01_MainMenu.unity trước, sau đó nạp tươi 6 CharacterDataSO & 4 PetDataSO từ AssetDatabase
            if (File.Exists(MainMenuScenePath))
            {
                Scene menuScene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
                List<CharacterDataSO> menuChars = LoadSortedCharacters();
                List<PetDataSO> menuPets = LoadSortedPets();
                WorldConfigSO worldConfig = EditorAssetHelper.FindFirstAsset<WorldConfigSO>();

                report?.Add($"• Bộ sưu tập nạp sau khi mở 01_MainMenu: {menuChars.Count} CharacterDataSO, {menuPets.Count} PetDataSO.");
                if (menuChars.Count < 6)
                    report?.Add($"  [CẢNH BÁO] Chưa đủ 6 CharacterDataSO (hiện có {menuChars.Count}).");

                if (RepairMainMenuScene(menuScene, menuChars, menuPets, worldConfig, report))
                {
                    EditorSceneManager.SaveScene(menuScene, MainMenuScenePath);
                }
            }
            else
            {
                report?.Add($"  [LỖI] Không tìm thấy {MainMenuScenePath}");
            }

            // 2. Đồng bộ 6 Nhân vật tươi sang Player.prefab & 02_Gameplay.unity
            SyncGameplayAndPrefabCharacters(report);
        }

        private static bool RepairMainMenuScene(
            Scene scene,
            List<CharacterDataSO> characters,
            List<PetDataSO> pets,
            WorldConfigSO worldConfig,
            List<string> report)
        {
            bool dirty = false;

            // A. Xóa sạch bảng dọc cũ PetRosterPanel / PetShopPanel còn sót ở bất kỳ tầng con nào
            int removedLegacy = EditorAssetHelper.RemoveObjectsByNamesInScene(scene, "PetRosterPanel", "PetShopPanel");
            if (removedLegacy > 0)
            {
                report?.Add($"• 01_MainMenu: Đã xóa {removedLegacy} bảng cũ (PetRosterPanel/PetShopPanel) còn sót.");
                dirty = true;
            }

            MainMenuPresenter presenter = EditorAssetHelper.FindInScene<MainMenuPresenter>(scene);
            MainMenuView menuView = EditorAssetHelper.FindInScene<MainMenuView>(scene);
            LobbyCollectionPanelView collectionView = EditorAssetHelper.FindInScene<LobbyCollectionPanelView>(scene);

            if (presenter == null) report?.Add("  [LỖI] Không tìm thấy MainMenuPresenter trong 01_MainMenu!");
            if (menuView == null) report?.Add("  [LỖI] Không tìm thấy MainMenuView trong 01_MainMenu!");
            if (collectionView == null) report?.Add("  [LỖI] Không tìm thấy LobbyCollectionPanelView trong 01_MainMenu!");

            // B. Nạp đủ 6 Nhân vật (loại sạch phần tử null) + 4 Thú cưng vào MainMenuPresenter
            if (presenter != null)
            {
                SerializedObject pSO = new SerializedObject(presenter);
                SerializedProperty charsProp = pSO.FindProperty("_lobbyCharacters");
                int validOldChars = CountNonNullElements(charsProp);
                bool hadCollectionView = pSO.FindProperty("_collectionView").objectReferenceValue != null;

                pSO.FindProperty("_menuView").objectReferenceValue = menuView;
                pSO.FindProperty("_collectionView").objectReferenceValue = collectionView;
                if (worldConfig != null)
                    pSO.FindProperty("_worldConfig").objectReferenceValue = worldConfig;

                EditorAssetHelper.WriteObjectList(charsProp, characters);
                EditorAssetHelper.WriteObjectList(pSO.FindProperty("_lobbyPets"), pets);
                pSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(presenter);
                dirty = true;

                report?.Add($"• MainMenuPresenter: _lobbyCharacters hợp lệ {validOldChars} -> {characters.Count}, " +
                            $"_lobbyPets -> {pets.Count}, _collectionView={(hadCollectionView ? "OK" : "ĐÃ NỐI")}.");
            }

            // C. Nối MainMenuView & cập nhật trực tiếp PlayerPreview ngoài Edit Mode sang Char_Survivor Chibi mới
            CharacterDataSO defaultChar = characters.Count > 0 ? characters[0] : null;
            if (menuView != null)
            {
                SerializedObject vSO = new SerializedObject(menuView);

                Transform playerPreviewTr = EditorAssetHelper.FindTransformInScene(scene, "PlayerPreview");
                Transform petPreviewTr = EditorAssetHelper.FindTransformInScene(scene, "PetPreview");
                Transform heroNameTr = EditorAssetHelper.FindTransformInScene(scene, "HeroNameText");
                Transform heroPerkTr = EditorAssetHelper.FindTransformInScene(scene, "HeroPerkSummaryText");
                Transform petSummaryTr = EditorAssetHelper.FindTransformInScene(scene, "SelectedPetSummaryText");
                Transform stageTr = EditorAssetHelper.FindTransformInScene(scene, "CharacterPreviewStage");
                Transform leftShopBtnTr = EditorAssetHelper.FindTransformInScene(scene, "Left_PetShopButton");

                Image playerImg = playerPreviewTr != null ? playerPreviewTr.GetComponent<Image>() : null;
                Image petImg = petPreviewTr != null ? petPreviewTr.GetComponent<Image>() : null;
                TMP_Text heroNameTxt = heroNameTr != null ? heroNameTr.GetComponent<TMP_Text>() : null;
                TMP_Text heroPerkTxt = heroPerkTr != null ? heroPerkTr.GetComponent<TMP_Text>() : null;
                TMP_Text petSummaryTxt = petSummaryTr != null ? petSummaryTr.GetComponent<TMP_Text>() : null;

                Button stageBtn = null;
                if (stageTr != null)
                {
                    stageBtn = EditorAssetHelper.GetOrAddComponent<Button>(stageTr.gameObject);
                    if (!stageTr.TryGetComponent(out Image stageHitBg))
                    {
                        stageHitBg = stageTr.gameObject.AddComponent<Image>();
                        stageHitBg.color = new Color(1f, 1f, 1f, 0f);
                    }
                    stageHitBg.raycastTarget = true;
                }

                Button leftShopBtn = leftShopBtnTr != null ? leftShopBtnTr.GetComponent<Button>() : null;

                if (playerImg != null) vSO.FindProperty("_previewCharacterImage").objectReferenceValue = playerImg;
                if (petImg != null) vSO.FindProperty("_previewPetImage").objectReferenceValue = petImg;
                if (heroNameTxt != null) vSO.FindProperty("_heroNameText").objectReferenceValue = heroNameTxt;
                if (heroPerkTxt != null) vSO.FindProperty("_heroPerkSummaryText").objectReferenceValue = heroPerkTxt;
                if (petSummaryTxt != null) vSO.FindProperty("_selectedPetSummaryText").objectReferenceValue = petSummaryTxt;
                if (stageBtn != null) vSO.FindProperty("_previewStageButton").objectReferenceValue = stageBtn;
                if (leftShopBtn != null) vSO.FindProperty("_petShopButton").objectReferenceValue = leftShopBtn;

                vSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(menuView);

                if (defaultChar != null)
                {
                    Sprite targetPreview = defaultChar.previewSprite != null
                        ? defaultChar.previewSprite
                        : AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Characters/Preview_Char_Survivor.png");

                    if (playerImg != null && targetPreview != null)
                    {
                        string oldSprName = playerImg.sprite != null ? playerImg.sprite.name : "NULL";
                        playerImg.sprite = targetPreview;
                        playerImg.color = Color.white;
                        playerImg.preserveAspect = true;
                        playerImg.enabled = true;
                        EditorUtility.SetDirty(playerImg);
                        report?.Add($"• Sân khấu Sảnh chờ (PlayerPreview): '{oldSprName}' -> '{targetPreview.name}'.");
                    }

                    if (heroNameTxt != null)
                    {
                        heroNameTxt.text = defaultChar.displayName.ToUpperInvariant();
                        EditorUtility.SetDirty(heroNameTxt);
                    }

                    if (heroPerkTxt != null)
                    {
                        heroPerkTxt.text = LobbyCollectionService.BuildCompactLobbyCharacterLine(defaultChar);
                        EditorUtility.SetDirty(heroPerkTxt);
                    }
                }

                if (petImg != null)
                {
                    petImg.preserveAspect = true;
                    EditorUtility.SetDirty(petImg);
                }

                if (leftShopBtnTr != null)
                {
                    TMP_Text btnLabel = leftShopBtnTr.GetComponentInChildren<TMP_Text>(true);
                    if (btnLabel != null)
                    {
                        btnLabel.text = "NHÂN VẬT\n& THÚ CƯNG";
                        EditorUtility.SetDirty(btnLabel);
                    }
                }

                dirty = true;
            }

            // D. Kiểm tra & nối đủ 8 ô CarouselSlot_0..7 của LobbyCollectionPanelView
            if (collectionView != null)
            {
                SerializedObject cSO = new SerializedObject(collectionView);

                Transform panelTr = EditorAssetHelper.FindTransformInScene(scene, "LobbyCollectionPanel");
                if (panelTr != null && cSO.FindProperty("_panelRoot").objectReferenceValue == null)
                    cSO.FindProperty("_panelRoot").objectReferenceValue = panelTr.gameObject;

                List<CarouselItemSlotView> slots = new List<CarouselItemSlotView>(8);
                for (int i = 0; i < 8; i++)
                {
                    Transform slotTr = EditorAssetHelper.FindTransformInScene(scene, $"CarouselSlot_{i}");
                    if (slotTr == null) continue;

                    CarouselItemSlotView slotView = EditorAssetHelper.GetOrAddComponent<CarouselItemSlotView>(slotTr.gameObject);
                    WireCarouselSlot(slotView, slotTr);
                    slots.Add(slotView);
                }

                if (slots.Count > 0)
                    EditorAssetHelper.WriteObjectList(cSO.FindProperty("_carouselSlots"), slots);

                Transform revealArtTr = EditorAssetHelper.FindTransformInScene(scene, "RevealArtwork");
                if (revealArtTr != null && revealArtTr.TryGetComponent(out Image revealImg))
                {
                    revealImg.preserveAspect = true;
                    EditorUtility.SetDirty(revealImg);
                    if (cSO.FindProperty("_revealArtworkImage").objectReferenceValue == null)
                        cSO.FindProperty("_revealArtworkImage").objectReferenceValue = revealImg;
                }

                cSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(collectionView);
                dirty = true;

                report?.Add($"• LobbyCollectionPanelView: Đã nối chuẩn {slots.Count} ô CarouselSlot & bật preserveAspect.");
            }

            return dirty;
        }

        private static void WireCarouselSlot(CarouselItemSlotView slotView, Transform slotTr)
        {
            SerializedObject sSO = new SerializedObject(slotView);
            sSO.FindProperty("_slotRect").objectReferenceValue = slotTr.GetComponent<RectTransform>();

            Button btn = slotTr.GetComponent<Button>();
            if (btn != null) sSO.FindProperty("_clickButton").objectReferenceValue = btn;

            Transform artTr = slotTr.Find("Artwork");
            if (artTr != null && artTr.TryGetComponent(out Image artImg))
            {
                artImg.preserveAspect = true;
                EditorUtility.SetDirty(artImg);
                sSO.FindProperty("_artworkImage").objectReferenceValue = artImg;
            }

            Transform checkTr = slotTr.Find("EquippedMiniCheck");
            if (checkTr != null && checkTr.TryGetComponent(out Image checkImg))
                sSO.FindProperty("_equippedBadgeImage").objectReferenceValue = checkImg;

            Transform shadowTr = slotTr.Find("GroundShadow");
            if (shadowTr != null && shadowTr.TryGetComponent(out Image shadowImg))
                sSO.FindProperty("_groundShadowImage").objectReferenceValue = shadowImg;

            sSO.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(slotView);
        }

        private static void SyncGameplayAndPrefabCharacters(List<string> report)
        {
            if (File.Exists(PlayerPrefabPath))
            {
                List<CharacterDataSO> prefabChars = LoadSortedCharacters();
                GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
                try
                {
                    if (root.TryGetComponent(out PlayerCharacterController pcc))
                    {
                        SerializedObject so = new SerializedObject(pcc);
                        so.Update();
                        EditorAssetHelper.WriteObjectList(so.FindProperty("_allCharacters"), prefabChars);
                        so.ApplyModifiedPropertiesWithoutUndo();
                        PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
                        report?.Add($"• Player.prefab: Đã đồng bộ {prefabChars.Count} CharacterDataSO vào PlayerCharacterController.");
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            if (File.Exists(GameplayScenePath))
            {
                Scene gpScene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
                bool gpDirty = false;

                List<CharacterDataSO> gpChars = LoadSortedCharacters();
                PlayerCharacterController gpPcc = EditorAssetHelper.FindInScene<PlayerCharacterController>(gpScene);
                if (gpPcc != null)
                {
                    SerializedObject so = new SerializedObject(gpPcc);
                    so.Update();
                    EditorAssetHelper.WriteObjectList(so.FindProperty("_allCharacters"), gpChars);
                    so.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(gpPcc);
                    EditorUtility.SetDirty(gpPcc);
                    gpDirty = true;
                    report?.Add($"• 02_Gameplay.unity: Đã đồng bộ {gpChars.Count} CharacterDataSO vào Player.");
                }

                int clearedAnimalScaleOverrides = StripAnimalScaleOverridesInScene(gpScene);
                if (clearedAnimalScaleOverrides > 0)
                {
                    gpDirty = true;
                    report?.Add($"• 02_Gameplay.unity: Đã gỡ {clearedAnimalScaleOverrides} override tỷ lệ cũ trên Thú hoang để nhận đúng kích thước mới (1x1..1.5x2.4).");
                }

                if (gpDirty)
                    EditorSceneManager.SaveScene(gpScene, GameplayScenePath);
            }
        }

        private static int StripAnimalScaleOverridesInScene(Scene scene)
        {
            int stripped = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                if (roots[r] == null) continue;
                BaseAnimal[] animals = roots[r].GetComponentsInChildren<BaseAnimal>(true);
                for (int i = 0; i < animals.Length; i++)
                {
                    BaseAnimal ani = animals[i];
                    if (ani == null) continue;

                    GameObject instanceRoot = PrefabUtility.GetNearestPrefabInstanceRoot(ani.gameObject);
                    if (instanceRoot != null)
                    {
                        PropertyModification[] mods = PrefabUtility.GetPropertyModifications(instanceRoot);
                        if (mods != null && mods.Length > 0)
                        {
                            List<PropertyModification> kept = new List<PropertyModification>(mods.Length);
                            bool removedScale = false;
                            for (int m = 0; m < mods.Length; m++)
                            {
                                PropertyModification mod = mods[m];
                                if (mod != null &&
                                    mod.target == ani.transform &&
                                    mod.propertyPath != null &&
                                    mod.propertyPath.StartsWith("m_LocalScale", StringComparison.Ordinal))
                                {
                                    removedScale = true;
                                    continue;
                                }
                                kept.Add(mod);
                            }

                            if (removedScale)
                            {
                                PrefabUtility.SetPropertyModifications(instanceRoot, kept.ToArray());
                                stripped++;
                            }
                        }
                    }
                    else if (Vector3.Distance(ani.transform.localScale, Vector3.one) > 0.001f)
                    {
                        ani.transform.localScale = Vector3.one;
                        EditorUtility.SetDirty(ani.transform);
                        stripped++;
                    }
                }
            }
            return stripped;
        }

        private static List<CharacterDataSO> LoadSortedCharacters()
        {
            List<CharacterDataSO> raw = EditorAssetHelper.FindAllAssets<CharacterDataSO>();
            raw.Sort((a, b) =>
            {
                int ia = GetPreferredCharRank(a);
                int ib = GetPreferredCharRank(b);
                if (ia != ib) return ia.CompareTo(ib);
                return string.Compare(a.characterId, b.characterId, StringComparison.OrdinalIgnoreCase);
            });
            return raw;
        }

        private static int GetPreferredCharRank(CharacterDataSO c)
        {
            if (c == null) return 999;
            for (int i = 0; i < PreferredCharacterOrder.Length; i++)
            {
                if (string.Equals(c.characterId, PreferredCharacterOrder[i], StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return c.isDefaultUnlocked ? 0 : 100;
        }

        private static List<PetDataSO> LoadSortedPets()
        {
            List<PetDataSO> raw = EditorAssetHelper.FindAllAssets<PetDataSO>();
            raw.Sort((a, b) => ((int)a.petType).CompareTo((int)b.petType));
            return raw;
        }

        private static int CountNonNullElements(SerializedProperty arrayProp)
        {
            if (arrayProp == null || !arrayProp.isArray) return 0;
            int valid = 0;
            for (int i = 0; i < arrayProp.arraySize; i++)
            {
                if (arrayProp.GetArrayElementAtIndex(i).objectReferenceValue != null)
                    valid++;
            }
            return valid;
        }

        // ==================== NÂNG CẤP FONT TIẾNG VIỆT CHIBI SẮC NÉT (2048x2048 SDF) ====================

        /// <summary>
        /// Tự động tạo/kiểm tra bộ Font bo tròn tiếng Việt Nunito-Bold SDF (Atlas 2048x2048, Sampling 80pt, Padding 8)
        /// kèm gói ký hiệu UI (⚡◀▶⚙⏻) và đồng bộ 100% TMP_Text trên TMP Settings, Prefab & 3 Scene cốt lõi.
        /// </summary>
        public static void UpgradeAndBindCrispVietnameseFont(List<string> report = null)
        {
            EditorAssetHelper.EnsureFolder(FontsFolderPath);

            if (!File.Exists(ChibiSourceFontPath))
            {
                report?.Add($"  [CẢNH BÁO] Chưa tìm thấy file font gốc tại {ChibiSourceFontPath}.");
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<Font>(ChibiSourceFontPath) == null)
            {
                AssetDatabase.ImportAsset(ChibiSourceFontPath, ImportAssetOptions.ForceSynchronousImport);
            }

            if (AssetImporter.GetAtPath(ChibiSourceFontPath) is TrueTypeFontImporter ttfImporter && !ttfImporter.includeFontData)
            {
                ttfImporter.includeFontData = true;
                ttfImporter.SaveAndReimport();
            }

            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ChibiSourceFontPath);
            if (sourceFont == null)
            {
                report?.Add($"  [LỖI] Không thể nạp Unity Font từ {ChibiSourceFontPath}.");
                return;
            }

            TMP_FontAsset symbolsFallback = EnsureUiSymbolsFallbackFontAsset();
            TMP_FontAsset primaryFont = EnsurePrimaryChibiVietnameseFontAsset(sourceFont, symbolsFallback);
            if (primaryFont == null)
            {
                report?.Add("  [LỖI] Khởi tạo Nunito-Bold SDF (2048x2048) thất bại.");
                return;
            }

            UpdateTmpGlobalSettings(primaryFont, symbolsFallback);

            int updatedPrefabTexts = ApplyFontAcrossAllPrefabs(primaryFont);
            int updatedSceneTexts = ApplyFontAcrossCoreScenes();

            report?.Add($"• Font Chibi Tiếng Việt (Nunito-Bold SDF 2048x2048, 80pt): Đã cập nhật {updatedPrefabTexts} Text trên Prefab & {updatedSceneTexts} Text trên 3 Scene.");
        }

        private static TMP_FontAsset EnsurePrimaryChibiVietnameseFontAsset(Font sourceFont, TMP_FontAsset symbolsFallback)
        {
            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChibiFontAssetPath);
            bool isHealthy = fontAsset != null &&
                             fontAsset.material != null &&
                             fontAsset.atlasTextures != null &&
                             fontAsset.atlasTextures.Length > 0 &&
                             fontAsset.atlasTextures[0] != null &&
                             fontAsset.atlasWidth >= 2048 &&
                             fontAsset.atlasHeight >= 2048;

            if (!isHealthy)
            {
                if (File.Exists(ChibiFontAssetPath))
                    AssetDatabase.DeleteAsset(ChibiFontAssetPath);

                const int samplingSize = 80;
                const int padding = 8;
                const int atlasSize = 2048;

                fontAsset = TMP_FontAsset.CreateFontAsset(
                    sourceFont,
                    samplingSize,
                    padding,
                    GlyphRenderMode.SDFAA,
                    atlasSize,
                    atlasSize,
                    AtlasPopulationMode.Dynamic,
                    enableMultiAtlasSupport: true);

                if (fontAsset == null)
                    return null;

                fontAsset.name = "Nunito-Bold SDF";
                fontAsset.normalStyle = 0f;
                fontAsset.boldStyle = 0.2f;
                fontAsset.boldSpacing = 1.5f;

                Texture2D atlasTex = fontAsset.atlasTextures[0];
                atlasTex.name = "Nunito-Bold SDF Atlas";

                Material sdfMat = fontAsset.material;
                Shader desktopSdf = Shader.Find("TextMeshPro/Distance Field");
                if (desktopSdf != null)
                    sdfMat.shader = desktopSdf;

                sdfMat.name = "Nunito-Bold SDF Material";
                sdfMat.SetTexture(ShaderUtilities.ID_MainTex, atlasTex);
                sdfMat.SetFloat(ShaderUtilities.ID_TextureWidth, atlasSize);
                sdfMat.SetFloat(ShaderUtilities.ID_TextureHeight, atlasSize);
                sdfMat.SetFloat(ShaderUtilities.ID_GradientScale, padding + 1);
                sdfMat.SetFloat(ShaderUtilities.ID_WeightNormal, fontAsset.normalStyle);
                sdfMat.SetFloat(ShaderUtilities.ID_WeightBold, fontAsset.boldStyle);

                AssetDatabase.CreateAsset(fontAsset, ChibiFontAssetPath);
                AssetDatabase.AddObjectToAsset(atlasTex, fontAsset);
                AssetDatabase.AddObjectToAsset(sdfMat, fontAsset);
            }

            SetClearDynamicDataOnBuild(fontAsset, false);

            if (!fontAsset.HasCharacter('ự') || !fontAsset.HasCharacter('Ắ') || !fontAsset.HasCharacter('Đ'))
            {
                fontAsset.TryAddCharacters(PrewarmVietnameseCharset, out _);
            }

            EnsureAllAtlasSubAssetsSaved(fontAsset, "Nunito-Bold SDF Atlas");

            List<TMP_FontAsset> fallbacks = new List<TMP_FontAsset>(2);
            if (symbolsFallback != null)
                fallbacks.Add(symbolsFallback);

            TMP_FontAsset liberationSdf = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DefaultLiberationSdfPath);
            if (liberationSdf != null && !fallbacks.Contains(liberationSdf))
                fallbacks.Add(liberationSdf);

            fontAsset.fallbackFontAssetTable = fallbacks;

            if (fontAsset.material != null)
                EditorUtility.SetDirty(fontAsset.material);
            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();

            return fontAsset;
        }

        private static TMP_FontAsset EnsureUiSymbolsFallbackFontAsset()
        {
            TMP_FontAsset symAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChibiSymbolsFallbackPath);
            bool isHealthy = symAsset != null &&
                             symAsset.material != null &&
                             symAsset.atlasTextures != null &&
                             symAsset.atlasTextures.Length > 0 &&
                             symAsset.atlasTextures[0] != null &&
                             symAsset.HasCharacter('⚡');

            if (isHealthy)
                return symAsset;

            if (File.Exists(ChibiSymbolsFallbackPath))
                AssetDatabase.DeleteAsset(ChibiSymbolsFallbackPath);

            symAsset = TMP_FontAsset.CreateFontAsset("Segoe UI Symbol", "Regular", 64);
            if (symAsset == null)
                return null;

            symAsset.name = "ChibiVN_Symbols SDF";
            Texture2D atlasTex = symAsset.atlasTextures[0];
            atlasTex.name = "ChibiVN_Symbols SDF Atlas";

            Material sdfMat = symAsset.material;
            Shader desktopSdf = Shader.Find("TextMeshPro/Distance Field");
            if (desktopSdf != null)
                sdfMat.shader = desktopSdf;

            sdfMat.name = "ChibiVN_Symbols SDF Material";
            sdfMat.SetTexture(ShaderUtilities.ID_MainTex, atlasTex);
            sdfMat.SetFloat(ShaderUtilities.ID_TextureWidth, symAsset.atlasWidth);
            sdfMat.SetFloat(ShaderUtilities.ID_TextureHeight, symAsset.atlasHeight);
            sdfMat.SetFloat(ShaderUtilities.ID_GradientScale, symAsset.atlasPadding + 1);

            AssetDatabase.CreateAsset(symAsset, ChibiSymbolsFallbackPath);
            AssetDatabase.AddObjectToAsset(atlasTex, symAsset);
            AssetDatabase.AddObjectToAsset(sdfMat, symAsset);

            SetClearDynamicDataOnBuild(symAsset, false);
            symAsset.TryAddCharacters(PrewarmUiSymbolsCharset, out _);

            // Chốt sang Static sau khi đã bake đủ glyph icon để file hoàn toàn độc lập, không phụ thuộc font hệ điều hành khi Build
            symAsset.atlasPopulationMode = AtlasPopulationMode.Static;
            SerializedObject symSO = new SerializedObject(symAsset);
            SerializedProperty osPathProp = symSO.FindProperty("m_SourceFontFilePath");
            if (osPathProp != null) osPathProp.stringValue = string.Empty;
            symSO.ApplyModifiedPropertiesWithoutUndo();

            EnsureAllAtlasSubAssetsSaved(symAsset, "ChibiVN_Symbols SDF Atlas");
            EditorUtility.SetDirty(sdfMat);
            EditorUtility.SetDirty(symAsset);
            AssetDatabase.SaveAssets();

            return symAsset;
        }

        private static void SetClearDynamicDataOnBuild(TMP_FontAsset fontAsset, bool clearOnBuild)
        {
            if (fontAsset == null) return;
            SerializedObject so = new SerializedObject(fontAsset);
            SerializedProperty prop = so.FindProperty("m_ClearDynamicDataOnBuild");
            if (prop != null && prop.boolValue != clearOnBuild)
            {
                prop.boolValue = clearOnBuild;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void EnsureAllAtlasSubAssetsSaved(TMP_FontAsset fontAsset, string baseAtlasName)
        {
            if (fontAsset == null || fontAsset.atlasTextures == null) return;
            for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
            {
                Texture2D tex = fontAsset.atlasTextures[i];
                if (tex == null) continue;
                if (string.IsNullOrEmpty(tex.name))
                    tex.name = i == 0 ? baseAtlasName : $"{baseAtlasName} {i}";
                if (!AssetDatabase.Contains(tex))
                    AssetDatabase.AddObjectToAsset(tex, fontAsset);
                EditorUtility.SetDirty(tex);
            }
        }

        private static void UpdateTmpGlobalSettings(TMP_FontAsset primaryFont, TMP_FontAsset symbolsFallback)
        {
            UnityEngine.Object settingsObj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(TmpSettingsAssetPath);
            if (settingsObj == null || primaryFont == null) return;

            SerializedObject so = new SerializedObject(settingsObj);
            SerializedProperty defaultFontProp = so.FindProperty("m_defaultFontAsset");
            if (defaultFontProp != null)
                defaultFontProp.objectReferenceValue = primaryFont;

            SerializedProperty extraPadProp = so.FindProperty("m_enableExtraPadding");
            if (extraPadProp != null)
                extraPadProp.boolValue = true;

            SerializedProperty clearDynProp = so.FindProperty("m_ClearDynamicDataOnBuild");
            if (clearDynProp != null)
                clearDynProp.boolValue = false;

            List<TMP_FontAsset> globalFallbacks = new List<TMP_FontAsset>(2);
            if (symbolsFallback != null)
                globalFallbacks.Add(symbolsFallback);
            TMP_FontAsset liberationSdf = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DefaultLiberationSdfPath);
            if (liberationSdf != null)
                globalFallbacks.Add(liberationSdf);

            EditorAssetHelper.WriteObjectList(so.FindProperty("m_fallbackFontAssets"), globalFallbacks);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settingsObj);
        }

        private static int ApplyFontAcrossAllPrefabs(TMP_FontAsset targetFont)
        {
            if (targetFont == null) return 0;
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" });
            int totalUpdated = 0;

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    int changed = ApplyFontToHierarchy(root, targetFont, isLiveScene: false);
                    if (changed > 0)
                    {
                        totalUpdated += changed;
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            return totalUpdated;
        }

        private static int ApplyFontAcrossCoreScenes()
        {
            int totalUpdated = 0;

            for (int s = 0; s < CoreScenes.Length; s++)
            {
                string scenePath = CoreScenes[s];
                if (!File.Exists(scenePath)) continue;

                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                // Nạp lại TMP_FontAsset sau mỗi lệnh OpenScene(Single) để tránh lỗi native pointer bị UnloadUnusedAssets hủy
                TMP_FontAsset freshFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChibiFontAssetPath);
                if (freshFont == null) continue;

                int sceneChanged = 0;
                GameObject[] roots = scene.GetRootGameObjects();
                for (int r = 0; r < roots.Length; r++)
                {
                    sceneChanged += ApplyFontToHierarchy(roots[r], freshFont, isLiveScene: true);
                }

                if (sceneChanged > 0)
                {
                    totalUpdated += sceneChanged;
                    EditorSceneManager.SaveScene(scene, scenePath);
                }
            }

            return totalUpdated;
        }

        private static int ApplyFontToHierarchy(GameObject root, TMP_FontAsset targetFont, bool isLiveScene)
        {
            if (root == null || targetFont == null) return 0;

            int updated = 0;
            Material targetMat = targetFont.material;
            TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);

            for (int i = 0; i < texts.Length; i++)
            {
                TMP_Text txt = texts[i];
                if (txt == null) continue;

                bool changed = false;

                if (isLiveScene && txt.isActiveAndEnabled)
                {
                    if (txt.font != targetFont)
                    {
                        txt.font = targetFont;
                        changed = true;
                    }
                    if (targetMat != null && txt.fontSharedMaterial != targetMat)
                    {
                        txt.fontSharedMaterial = targetMat;
                        changed = true;
                    }
                    if (!txt.extraPadding)
                    {
                        txt.extraPadding = true;
                        changed = true;
                    }
                }

                SerializedObject so = new SerializedObject(txt);
                SerializedProperty fontProp = so.FindProperty("m_fontAsset");
                SerializedProperty matProp = so.FindProperty("m_sharedMaterial");
                SerializedProperty padProp = so.FindProperty("m_enableExtraPadding");

                bool soChanged = false;
                if (fontProp != null && fontProp.objectReferenceValue != targetFont)
                {
                    fontProp.objectReferenceValue = targetFont;
                    soChanged = true;
                }
                if (matProp != null && targetMat != null && matProp.objectReferenceValue != targetMat)
                {
                    matProp.objectReferenceValue = targetMat;
                    soChanged = true;
                }
                if (padProp != null && !padProp.boolValue)
                {
                    padProp.boolValue = true;
                    soChanged = true;
                }

                if (soChanged)
                {
                    so.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                }

                if (changed)
                {
                    if (isLiveScene)
                        PrefabUtility.RecordPrefabInstancePropertyModifications(txt);
                    EditorUtility.SetDirty(txt);
                    updated++;
                }
            }

            return updated;
        }

        // ==================== GIAO DIỆN TẠO PREFAB CHUẨN HÓA (FLYWEIGHT) ====================

        private void OnGUI()
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("CÔNG CỤ TẠO PREFAB CHUẨN HÓA (FLYWEIGHT)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Tự động tạo Prefab đúng chuẩn Layer, BoxCollider2D/CircleCollider2D tâm (x.5, y.5), WorldHealthBar2D và tự đăng ký vào SaveCatalog_Default.",
                MessageType.Info);

            EditorGUILayout.Space(6f);
            _kind = (PrefabTemplateKind)EditorGUILayout.EnumPopup("Loại Prefab", _kind);
            _prefabName = EditorGUILayout.TextField("Tên file Prefab", _prefabName);
            _sprite = (Sprite)EditorGUILayout.ObjectField("Sprite hiển thị", _sprite, typeof(Sprite), false);

            switch (_kind)
            {
                case PrefabTemplateKind.Building1x1:
                    _buildingData = (BuildingDataSO)EditorGUILayout.ObjectField("BuildingDataSO", _buildingData, typeof(BuildingDataSO), false);
                    break;
                case PrefabTemplateKind.ResourceNode:
                    _resourceData = (ResourceNodeDataSO)EditorGUILayout.ObjectField("ResourceNodeDataSO", _resourceData, typeof(ResourceNodeDataSO), false);
                    break;
                case PrefabTemplateKind.WildAnimal:
                    _animalData = (AnimalDataSO)EditorGUILayout.ObjectField("AnimalDataSO", _animalData, typeof(AnimalDataSO), false);
                    break;
            }

            EditorGUILayout.Space(12f);
            if (GUILayout.Button("TẠO PREFAB CHUẨN & ĐỒNG BỘ SAVECATALOG", GUILayout.Height(36f)))
            {
                CreateStandardizedPrefab();
            }
        }

        private void CreateStandardizedPrefab()
        {
            if (string.IsNullOrWhiteSpace(_prefabName))
            {
                EditorUtility.DisplayDialog("Thiếu tên Prefab", "Vui lòng nhập tên file Prefab.", "OK");
                return;
            }

            WorldConfigSO worldConfig = EditorAssetHelper.FindFirstAsset<WorldConfigSO>();
            GameObject itemDropPrefab = EditorAssetHelper.FindPrefabByName("Assets/_Project/Prefabs", "ItemDrop");
            string safeName = _prefabName.Trim();
            string targetFolder;

            GameObject tempRoot = new GameObject(safeName);
            try
            {
                SpriteRenderer sr = tempRoot.AddComponent<SpriteRenderer>();
                sr.sprite = _sprite;
                sr.sortingOrder = 5;

                if (_kind == PrefabTemplateKind.Building1x1)
                {
                    targetFolder = "Assets/_Project/Prefabs/Buildings";
                    int buildingLayer = LayerMask.NameToLayer("Building");
                    if (buildingLayer >= 0) tempRoot.layer = buildingLayer;

                    bool isDoor = _buildingData != null && _buildingData.category == BuildingCategory.Door;
                    BoxCollider2D col = tempRoot.AddComponent<BoxCollider2D>();
                    col.size = isDoor
                        ? new Vector2(0.96f, 0.42f)
                        : new Vector2(0.92f, 0.92f);

                    BaseBuilding bComp = isDoor
                        ? tempRoot.AddComponent<DoorBuilding>()
                        : tempRoot.AddComponent<BaseBuilding>();

                    SerializedObject bSO = new SerializedObject(bComp);
                    bSO.FindProperty("_data").objectReferenceValue = _buildingData;
                    bSO.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
                    if (isDoor)
                    {
                        bSO.FindProperty("_solidCollider").objectReferenceValue = col;
                        bSO.FindProperty("_visualRenderer").objectReferenceValue = sr;
                    }
                    bSO.ApplyModifiedPropertiesWithoutUndo();

                    WorldHealthBar2D hpBar = tempRoot.AddComponent<WorldHealthBar2D>();
                    WireHealthBar(hpBar, worldConfig);
                }
                else if (_kind == PrefabTemplateKind.ResourceNode)
                {
                    targetFolder = "Assets/_Project/Prefabs/World";
                    int resourceLayer = LayerMask.NameToLayer("Resource");
                    if (resourceLayer >= 0) tempRoot.layer = resourceLayer;

                    CircleCollider2D col = tempRoot.AddComponent<CircleCollider2D>();
                    col.radius = 0.42f;

                    ResourceNode rComp = tempRoot.AddComponent<ResourceNode>();
                    SerializedObject rSO = new SerializedObject(rComp);
                    rSO.FindProperty("_nodeData").objectReferenceValue = _resourceData;
                    rSO.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
                    rSO.FindProperty("_itemDropPrefab").objectReferenceValue = itemDropPrefab;
                    rSO.ApplyModifiedPropertiesWithoutUndo();
                }
                else
                {
                    targetFolder = "Assets/_Project/Prefabs/Animals";
                    int animalLayer = LayerMask.NameToLayer("Animal");
                    if (animalLayer < 0) animalLayer = LayerMask.NameToLayer("Enemy");
                    if (animalLayer >= 0) tempRoot.layer = animalLayer;

                    Rigidbody2D rb = tempRoot.AddComponent<Rigidbody2D>();
                    rb.gravityScale = 0f;
                    rb.constraints = RigidbodyConstraints2D.FreezeRotation;

                    CircleCollider2D col = tempRoot.AddComponent<CircleCollider2D>();
                    col.radius = 0.36f;

                    BaseAnimal aComp = tempRoot.AddComponent<BaseAnimal>();
                    SerializedObject aSO = new SerializedObject(aComp);
                    aSO.FindProperty("_data").objectReferenceValue = _animalData;
                    aSO.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
                    aSO.FindProperty("_itemDropPrefab").objectReferenceValue = itemDropPrefab;
                    aSO.FindProperty("_spriteRenderer").objectReferenceValue = sr;
                    aSO.ApplyModifiedPropertiesWithoutUndo();

                    WorldHealthBar2D hpBar = tempRoot.AddComponent<WorldHealthBar2D>();
                    WireHealthBar(hpBar, worldConfig);
                }

                EditorAssetHelper.EnsureFolder(targetFolder);
                string prefabPath = $"{targetFolder}/{safeName}.prefab";
                GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(tempRoot, prefabPath);

                if (_buildingData != null && _kind == PrefabTemplateKind.Building1x1)
                {
                    _buildingData.prefab = savedPrefab;
                    if (_sprite != null && _buildingData.icon == null) _buildingData.icon = _sprite;
                    EditorUtility.SetDirty(_buildingData);
                }

                SyncSaveCatalog(out _);
                AssetDatabase.SaveAssets();
                Selection.activeObject = savedPrefab;
                Debug.Log($"[PrefabCreator] Đã tạo Prefab chuẩn tại: {prefabPath}");
            }
            finally
            {
                DestroyImmediate(tempRoot);
            }
        }

        private static void WireHealthBar(WorldHealthBar2D hpBar, WorldConfigSO worldConfig)
        {
            if (hpBar == null || worldConfig == null) return;
            SerializedObject hbSO = new SerializedObject(hpBar);
            SerializedProperty wcProp = hbSO.FindProperty("_worldConfig");
            if (wcProp != null) wcProp.objectReferenceValue = worldConfig;
            hbSO.ApplyModifiedPropertiesWithoutUndo();
        }

        private static int CleanAndAuditAllPrefabs(out int totalPrefabs)
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" });
            totalPrefabs = guids.Length;
            int totalRemoved = 0;

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    int removed = EditorAssetHelper.RemoveAllMissingScriptsInHierarchy(root);
                    if (removed > 0)
                    {
                        totalRemoved += removed;
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            return totalRemoved;
        }

        private static int CleanLegacyNodesAndMissingScriptsInScenes()
        {
            int totalCleaned = 0;

            for (int s = 0; s < CoreScenes.Length; s++)
            {
                string scenePath = CoreScenes[s];
                if (!File.Exists(scenePath)) continue;

                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                bool modified = false;

                int removedLegacyPanels = EditorAssetHelper.RemoveObjectsByNamesInScene(scene, "PetRosterPanel", "PetShopPanel");
                if (removedLegacyPanels > 0)
                {
                    totalCleaned += removedLegacyPanels;
                    modified = true;
                }

                GameObject[] roots = scene.GetRootGameObjects();
                for (int r = 0; r < roots.Length; r++)
                {
                    GameObject root = roots[r];
                    if (root == null) continue;

                    int removedMissing = EditorAssetHelper.RemoveAllMissingScriptsInHierarchy(root);
                    if (removedMissing > 0)
                    {
                        totalCleaned += removedMissing;
                        modified = true;
                    }
                }

                if (modified)
                    EditorSceneManager.SaveScene(scene, scenePath);
            }

            return totalCleaned;
        }

        public static void SyncSaveCatalog(out string summary)
        {
            SaveCatalogSO catalog = EditorAssetHelper.FindFirstAsset<SaveCatalogSO>();
            if (catalog == null)
            {
                summary = "Không tìm thấy SaveCatalogSO";
                return;
            }

            catalog.items = EditorAssetHelper.FindAllAssets<ItemDataSO>();
            catalog.buildings = EditorAssetHelper.FindAllAssets<BuildingDataSO>();
            catalog.pets = EditorAssetHelper.FindAllAssets<PetDataSO>();
            catalog.characters = EditorAssetHelper.FindAllAssets<CharacterDataSO>();

            List<ResourcePrefabEntry> resEntries = new List<ResourcePrefabEntry>();
            string[] resGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/World" });
            for (int i = 0; i < resGuids.Length; i++)
            {
                GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(resGuids[i]));
                if (pf != null && pf.TryGetComponent(out ResourceNode node) &&
                    node.NodeData != null && !string.IsNullOrEmpty(node.NodeData.nodeId))
                {
                    resEntries.Add(new ResourcePrefabEntry { nodeId = node.NodeData.nodeId, prefab = pf });
                }
            }
            catalog.resourcePrefabs = resEntries;

            List<AnimalPrefabEntry> animalEntries = new List<AnimalPrefabEntry>();
            string[] aniGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Animals" });
            for (int i = 0; i < aniGuids.Length; i++)
            {
                GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(aniGuids[i]));
                if (pf != null && pf.TryGetComponent(out BaseAnimal animal) &&
                    animal.Data != null && !string.IsNullOrEmpty(animal.Data.animalId))
                {
                    animalEntries.Add(new AnimalPrefabEntry { animalId = animal.Data.animalId, prefab = pf });
                }
            }
            catalog.animalPrefabs = animalEntries;

            EditorUtility.SetDirty(catalog);
            summary = $"{catalog.items.Count} Items, {catalog.buildings.Count} Buildings, {catalog.characters.Count} Characters, {catalog.pets.Count} Pets, {resEntries.Count} Resources, {animalEntries.Count} Animals";
        }
    }
}
#endif
