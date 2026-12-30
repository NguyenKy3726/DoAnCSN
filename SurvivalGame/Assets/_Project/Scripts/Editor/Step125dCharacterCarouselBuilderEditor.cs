#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Systems.Grid;
using SurvivalGame.Systems.Save;
using SurvivalGame.UI;

namespace SurvivalGame.Editor
{
    /// <summary>
    /// Công cụ 1-Click Bước 12.5d:
    /// 1. Sinh 6 Nhân vật Flyweight (CharacterDataSO) + bộ Sprite Chibi có Mũ đặc trưng (hỗ trợ Silhouette bóng đen) + 6 Mũ Top-Down trong trận.
    /// 2. Nâng cấp Icon Silhouette rõ nét cho 4 Thú cưng Sảnh chờ & sinh Sprite 2 Máy quay Gacha + bộ Icon 3 Tab chuẩn Mine Survival.
    /// 3. Cập nhật SaveCatalog_Default, Player.prefab, 02_Gameplay (PlayerCharacterController + nhãn xác nhận Chơi lại bảng Pause).
    /// 4. Dựng màn hình Sưu tập Hàng ngang 3 Tab (Nhân vật | Thú cưng | Máy quay Gacha SP không trùng) trong 01_MainMenu.
    /// </summary>
    public static class Step125dCharacterCarouselBuilderEditor
    {
        private const string MainMenuScenePath = "Assets/_Project/Scenes/01_MainMenu.unity";
        private const string GameplayScenePath = "Assets/_Project/Scenes/02_Gameplay.unity";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Entities/Player.prefab";

        private const string UiArtFolder = "Assets/_Project/Art/UI";
        private const string CharArtFolder = "Assets/_Project/Art/Characters";
        private const string PetArtFolder = "Assets/_Project/Art/Pets";
        private const string CharSoFolder = "Assets/_Project/ScriptableObjects/Characters";

        private static readonly Color TurquoiseOverlayBg = new Color(0.24f, 0.75f, 0.80f, 0.98f);
        private static readonly Color TurquoiseHorizonBand = new Color(0.20f, 0.68f, 0.74f, 0.55f);
        private static readonly Color TealStatPillColor = new Color(0.15f, 0.54f, 0.60f, 0.86f);
        private static readonly Color GoldBtnColor = new Color(0.99f, 0.75f, 0.08f, 1f);
        private static readonly Color GreenBtnColor = new Color(0.24f, 0.70f, 0.30f, 1f);
        private static readonly Color BlueTabColor = new Color(0.38f, 0.68f, 0.86f, 1f);
        private static readonly Color DarkPillColor = new Color(0.18f, 0.28f, 0.34f, 0.92f);
        private static readonly Color OutlineInk = new Color(0.12f, 0.14f, 0.18f, 1f);

        private enum HatStyle
        {
            ExplorerBandana = 0,
            VikingHorns = 1,
            RangerFeather = 2,
            WinterUshanka = 3,
            EngineerHardhat = 4,
            MinerHeadlamp = 5
        }

        private struct CharacterSpec
        {
            public string Id;
            public string Name;
            public bool DefaultUnlocked;
            public Color OutfitColor;
            public Color HatPrimary;
            public Color HatAccent;
            public HatStyle Hat;
            public float BonusHP;
            public float BonusMelee;
            public float BonusSpeed;
            public float HungerThirstMult;
            public float NightTempMult;
            public float BuildSpeedMult;
            public float MiningMult;
            public string StatPill;
        }

        private class GeneratedArtBundle
        {
            public Sprite ArrowLeft;
            public Sprite TabHat;
            public Sprite TabCat;
            public Sprite TabDice;
            public Sprite CheckmarkGreen;
            public Sprite SoftShadow;
            public Sprite GachaMachineChar;
            public Sprite GachaMachinePet;
        }

        [MenuItem("SurvivalGame/12.5d Build Multi-Character + Horizontal Carousel & Gacha Shop (1-Click)", false, 129)]
        public static void BuildAll()
        {
            string previousScenePath = SceneManager.GetActiveScene().path;

            EnsureFolder("Assets/_Project/Art");
            EnsureFolder(UiArtFolder);
            EnsureFolder(CharArtFolder);
            EnsureFolder(PetArtFolder);
            EnsureFolder("Assets/_Project/ScriptableObjects");
            EnsureFolder(CharSoFolder);

            WorldConfigSO worldConfig = FindFirstAsset<WorldConfigSO>();
            if (worldConfig != null)
            {
                if (worldConfig.characterGachaSpCost <= 0) worldConfig.characterGachaSpCost = 1000;
                if (worldConfig.petGachaSpCost <= 0) worldConfig.petGachaSpCost = 1000;
                EditorUtility.SetDirty(worldConfig);
            }

            // 1. Sinh bộ Icon UI, 2 Máy Gacha, 6 Nhân vật (Preview + Mũ Top-Down) & 4 Icon Silhouette Thú cưng
            GeneratedArtBundle art = GenerateUiAndGachaSprites();
            List<CharacterDataSO> characters = GenerateSixCharacterAssets();
            List<PetDataSO> lobbyPets = UpgradeCanonicalLobbyPetIcons();

            // 2. Đăng ký 6 Nhân vật vào SaveCatalog_Default
            UpdateSaveCatalogCharacters(characters);

            // 3. Gắn PlayerCharacterController + HatVisual vào Player.prefab
            UpdatePlayerPrefab(characters);

            // 4. Cập nhật 02_Gameplay (PlayerCharacterController + nhãn xác nhận Chơi lại ở PausePanel)
            UpdateGameplayScene(characters);

            // 5. Dựng màn hình Sưu tập Hàng ngang 3 Tab & Gacha trong 01_MainMenu
            UpdateMainMenuScene(art, characters, lobbyPets, worldConfig);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (!string.IsNullOrEmpty(previousScenePath) && File.Exists(previousScenePath) &&
                SceneManager.GetActiveScene().path != previousScenePath)
            {
                EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
            }

            Debug.Log("[Step 12.5d] HOÀN TẤT 100%: Đã sinh 6 Nhân vật + Mũ, làm mới 4 Icon Pet, nối Player/SaveCatalog/Pause và dựng Sảnh chọn Hàng ngang 3 Tab & Máy Gacha SP!");
        }

        // ==================== 1. SINH 6 CHARACTER DATA SO & SPRITES ====================

        private static List<CharacterDataSO> GenerateSixCharacterAssets()
        {
            CharacterSpec[] specs = new CharacterSpec[]
            {
                new CharacterSpec
                {
                    Id = "Char_Survivor",
                    Name = "Người Sống Sót",
                    DefaultUnlocked = true,
                    OutfitColor = new Color(0.28f, 0.64f, 0.94f, 1f),
                    HatPrimary = new Color(0.20f, 0.48f, 0.84f, 1f),
                    HatAccent = new Color(0.94f, 0.30f, 0.26f, 1f),
                    Hat = HatStyle.ExplorerBandana,
                    BonusHP = 0f, BonusMelee = 0f, BonusSpeed = 0f,
                    HungerThirstMult = 1f, NightTempMult = 1f, BuildSpeedMult = 1f, MiningMult = 1f,
                    StatPill = "Chỉ số cân bằng chuẩn\n150 HP  •  20 Sát thương  •  Tốc chạy 4.0"
                },
                new CharacterSpec
                {
                    Id = "Char_Warrior",
                    Name = "Chiến Binh",
                    DefaultUnlocked = false,
                    OutfitColor = new Color(0.86f, 0.26f, 0.24f, 1f),
                    HatPrimary = new Color(0.52f, 0.56f, 0.64f, 1f),
                    HatAccent = new Color(0.96f, 0.92f, 0.78f, 1f),
                    Hat = HatStyle.VikingHorns,
                    BonusHP = 40f, BonusMelee = 5f, BonusSpeed = 0f,
                    HungerThirstMult = 1f, NightTempMult = 1f, BuildSpeedMult = 1f, MiningMult = 1f,
                    StatPill = "HP tối đa  +40\nSát thương cận chiến  +5"
                },
                new CharacterSpec
                {
                    Id = "Char_Scout",
                    Name = "Trinh Sát",
                    DefaultUnlocked = false,
                    OutfitColor = new Color(0.26f, 0.74f, 0.40f, 1f),
                    HatPrimary = new Color(0.18f, 0.54f, 0.28f, 1f),
                    HatAccent = new Color(0.98f, 0.82f, 0.22f, 1f),
                    Hat = HatStyle.RangerFeather,
                    BonusHP = 0f, BonusMelee = 0f, BonusSpeed = 0.6f,
                    HungerThirstMult = 0.85f, NightTempMult = 1f, BuildSpeedMult = 1f, MiningMult = 1f,
                    StatPill = "Tốc độ di chuyển  +0.6\nTốc độ tụt Đói & Khát  -15%"
                },
                new CharacterSpec
                {
                    Id = "Char_FrostGuard",
                    Name = "Thợ Săn Tuyết",
                    DefaultUnlocked = false,
                    OutfitColor = new Color(0.30f, 0.78f, 0.86f, 1f),
                    HatPrimary = new Color(0.24f, 0.56f, 0.72f, 1f),
                    HatAccent = new Color(0.95f, 0.96f, 0.98f, 1f),
                    Hat = HatStyle.WinterUshanka,
                    BonusHP = 25f, BonusMelee = 0f, BonusSpeed = 0f,
                    HungerThirstMult = 1f, NightTempMult = 0.65f, BuildSpeedMult = 1f, MiningMult = 1f,
                    StatPill = "HP tối đa  +25\nTụt Nhiệt độ ban đêm  -35%"
                },
                new CharacterSpec
                {
                    Id = "Char_Engineer",
                    Name = "Kỹ Sư",
                    DefaultUnlocked = false,
                    OutfitColor = new Color(0.94f, 0.56f, 0.16f, 1f),
                    HatPrimary = new Color(0.99f, 0.78f, 0.10f, 1f),
                    HatAccent = new Color(0.24f, 0.30f, 0.38f, 1f),
                    Hat = HatStyle.EngineerHardhat,
                    BonusHP = 20f, BonusMelee = 0f, BonusSpeed = 0f,
                    HungerThirstMult = 1f, NightTempMult = 1f, BuildSpeedMult = 1.25f, MiningMult = 1f,
                    StatPill = "HP tối đa  +20\nTốc độ đặt công trình  +25%"
                },
                new CharacterSpec
                {
                    Id = "Char_Prospector",
                    Name = "Thợ Mỏ",
                    DefaultUnlocked = false,
                    OutfitColor = new Color(0.68f, 0.44f, 0.24f, 1f),
                    HatPrimary = new Color(0.42f, 0.34f, 0.28f, 1f),
                    HatAccent = new Color(1.00f, 0.92f, 0.34f, 1f),
                    Hat = HatStyle.MinerHeadlamp,
                    BonusHP = 15f, BonusMelee = 0f, BonusSpeed = 0f,
                    HungerThirstMult = 1f, NightTempMult = 1f, BuildSpeedMult = 1f, MiningMult = 1.25f,
                    StatPill = "HP tối đa  +15\nSát thương khai thác mỏ  +25%"
                }
            };

            List<CharacterDataSO> results = new List<CharacterDataSO>(specs.Length);

            for (int i = 0; i < specs.Length; i++)
            {
                CharacterSpec s = specs[i];
                Sprite previewSpr = MakeCharacterPreviewSprite($"{CharArtFolder}/Preview_{s.Id}.png", s);
                Sprite hatTopDownSpr = MakeTopDownHatSprite($"{CharArtFolder}/HatTopDown_{s.Id}.png", s);

                string assetPath = $"{CharSoFolder}/{s.Id}.asset";
                CharacterDataSO so = AssetDatabase.LoadAssetAtPath<CharacterDataSO>(assetPath);
                if (so == null)
                {
                    so = ScriptableObject.CreateInstance<CharacterDataSO>();
                    AssetDatabase.CreateAsset(so, assetPath);
                }

                so.characterId = s.Id;
                so.displayName = s.Name;
                so.isDefaultUnlocked = s.DefaultUnlocked;
                so.previewSprite = previewSpr;
                so.inGameBodySprite = null;
                so.bodyTint = s.OutfitColor;
                so.handTint = new Color(0.96f, 0.80f, 0.66f, 1f);
                so.hatAccessorySprite = hatTopDownSpr;
                so.hatLocalOffset = new Vector2(0f, 0.02f);
                so.hatLocalScale = 1.0f;

                so.bonusMaxHP = s.BonusHP;
                so.bonusMeleeStrength = s.BonusMelee;
                so.bonusMoveSpeed = s.BonusSpeed;
                so.hungerThirstDrainMultiplier = s.HungerThirstMult;
                so.nightTempDrainMultiplier = s.NightTempMult;
                so.buildSpeedMultiplier = s.BuildSpeedMult;
                so.resourceMiningDamageMultiplier = s.MiningMult;
                so.statPillSummary = s.StatPill;

                EditorUtility.SetDirty(so);
                results.Add(so);
            }

            return results;
        }

        private static List<PetDataSO> UpgradeCanonicalLobbyPetIcons()
        {
            string[] canonicalIds = { "pet_miner", "pet_lucky", "pet_mechanic", "pet_combat" };
            string[] allGuids = AssetDatabase.FindAssets("t:PetDataSO");
            Dictionary<string, PetDataSO> map = new Dictionary<string, PetDataSO>();

            for (int i = 0; i < allGuids.Length; i++)
            {
                PetDataSO pet = AssetDatabase.LoadAssetAtPath<PetDataSO>(AssetDatabase.GUIDToAssetPath(allGuids[i]));
                if (pet != null && !string.IsNullOrEmpty(pet.petId))
                    map[pet.petId] = pet;
            }

            List<PetDataSO> ordered = new List<PetDataSO>(4);
            for (int i = 0; i < canonicalIds.Length; i++)
            {
                if (!map.TryGetValue(canonicalIds[i], out PetDataSO pet) || pet == null)
                    continue;

                Sprite cuteIcon = MakePetCarouselSprite($"{PetArtFolder}/Preview_{pet.petId}.png", pet.petType);
                if (cuteIcon != null)
                {
                    pet.icon = cuteIcon;
                    EditorUtility.SetDirty(pet);
                }
                ordered.Add(pet);
            }

            return ordered;
        }

        // ==================== 2. CẬP NHẬT SAVECATALOG, PLAYER PREFAB & 02_GAMEPLAY ====================

        private static void UpdateSaveCatalogCharacters(List<CharacterDataSO> characters)
        {
            SaveCatalogSO catalog = FindFirstAsset<SaveCatalogSO>();
            if (catalog == null) return;

            catalog.characters = new List<CharacterDataSO>(characters);
            EditorUtility.SetDirty(catalog);
        }

        private static void UpdatePlayerPrefab(List<CharacterDataSO> characters)
        {
            if (!File.Exists(PlayerPrefabPath)) return;

            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                WirePlayerObject(root, characters);
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpdateGameplayScene(List<CharacterDataSO> characters)
        {
            if (!File.Exists(GameplayScenePath)) return;

            Scene scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            PlayerCharacterController charCtrl = null;
            if (player != null)
            {
                charCtrl = WirePlayerObject(player.gameObject, characters);
                EditorUtility.SetDirty(player.gameObject);
            }

            CombatSwing swing = Object.FindFirstObjectByType<CombatSwing>();
            if (swing != null && charCtrl != null)
            {
                SerializedObject sSO = new SerializedObject(swing);
                sSO.FindProperty("_playerCharacter").objectReferenceValue = charCtrl;
                sSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(swing);
            }

            BuildingPlacementController placement = Object.FindFirstObjectByType<BuildingPlacementController>();
            if (placement != null && charCtrl != null)
            {
                SerializedObject bpSO = new SerializedObject(placement);
                bpSO.FindProperty("_playerCharacter").objectReferenceValue = charCtrl;
                bpSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(placement);
            }

            GameSaveManager saveMgr = Object.FindFirstObjectByType<GameSaveManager>();
            if (saveMgr != null && charCtrl != null)
            {
                SerializedObject smSO = new SerializedObject(saveMgr);
                smSO.FindProperty("_playerCharacter").objectReferenceValue = charCtrl;
                smSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(saveMgr);
            }

            // Nâng cấp nhãn xác nhận 2 bước cho nút Chơi lại trên PausePanelView
            PausePanelView pauseView = Object.FindFirstObjectByType<PausePanelView>();
            if (pauseView != null)
            {
                TMP_FontAsset font = FindProjectVietnameseFont();
                SerializedObject pvSO = new SerializedObject(pauseView);
                Button restartBtn = pvSO.FindProperty("_restartButton").objectReferenceValue as Button;
                if (restartBtn != null)
                {
                    if (restartBtn.TryGetComponent(out Image restartBg))
                        pvSO.FindProperty("_restartButtonBg").objectReferenceValue = restartBg;

                    Transform boxTr = restartBtn.transform.parent;
                    if (boxTr != null)
                    {
                        Transform oldConfirm = boxTr.Find("RestartConfirmLabel");
                        if (oldConfirm != null) Object.DestroyImmediate(oldConfirm.gameObject);

                        TMP_Text confirmTxt = CreateTMP(
                            "RestartConfirmLabel",
                            boxTr,
                            font,
                            "Bấm lại = Reset!",
                            13f,
                            new Color(0.82f, 0.16f, 0.14f, 1f),
                            TextAlignmentOptions.Center,
                            FontStyles.Bold);
                        SetAnchored(confirmTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(148f, 24f), new Vector2(72f, 16f));
                        confirmTxt.gameObject.SetActive(false);

                        pvSO.FindProperty("_restartConfirmLabel").objectReferenceValue = confirmTxt;
                    }
                }
                pvSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(pauseView);
            }

            EditorSceneManager.SaveScene(scene, GameplayScenePath);
        }

        private static PlayerCharacterController WirePlayerObject(GameObject playerObj, List<CharacterDataSO> characters)
        {
            PlayerCharacterController charCtrl = GetOrAddComponent<PlayerCharacterController>(playerObj);
            SerializedObject ccSO = new SerializedObject(charCtrl);
            SerializedProperty listProp = ccSO.FindProperty("_allCharacters");
            listProp.arraySize = characters.Count;
            for (int i = 0; i < characters.Count; i++)
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = characters[i];
            ccSO.ApplyModifiedPropertiesWithoutUndo();

            if (playerObj.TryGetComponent(out PlayerController pc))
            {
                SerializedObject pcSO = new SerializedObject(pc);
                Transform visualRoot = pcSO.FindProperty("_visualRoot").objectReferenceValue as Transform;
                if (visualRoot == null) visualRoot = playerObj.transform.Find("VisualRoot");

                if (visualRoot != null)
                {
                    Transform hatTr = visualRoot.Find("HatVisual");
                    if (hatTr == null)
                    {
                        GameObject hatObj = new GameObject("HatVisual");
                        hatTr = hatObj.transform;
                        hatTr.SetParent(visualRoot, false);
                        hatTr.localPosition = new Vector3(0f, 0.02f, 0f);
                        hatTr.localRotation = Quaternion.identity;
                        hatTr.localScale = Vector3.one;
                    }

                    SpriteRenderer hatSr = GetOrAddComponent<SpriteRenderer>(hatTr.gameObject);
                    Transform bodyTr = visualRoot.Find("BodyVisual");
                    if (bodyTr != null && bodyTr.TryGetComponent(out SpriteRenderer bodySr))
                    {
                        hatSr.sortingLayerID = bodySr.sortingLayerID;
                        hatSr.sortingOrder = bodySr.sortingOrder + 2;
                        if (bodySr.sharedMaterial != null)
                            hatSr.sharedMaterial = bodySr.sharedMaterial;
                    }
                    else
                    {
                        hatSr.sortingOrder = 12;
                    }

                    if (characters.Count > 0 && characters[0] != null)
                        hatSr.sprite = characters[0].hatAccessorySprite;

                    pcSO.FindProperty("_hatRenderer").objectReferenceValue = hatSr;
                    pcSO.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            return charCtrl;
        }

        // ==================== 3. DỰNG MÀN HÌNH SƯU TẬP HÀNG NGANG 3 TAB TRÊN 01_MAINMENU ====================

        private static void UpdateMainMenuScene(
            GeneratedArtBundle art,
            List<CharacterDataSO> characters,
            List<PetDataSO> pets,
            WorldConfigSO worldConfig)
        {
            if (!File.Exists(MainMenuScenePath)) return;

            Scene scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            MainMenuView menuView = Object.FindFirstObjectByType<MainMenuView>();
            MainMenuPresenter presenter = Object.FindFirstObjectByType<MainMenuPresenter>();
            Canvas canvas = menuView != null ? menuView.GetComponentInParent<Canvas>() : Object.FindFirstObjectByType<Canvas>();
            if (canvas == null || menuView == null || presenter == null) return;

            TMP_FontAsset font = FindProjectVietnameseFont();
            Sprite roundedSpr = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/UI_RoundedBox.png");
            Sprite pillSpr = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/UI_PillBar.png");
            Sprite circleSolid = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/UI_CircleSolid.png");
            Sprite circleRing = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/UI_CircleRing.png");
            Sprite spCoinSpr = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/Icon_SpCoin.png");
            Sprite parchmentSpr = AssetDatabase.LoadAssetAtPath<Sprite>(UiArtFolder + "/UI_Parchment.png");

            // A. Nâng cấp Sân khấu xem trước bên trái Sảnh chờ để hiển thị trực tiếp Nhân vật + Nội tại + Pet
            Transform previewStageTr = canvas.transform.Find("CharacterPreviewStage");
            Image previewCharImg = null;
            TMP_Text heroNameTxt = null;
            TMP_Text heroPerkTxt = null;
            Button previewStageBtn = null;

            if (previewStageTr != null)
            {
                Image stageHitbox = GetOrAddComponent<Image>(previewStageTr.gameObject);
                stageHitbox.color = new Color(1f, 1f, 1f, 0.004f);
                stageHitbox.raycastTarget = true;
                previewStageBtn = GetOrAddComponent<Button>(previewStageTr.gameObject);
                previewStageBtn.targetGraphic = stageHitbox;
                previewStageBtn.transition = Selectable.Transition.None;

                Transform playerPrevTr = previewStageTr.Find("PlayerPreview");
                if (playerPrevTr != null)
                {
                    playerPrevTr.TryGetComponent(out previewCharImg);
                    if (previewCharImg != null)
                    {
                        previewCharImg.preserveAspect = true;
                        SetAnchored(previewCharImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(188f, 188f), new Vector2(16f, 34f));
                        if (characters.Count > 0 && characters[0] != null && characters[0].previewSprite != null)
                            previewCharImg.sprite = characters[0].previewSprite;
                    }
                }

                Transform heroNameTr = previewStageTr.Find("HeroNameText");
                if (heroNameTr != null && heroNameTr.TryGetComponent(out heroNameTxt))
                {
                    SetAnchored(heroNameTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(360f, 36f), new Vector2(10f, -84f));
                    AddSoftOutline(heroNameTxt.gameObject);
                }

                Transform oldPerk = previewStageTr.Find("HeroPerkSummaryText");
                if (oldPerk != null) Object.DestroyImmediate(oldPerk.gameObject);

                heroPerkTxt = CreateTMP(
                    "HeroPerkSummaryText",
                    previewStageTr,
                    font,
                    "Chỉ số cân bằng chuẩn",
                    15f,
                    new Color(0.88f, 0.98f, 1f, 1f),
                    TextAlignmentOptions.Center,
                    FontStyles.Bold);
                SetAnchored(heroPerkTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(412f, 28f), new Vector2(10f, -114f));
                AddSoftOutline(heroPerkTxt.gameObject);

                Transform petSummaryTr = previewStageTr.Find("SelectedPetSummaryText");
                if (petSummaryTr != null && petSummaryTr.TryGetComponent(out TMP_Text petSumTxt))
                {
                    SetAnchored(petSumTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(380f, 28f), new Vector2(10f, -144f));
                    AddSoftOutline(petSumTxt.gameObject);
                }
            }

            // Cập nhật nút mở Sưu tập góc trên trái Sảnh chính (HERO / PET)
            Transform leftShopBtnTr = canvas.transform.Find("Left_PetShopButton");
            if (leftShopBtnTr != null)
            {
                Transform tagTr = leftShopBtnTr.Find("PetTag");
                if (tagTr != null && tagTr.TryGetComponent(out TMP_Text tagTxt))
                {
                    tagTxt.text = "SƯU TẬP";
                    tagTxt.fontSize = 13f;
                }
            }

            // Ẩn bảng dọc cũ PetShopPanel nếu còn trong Scene
            Transform legacyPetPanel = canvas.transform.Find("PetShopPanel");
            if (legacyPetPanel != null)
                legacyPetPanel.gameObject.SetActive(false);

            // B. Dọn bản cũ & dựng mới LobbyCollectionPanel chuẩn Mine Survival (1920x1080 chẵn)
            Transform oldCollection = canvas.transform.Find("LobbyCollectionPanel");
            if (oldCollection != null)
                Object.DestroyImmediate(oldCollection.gameObject);

            LobbyCollectionPanelView collectionView = BuildMineStyleCollectionOverlay(
                canvas.transform,
                font,
                roundedSpr,
                pillSpr,
                circleSolid,
                circleRing,
                spCoinSpr,
                parchmentSpr,
                art);

            // Đảm bảo 2 hộp thoại bảo vệ Save luôn nằm trên cùng Canvas
            Transform confirmNewTr = canvas.transform.Find("ConfirmNewGamePanel");
            if (confirmNewTr != null) confirmNewTr.SetAsLastSibling();
            Transform saveNoticeTr = canvas.transform.Find("SaveNoticePanel");
            if (saveNoticeTr != null) saveNoticeTr.SetAsLastSibling();

            // C. Nối dây MainMenuView & MainMenuPresenter
            SerializedObject mvSO = new SerializedObject(menuView);
            mvSO.FindProperty("_previewCharacterImage").objectReferenceValue = previewCharImg;
            mvSO.FindProperty("_heroNameText").objectReferenceValue = heroNameTxt;
            mvSO.FindProperty("_heroPerkSummaryText").objectReferenceValue = heroPerkTxt;
            mvSO.FindProperty("_previewStageButton").objectReferenceValue = previewStageBtn;
            mvSO.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(menuView);

            SerializedObject mpSO = new SerializedObject(presenter);
            mpSO.FindProperty("_menuView").objectReferenceValue = menuView;
            mpSO.FindProperty("_collectionView").objectReferenceValue = collectionView;
            if (worldConfig != null)
                mpSO.FindProperty("_worldConfig").objectReferenceValue = worldConfig;

            SerializedProperty charsProp = mpSO.FindProperty("_lobbyCharacters");
            charsProp.arraySize = characters.Count;
            for (int i = 0; i < characters.Count; i++)
                charsProp.GetArrayElementAtIndex(i).objectReferenceValue = characters[i];

            SerializedProperty petsProp = mpSO.FindProperty("_lobbyPets");
            petsProp.arraySize = pets.Count;
            for (int i = 0; i < pets.Count; i++)
                petsProp.GetArrayElementAtIndex(i).objectReferenceValue = pets[i];

            mpSO.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(presenter);

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        private static LobbyCollectionPanelView BuildMineStyleCollectionOverlay(
            Transform canvasTr,
            TMP_FontAsset font,
            Sprite roundedSpr,
            Sprite pillSpr,
            Sprite circleSolid,
            Sprite circleRing,
            Sprite spCoinSpr,
            Sprite parchmentSpr,
            GeneratedArtBundle art)
        {
            GameObject root = CreateUIObject("LobbyCollectionPanel", canvasTr);
            SetStretch(root.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            Image rootBg = root.AddComponent<Image>();
            rootBg.color = TurquoiseOverlayBg;
            rootBg.raycastTarget = true;

            // Dải nền chân trời xanh ngọc trầm nhẹ tạo chiều sâu sân khấu giống 3 ảnh mẫu
            GameObject horizon = CreateUIObject("HorizonBackdropBand", root.transform);
            SetAnchored(horizon.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 420f), new Vector2(0f, 210f));
            horizon.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            Image horizonImg = horizon.AddComponent<Image>();
            horizonImg.color = TurquoiseHorizonBand;
            horizonImg.raycastTarget = false;

            // 1. Nút tròn vàng Quay lại (←) góc trên trái (88x88 tại (36, -24))
            Button backBtn = CreateRoundIconButton("BackButton", root.transform, circleSolid, circleRing, GoldBtnColor, art.ArrowLeft, 88f);
            SetAnchored(backBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(88f, 88f), new Vector2(80f, -68f));

            // 2. Cụm 3 Tab vuông chính giữa cạnh trên ([Mũ/Nhân vật] | [Mèo/Thú cưng] | [Xúc xắc/Gacha])
            GameObject tabBar = CreateUIObject("TopCenter_Tabs", root.transform);
            SetAnchored(tabBar.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(312f, 88f), new Vector2(0f, -68f));
            HorizontalLayoutGroup tabLayout = tabBar.AddComponent<HorizontalLayoutGroup>();
            tabLayout.spacing = 24f;
            tabLayout.childAlignment = TextAnchor.MiddleCenter;
            tabLayout.childControlWidth = false;
            tabLayout.childControlHeight = false;

            Button charTabBtn = CreateSquareTabButton("Tab_Characters", tabBar.transform, roundedSpr, GoldBtnColor, art.TabHat, 88f, out Image charTabBg);
            Button petTabBtn = CreateSquareTabButton("Tab_Pets", tabBar.transform, roundedSpr, BlueTabColor, art.TabCat, 88f, out Image petTabBg);
            Button gachaTabBtn = CreateSquareTabButton("Tab_Gacha", tabBar.transform, roundedSpr, BlueTabColor, art.TabDice, 88f, out Image gachaTabBg);

            // 3. Thanh số dư SP góc trên phải (260x56)
            GameObject spPill = CreateUIObject("TopRight_CollectionSPPill", root.transform);
            SetAnchored(spPill.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(260f, 56f), new Vector2(-158f, -64f));
            Image spPillImg = spPill.AddComponent<Image>();
            spPillImg.sprite = pillSpr != null ? pillSpr : roundedSpr;
            spPillImg.type = Image.Type.Sliced;
            spPillImg.color = DarkPillColor;

            GameObject coinObj = CreateUIObject("SpCoinIcon", spPill.transform);
            SetAnchored(coinObj.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(40f, 40f), new Vector2(-28f, 0f));
            Image coinImg = coinObj.AddComponent<Image>();
            coinImg.sprite = spCoinSpr;
            coinImg.preserveAspect = true;
            coinImg.raycastTarget = false;

            TMP_Text spTxt = CreateTMP("SPValueText", spPill.transform, font, "0", 26f, Color.white, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            SetStretch(spTxt.rectTransform, 18f, 58f, 0f, 0f);

            // ==================== KHU A: DẢI TRƯỢT HÀNG NGANG (TAB 1 & TAB 2) ====================
            GameObject carouselRoot = CreateUIObject("CarouselSectionRoot", root.transform);
            SetStretch(carouselRoot.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);

            TMP_Text counterTxt = CreateTMP("OwnedCounterText", carouselRoot.transform, font, "1 / 6", 24f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(counterTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(240f, 32f), new Vector2(0f, 344f));
            AddSoftOutline(counterTxt.gameObject);

            TMP_Text titleTxt = CreateTMP("FocusedTitleText", carouselRoot.transform, font, "Người Sống Sót", 38f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(titleTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(680f, 52f), new Vector2(0f, 294f));
            AddSoftOutline(titleTxt.gameObject);

            GameObject trackObj = CreateUIObject("CarouselTrackRoot", carouselRoot.transform);
            RectTransform trackRt = trackObj.GetComponent<RectTransform>();
            SetAnchored(trackRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1680f, 320f), new Vector2(0f, 64f));

            List<CarouselItemSlotView> slots = new List<CarouselItemSlotView>(8);
            for (int i = 0; i < 8; i++)
            {
                slots.Add(BuildCarouselSlot(trackRt, i, art.SoftShadow, art.CheckmarkGreen));
            }

            // 2 nút điều hướng < và > hỗ trợ click nhanh trên PC
            Button prevBtn = CreateSimpleTextButton("PrevItemButton", carouselRoot.transform, circleSolid, new Color(0.14f, 0.48f, 0.54f, 0.72f), font, "<", 34f);
            SetAnchored(prevBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(72f, 72f), new Vector2(-816f, 64f));

            Button nextBtn = CreateSimpleTextButton("NextItemButton", carouselRoot.transform, circleSolid, new Color(0.14f, 0.48f, 0.54f, 0.72f), font, ">", 34f);
            SetAnchored(nextBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(72f, 72f), new Vector2(816f, 64f));

            // Khung Viên thuốc Chỉ số xanh ngọc dưới mục trung tâm (500x92)
            GameObject statPill = CreateUIObject("StatPillBox", carouselRoot.transform);
            SetAnchored(statPill.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(520f, 92f), new Vector2(0f, -172f));
            Image statPillImg = statPill.AddComponent<Image>();
            statPillImg.sprite = roundedSpr;
            statPillImg.type = Image.Type.Sliced;
            statPillImg.color = TealStatPillColor;
            statPillImg.raycastTarget = false;

            TMP_Text statPillTxt = CreateTMP("StatPillText", statPill.transform, font, "Chỉ số cân bằng chuẩn", 21f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetStretch(statPillTxt.rectTransform, 18f, 18f, 8f, 8f);
            AddSoftOutline(statPillTxt.gameObject);

            // Nút vàng lớn CHỌN ở đáy (400x96) + Dấu tích xanh lá ✔ bên phải nút
            Button selectBtn = CreateStyledActionButton("SelectActionButton", carouselRoot.transform, roundedSpr, GoldBtnColor, font, "CHỌN", 36f, out Image selectBg, out TMP_Text selectLbl);
            SetAnchored(selectBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(400f, 96f), new Vector2(0f, -304f));

            GameObject checkObj = CreateUIObject("EquippedCheckmark", carouselRoot.transform);
            SetAnchored(checkObj.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(68f, 68f), new Vector2(256f, -304f));
            Image checkImg = checkObj.AddComponent<Image>();
            checkImg.sprite = art.CheckmarkGreen;
            checkImg.preserveAspect = true;
            checkImg.raycastTarget = false;

            TMP_Text hintTxt = CreateTMP("CarouselHintText", carouselRoot.transform, font, string.Empty, 18f, new Color(1f, 0.96f, 0.66f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(hintTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(820f, 32f), new Vector2(0f, -384f));
            AddSoftOutline(hintTxt.gameObject);
            hintTxt.gameObject.SetActive(false);

            // ==================== KHU B: 2 MÁY QUAY GACHA SP (TAB 3 — CHUẨN ẢNH 3) ====================
            GameObject gachaRoot = CreateUIObject("GachaSectionRoot", root.transform);
            SetStretch(gachaRoot.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);

            BuildGachaStation(
                gachaRoot.transform,
                "CharacterGachaStation",
                new Vector2(-280f, 36f),
                art.GachaMachineChar,
                roundedSpr,
                spCoinSpr,
                font,
                "Quay Nhân Vật",
                out RectTransform charMachineRt,
                out TMP_Text charGachaTitle,
                out TMP_Text charGachaRem,
                out Button rollCharBtn,
                out Image rollCharBg,
                out TMP_Text rollCharCost,
                out GameObject rollCharCoin);

            BuildGachaStation(
                gachaRoot.transform,
                "PetGachaStation",
                new Vector2(280f, 36f),
                art.GachaMachinePet,
                roundedSpr,
                spCoinSpr,
                font,
                "Quay Thú Cưng",
                out RectTransform petMachineRt,
                out TMP_Text petGachaTitle,
                out TMP_Text petGachaRem,
                out Button rollPetBtn,
                out Image rollPetBg,
                out TMP_Text rollPetCost,
                out GameObject rollPetCoin);

            TMP_Text gachaNotice = CreateTMP("GachaNoticeText", gachaRoot.transform, font, string.Empty, 20f, new Color(1f, 0.96f, 0.68f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(gachaNotice.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1040f, 38f), new Vector2(0f, -396f));
            AddSoftOutline(gachaNotice.gameObject);
            gachaNotice.gameObject.SetActive(false);
            gachaRoot.SetActive(false);

            // ==================== KHU C: HỘP MỞ BÓNG TRÚNG THƯỞNG GACHA ====================
            GameObject revealOverlay = CreateUIObject("GachaRevealOverlay", root.transform);
            SetStretch(revealOverlay.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            Image revealDim = revealOverlay.AddComponent<Image>();
            revealDim.color = new Color(0.04f, 0.14f, 0.18f, 0.78f);
            revealDim.raycastTarget = true;

            GameObject revealCard = CreateUIObject("RevealCard", revealOverlay.transform);
            SetAnchored(revealCard.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(540f, 488f), Vector2.zero);
            Image revealCardBg = revealCard.AddComponent<Image>();
            revealCardBg.sprite = parchmentSpr != null ? parchmentSpr : roundedSpr;
            revealCardBg.type = Image.Type.Sliced;
            revealCardBg.color = Color.white;

            TMP_Text revealHeader = CreateTMP("RevealHeaderText", revealCard.transform, font, "MỞ KHÓA MỚI!", 30f, new Color(0.86f, 0.44f, 0.06f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(revealHeader.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(480f, 44f), new Vector2(0f, -40f));

            GameObject glowCircle = CreateUIObject("ArtworkCircle", revealCard.transform);
            SetAnchored(glowCircle.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(188f, 188f), new Vector2(0f, 64f));
            Image glowImg = glowCircle.AddComponent<Image>();
            glowImg.sprite = circleSolid;
            glowImg.color = new Color(0.24f, 0.74f, 0.80f, 0.28f);
            glowImg.raycastTarget = false;

            GameObject revealArtObj = CreateUIObject("RevealArtwork", revealCard.transform);
            SetAnchored(revealArtObj.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(172f, 172f), new Vector2(0f, 64f));
            Image revealArtImg = revealArtObj.AddComponent<Image>();
            revealArtImg.preserveAspect = true;
            revealArtImg.raycastTarget = false;

            TMP_Text revealName = CreateTMP("RevealNameText", revealCard.transform, font, "Chiến Binh", 28f, new Color(0.22f, 0.16f, 0.10f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(revealName.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(468f, 40f), new Vector2(0f, -54f));

            GameObject revealPerkBox = CreateUIObject("RevealPerkBox", revealCard.transform);
            SetAnchored(revealPerkBox.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(460f, 80f), new Vector2(0f, -120f));
            Image revealPerkBg = revealPerkBox.AddComponent<Image>();
            revealPerkBg.sprite = roundedSpr;
            revealPerkBg.type = Image.Type.Sliced;
            revealPerkBg.color = TealStatPillColor;

            TMP_Text revealPerkTxt = CreateTMP("RevealPerkText", revealPerkBox.transform, font, string.Empty, 18f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetStretch(revealPerkTxt.rectTransform, 14f, 14f, 6f, 6f);

            Button equipNowBtn = CreateStyledActionButton("EquipNowButton", revealCard.transform, roundedSpr, GreenBtnColor, font, "TRANG BỊ NGAY", 20f, out _, out _);
            SetAnchored(equipNowBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(220f, 56f), new Vector2(-120f, 44f));

            Button contRollBtn = CreateStyledActionButton("ContinueRollButton", revealCard.transform, roundedSpr, GoldBtnColor, font, "TIẾP TỤC QUAY", 20f, out _, out _);
            SetAnchored(contRollBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(220f, 56f), new Vector2(120f, 44f));

            revealOverlay.SetActive(false);
            root.SetActive(false);

            // Gắn & nối dây LobbyCollectionPanelView
            LobbyCollectionPanelView view = root.AddComponent<LobbyCollectionPanelView>();
            SerializedObject vSO = new SerializedObject(view);
            vSO.FindProperty("_panelRoot").objectReferenceValue = root;
            vSO.FindProperty("_backButton").objectReferenceValue = backBtn;
            vSO.FindProperty("_spBalanceText").objectReferenceValue = spTxt;

            vSO.FindProperty("_characterTabButton").objectReferenceValue = charTabBtn;
            vSO.FindProperty("_characterTabBg").objectReferenceValue = charTabBg;
            vSO.FindProperty("_petTabButton").objectReferenceValue = petTabBtn;
            vSO.FindProperty("_petTabBg").objectReferenceValue = petTabBg;
            vSO.FindProperty("_gachaTabButton").objectReferenceValue = gachaTabBtn;
            vSO.FindProperty("_gachaTabBg").objectReferenceValue = gachaTabBg;

            vSO.FindProperty("_carouselSectionRoot").objectReferenceValue = carouselRoot;
            vSO.FindProperty("_ownedCounterText").objectReferenceValue = counterTxt;
            vSO.FindProperty("_focusedTitleText").objectReferenceValue = titleTxt;
            vSO.FindProperty("_carouselTrackRoot").objectReferenceValue = trackRt;

            SerializedProperty slotsProp = vSO.FindProperty("_carouselSlots");
            slotsProp.arraySize = slots.Count;
            for (int i = 0; i < slots.Count; i++)
                slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];

            vSO.FindProperty("_prevItemButton").objectReferenceValue = prevBtn;
            vSO.FindProperty("_nextItemButton").objectReferenceValue = nextBtn;
            vSO.FindProperty("_statPillText").objectReferenceValue = statPillTxt;
            vSO.FindProperty("_selectActionButton").objectReferenceValue = selectBtn;
            vSO.FindProperty("_selectActionBg").objectReferenceValue = selectBg;
            vSO.FindProperty("_selectActionLabel").objectReferenceValue = selectLbl;
            vSO.FindProperty("_equippedCheckmarkRoot").objectReferenceValue = checkObj;
            vSO.FindProperty("_carouselHintText").objectReferenceValue = hintTxt;

            vSO.FindProperty("_gachaSectionRoot").objectReferenceValue = gachaRoot;
            vSO.FindProperty("_charMachineRect").objectReferenceValue = charMachineRt;
            vSO.FindProperty("_charGachaTitleText").objectReferenceValue = charGachaTitle;
            vSO.FindProperty("_charGachaRemainingText").objectReferenceValue = charGachaRem;
            vSO.FindProperty("_rollCharacterButton").objectReferenceValue = rollCharBtn;
            vSO.FindProperty("_rollCharacterBtnBg").objectReferenceValue = rollCharBg;
            vSO.FindProperty("_rollCharacterCostText").objectReferenceValue = rollCharCost;
            vSO.FindProperty("_rollCharacterCoinIcon").objectReferenceValue = rollCharCoin;

            vSO.FindProperty("_petMachineRect").objectReferenceValue = petMachineRt;
            vSO.FindProperty("_petGachaTitleText").objectReferenceValue = petGachaTitle;
            vSO.FindProperty("_petGachaRemainingText").objectReferenceValue = petGachaRem;
            vSO.FindProperty("_rollPetButton").objectReferenceValue = rollPetBtn;
            vSO.FindProperty("_rollPetBtnBg").objectReferenceValue = rollPetBg;
            vSO.FindProperty("_rollPetCostText").objectReferenceValue = rollPetCost;
            vSO.FindProperty("_rollPetCoinIcon").objectReferenceValue = rollPetCoin;
            vSO.FindProperty("_gachaNoticeText").objectReferenceValue = gachaNotice;

            vSO.FindProperty("_gachaRevealRoot").objectReferenceValue = revealOverlay;
            vSO.FindProperty("_revealHeaderText").objectReferenceValue = revealHeader;
            vSO.FindProperty("_revealArtworkImage").objectReferenceValue = revealArtImg;
            vSO.FindProperty("_revealNameText").objectReferenceValue = revealName;
            vSO.FindProperty("_revealPerkText").objectReferenceValue = revealPerkTxt;
            vSO.FindProperty("_revealEquipNowButton").objectReferenceValue = equipNowBtn;
            vSO.FindProperty("_revealContinueButton").objectReferenceValue = contRollBtn;
            vSO.ApplyModifiedPropertiesWithoutUndo();

            return view;
        }

        private static CarouselItemSlotView BuildCarouselSlot(Transform parent, int index, Sprite shadowSpr, Sprite checkSpr)
        {
            GameObject slotObj = CreateUIObject($"CarouselSlot_{index}", parent);
            RectTransform rt = slotObj.GetComponent<RectTransform>();
            SetAnchored(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(156f, 156f), Vector2.zero);

            Image hitbox = slotObj.AddComponent<Image>();
            hitbox.color = new Color(1f, 1f, 1f, 0.003f);
            hitbox.raycastTarget = true;

            Button btn = slotObj.AddComponent<Button>();
            btn.targetGraphic = hitbox;
            btn.transition = Selectable.Transition.None;

            GameObject shadowObj = CreateUIObject("GroundShadow", slotObj.transform);
            SetAnchored(shadowObj.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(116f, 32f), new Vector2(0f, -64f));
            Image shadowImg = shadowObj.AddComponent<Image>();
            shadowImg.sprite = shadowSpr;
            shadowImg.color = new Color(0.05f, 0.24f, 0.28f, 0.26f);
            shadowImg.raycastTarget = false;

            GameObject artObj = CreateUIObject("Artwork", slotObj.transform);
            SetAnchored(artObj.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(144f, 144f), Vector2.zero);
            Image artImg = artObj.AddComponent<Image>();
            artImg.preserveAspect = true;
            artImg.raycastTarget = false;

            GameObject eqObj = CreateUIObject("EquippedMiniCheck", slotObj.transform);
            SetAnchored(eqObj.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(36f, 36f), new Vector2(-12f, 16f));
            Image eqImg = eqObj.AddComponent<Image>();
            eqImg.sprite = checkSpr;
            eqImg.preserveAspect = true;
            eqImg.raycastTarget = false;
            eqObj.SetActive(false);

            CarouselItemSlotView slotView = slotObj.AddComponent<CarouselItemSlotView>();
            SerializedObject sSO = new SerializedObject(slotView);
            sSO.FindProperty("_slotRect").objectReferenceValue = rt;
            sSO.FindProperty("_clickButton").objectReferenceValue = btn;
            sSO.FindProperty("_artworkImage").objectReferenceValue = artImg;
            sSO.FindProperty("_equippedBadgeImage").objectReferenceValue = eqImg;
            sSO.FindProperty("_groundShadowImage").objectReferenceValue = shadowImg;
            sSO.ApplyModifiedPropertiesWithoutUndo();

            return slotView;
        }

        private static void BuildGachaStation(
            Transform parent,
            string stationName,
            Vector2 centerOffset,
            Sprite machineSprite,
            Sprite roundedSpr,
            Sprite spCoinSpr,
            TMP_FontAsset font,
            string defaultTitle,
            out RectTransform machineRt,
            out TMP_Text titleTxt,
            out TMP_Text remainingTxt,
            out Button rollBtn,
            out Image rollBtnBg,
            out TMP_Text rollCostTxt,
            out GameObject coinObj)
        {
            GameObject station = CreateUIObject(stationName, parent);
            SetAnchored(station.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(400f, 620f), centerOffset);

            GameObject machineObj = CreateUIObject("MachineArt", station.transform);
            machineRt = machineObj.GetComponent<RectTransform>();
            SetAnchored(machineRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(288f, 360f), new Vector2(0f, 84f));
            Image machineImg = machineObj.AddComponent<Image>();
            machineImg.sprite = machineSprite;
            machineImg.preserveAspect = true;
            machineImg.raycastTarget = false;

            titleTxt = CreateTMP("StationTitleText", station.transform, font, defaultTitle, 28f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(titleTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(360f, 38f), new Vector2(0f, -132f));
            AddSoftOutline(titleTxt.gameObject);

            remainingTxt = CreateTMP("RemainingCountText", station.transform, font, "Chưa mở: 5 / 5", 17f, new Color(0.90f, 0.99f, 1f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(remainingTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(380f, 28f), new Vector2(0f, -168f));
            AddSoftOutline(remainingTxt.gameObject);

            GameObject btnObj = CreateUIObject("RollGachaButton", station.transform);
            SetAnchored(btnObj.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(328f, 92f), new Vector2(0f, -248f));
            rollBtnBg = btnObj.AddComponent<Image>();
            rollBtnBg.sprite = roundedSpr;
            rollBtnBg.type = Image.Type.Sliced;
            rollBtnBg.color = GoldBtnColor;

            rollBtn = btnObj.AddComponent<Button>();
            rollBtn.targetGraphic = rollBtnBg;

            rollCostTxt = CreateTMP("CostText", btnObj.transform, font, "1,000", 34f, new Color(0.84f, 0.14f, 0.08f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(rollCostTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(240f, 64f), new Vector2(-18f, 0f));

            coinObj = CreateUIObject("CoinIcon", btnObj.transform);
            SetAnchored(coinObj.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(48f, 48f), new Vector2(-42f, 0f));
            Image coinImg = coinObj.AddComponent<Image>();
            coinImg.sprite = spCoinSpr;
            coinImg.preserveAspect = true;
            coinImg.raycastTarget = false;
        }

        // ==================== 4. PROCEDURAL RGBA32 ART GENERATOR ====================

        private static GeneratedArtBundle GenerateUiAndGachaSprites()
        {
            GeneratedArtBundle b = new GeneratedArtBundle();
            b.ArrowLeft = MakeArrowLeftSprite(UiArtFolder + "/Icon_ArrowLeft.png");
            b.TabHat = MakeTabHatSprite(UiArtFolder + "/Icon_TabHat.png");
            b.TabCat = MakeTabCatSprite(UiArtFolder + "/Icon_TabCat.png");
            b.TabDice = MakeTabDiceSprite(UiArtFolder + "/Icon_TabDice.png");
            b.CheckmarkGreen = MakeCheckmarkSprite(UiArtFolder + "/Icon_CheckmarkGreen.png");
            b.SoftShadow = MakeSoftShadowSprite(UiArtFolder + "/UI_SoftEllipseShadow.png");
            b.GachaMachineChar = MakeGachaMachineSprite(UiArtFolder + "/UI_GachaMachine_Character.png", isPetMachine: false);
            b.GachaMachinePet = MakeGachaMachineSprite(UiArtFolder + "/UI_GachaMachine_Pet.png", isPetMachine: true);
            return b;
        }

        private static Sprite MakeCharacterPreviewSprite(string path, CharacterSpec spec)
        {
            const int S = 192;
            Texture2D tex = NewClearTex(S, S);
            Color skin = new Color(0.98f, 0.83f, 0.68f, 1f);
            Color blush = new Color(0.96f, 0.56f, 0.56f, 0.85f);

            // Thân áo tròn trịa Chibi
            DrawFilledEllipseWithOutline(tex, 96f, 52f, 40f, 32f, spec.OutfitColor, OutlineInk, 4f);
            // Đai áo / cổ áo sáng màu
            DrawFilledEllipse(tex, 96f, 58f, 14f, 18f, Color.Lerp(spec.OutfitColor, Color.white, 0.32f));

            // 2 Bàn tay tròn Chibi hai bên
            DrawFilledCircleWithOutline(tex, 48f, 56f, 14f, skin, OutlineInk, 3.5f);
            DrawFilledCircleWithOutline(tex, 144f, 56f, 14f, skin, OutlineInk, 3.5f);

            // Đầu tròn Chibi lớn chuẩn starve.io
            DrawFilledCircleWithOutline(tex, 96f, 106f, 44f, skin, OutlineInk, 4.5f);

            // Đôi mắt to + điểm sáng trắng + má hồng
            DrawFilledCircle(tex, 79f, 101f, 6.5f, OutlineInk);
            DrawFilledCircle(tex, 113f, 101f, 6.5f, OutlineInk);
            DrawFilledCircle(tex, 77f, 103f, 2.2f, Color.white);
            DrawFilledCircle(tex, 111f, 103f, 2.2f, Color.white);
            DrawFilledEllipse(tex, 67f, 92f, 7f, 4f, blush);
            DrawFilledEllipse(tex, 125f, 92f, 7f, 4f, blush);

            // Vẽ Mũ đặc trưng (tạo Silhouette bóng đen cực kỳ khác biệt giữa 6 nhân vật!)
            switch (spec.Hat)
            {
                case HatStyle.ExplorerBandana:
                    // Nón lưỡi trai thám hiểm + dải băng đỏ + nút băng bay bên trái
                    DrawFilledEllipseWithOutline(tex, 96f, 140f, 45f, 22f, spec.HatPrimary, OutlineInk, 4f);
                    DrawFilledEllipseWithOutline(tex, 112f, 132f, 34f, 10f, spec.HatAccent, OutlineInk, 3f);
                    DrawThickSegmentWithOutline(tex, new Vector2(52f, 132f), new Vector2(30f, 144f), 6f, spec.HatAccent, OutlineInk, 3f);
                    DrawThickSegmentWithOutline(tex, new Vector2(52f, 128f), new Vector2(32f, 122f), 5f, spec.HatAccent, OutlineInk, 3f);
                    break;

                case HatStyle.VikingHorns:
                    // Mũ sắt Chiến Binh có 2 sừng cong vút 2 bên (Silhouette không thể nhầm lẫn!)
                    DrawThickSegmentWithOutline(tex, new Vector2(56f, 136f), new Vector2(26f, 166f), 10f, spec.HatAccent, OutlineInk, 4f);
                    DrawThickSegmentWithOutline(tex, new Vector2(136f, 136f), new Vector2(166f, 166f), 10f, spec.HatAccent, OutlineInk, 4f);
                    DrawFilledCircleWithOutline(tex, 25f, 168f, 6f, spec.HatAccent, OutlineInk, 3f);
                    DrawFilledCircleWithOutline(tex, 167f, 168f, 6f, spec.HatAccent, OutlineInk, 3f);
                    DrawFilledEllipseWithOutline(tex, 96f, 140f, 46f, 25f, spec.HatPrimary, OutlineInk, 4f);
                    DrawFilledRectWithOutline(tex, 96f, 126f, 12f, 22f, Color.Lerp(spec.HatPrimary, Color.white, 0.25f), OutlineInk, 3f);
                    break;

                case HatStyle.RangerFeather:
                    // Mũ vành rộng Trinh Sát + Lông vũ dài vươn cao bên phải
                    DrawThickSegmentWithOutline(tex, new Vector2(126f, 142f), new Vector2(162f, 178f), 9f, spec.HatAccent, OutlineInk, 3.5f);
                    DrawFilledEllipseWithOutline(tex, 96f, 132f, 60f, 12f, spec.HatPrimary, OutlineInk, 4f);
                    DrawFilledEllipseWithOutline(tex, 96f, 148f, 36f, 22f, spec.HatPrimary, OutlineInk, 4f);
                    break;

                case HatStyle.WinterUshanka:
                    // Mũ lông mùa đông Ushanka có 2 tai mũ rủ ấm áp 2 bên má
                    DrawFilledEllipseWithOutline(tex, 50f, 114f, 13f, 26f, spec.HatPrimary, OutlineInk, 3.5f);
                    DrawFilledEllipseWithOutline(tex, 142f, 114f, 13f, 26f, spec.HatPrimary, OutlineInk, 3.5f);
                    DrawFilledEllipseWithOutline(tex, 96f, 144f, 48f, 26f, spec.HatPrimary, OutlineInk, 4f);
                    DrawFilledRectWithOutline(tex, 96f, 134f, 68f, 22f, spec.HatAccent, OutlineInk, 3.5f);
                    break;

                case HatStyle.EngineerHardhat:
                    // Mũ bảo hộ công trường Kỹ Sư có gờ đỉnh + kính bảo hộ Goggles
                    DrawFilledEllipseWithOutline(tex, 96f, 130f, 52f, 11f, spec.HatPrimary, OutlineInk, 4f);
                    DrawFilledEllipseWithOutline(tex, 96f, 146f, 43f, 24f, spec.HatPrimary, OutlineInk, 4f);
                    DrawFilledRectWithOutline(tex, 96f, 162f, 18f, 16f, Color.Lerp(spec.HatPrimary, Color.white, 0.25f), OutlineInk, 3f);
                    DrawFilledCircleWithOutline(tex, 80f, 134f, 11f, spec.HatAccent, OutlineInk, 3f);
                    DrawFilledCircleWithOutline(tex, 112f, 134f, 11f, spec.HatAccent, OutlineInk, 3f);
                    DrawFilledCircle(tex, 80f, 134f, 6f, new Color(0.55f, 0.88f, 1f, 1f));
                    DrawFilledCircle(tex, 112f, 134f, 6f, new Color(0.55f, 0.88f, 1f, 1f));
                    break;

                case HatStyle.MinerHeadlamp:
                    // Mũ Thợ Mỏ có đèn pin tròn lớn phát sáng trên trán + chóp ăng-ten nhỏ
                    DrawFilledEllipseWithOutline(tex, 96f, 132f, 50f, 11f, spec.HatPrimary, OutlineInk, 4f);
                    DrawFilledEllipseWithOutline(tex, 96f, 146f, 44f, 24f, spec.HatPrimary, OutlineInk, 4f);
                    DrawFilledCircleWithOutline(tex, 96f, 146f, 15f, OutlineInk, OutlineInk, 2f);
                    DrawFilledCircle(tex, 96f, 146f, 11f, spec.HatAccent);
                    DrawFilledCircle(tex, 96f, 146f, 6f, Color.white);
                    break;
            }

            return SaveSpriteAsset(tex, path, pixelsPerUnit: 100f);
        }

        private static Sprite MakeTopDownHatSprite(string path, CharacterSpec spec)
        {
            // Hướng nhìn trước mặt của VisualRoot là trục +Y (phía trên ảnh 128x128)
            const int S = 128;
            Texture2D tex = NewClearTex(S, S);

            switch (spec.Hat)
            {
                case HatStyle.ExplorerBandana:
                    // Vành lưỡi trai hướng lên +Y & dải băng đỏ buộc phía sau -Y
                    DrawFilledEllipseWithOutline(tex, 64f, 82f, 26f, 18f, spec.HatAccent, OutlineInk, 3f);
                    DrawFilledCircleWithOutline(tex, 64f, 64f, 32f, spec.HatPrimary, OutlineInk, 3.5f);
                    DrawThickSegmentWithOutline(tex, new Vector2(54f, 32f), new Vector2(42f, 16f), 5f, spec.HatAccent, OutlineInk, 2.5f);
                    DrawThickSegmentWithOutline(tex, new Vector2(74f, 32f), new Vector2(86f, 16f), 5f, spec.HatAccent, OutlineInk, 2.5f);
                    break;

                case HatStyle.VikingHorns:
                    // 2 sừng trắng cong ra phía trước (+Y) từ hai bên mũ sắt
                    DrawThickSegmentWithOutline(tex, new Vector2(32f, 64f), new Vector2(14f, 92f), 8f, spec.HatAccent, OutlineInk, 3f);
                    DrawThickSegmentWithOutline(tex, new Vector2(96f, 64f), new Vector2(114f, 92f), 8f, spec.HatAccent, OutlineInk, 3f);
                    DrawFilledCircleWithOutline(tex, 64f, 64f, 33f, spec.HatPrimary, OutlineInk, 3.5f);
                    DrawFilledRectWithOutline(tex, 64f, 64f, 10f, 56f, Color.Lerp(spec.HatPrimary, Color.white, 0.25f), OutlineInk, 2.5f);
                    break;

                case HatStyle.RangerFeather:
                    // Mũ vành tròn + chiếc lông vũ vàng cài bên phải
                    DrawFilledCircleWithOutline(tex, 64f, 64f, 38f, spec.HatPrimary, OutlineInk, 3.5f);
                    DrawFilledCircleWithOutline(tex, 64f, 64f, 24f, Color.Lerp(spec.HatPrimary, Color.white, 0.18f), OutlineInk, 2.5f);
                    DrawThickSegmentWithOutline(tex, new Vector2(84f, 56f), new Vector2(108f, 30f), 7f, spec.HatAccent, OutlineInk, 2.5f);
                    break;

                case HatStyle.WinterUshanka:
                    // Đệm lông trắng phía trước (+Y) + 2 bọc tai dày hai bên
                    DrawFilledEllipseWithOutline(tex, 28f, 62f, 10f, 22f, spec.HatAccent, OutlineInk, 3f);
                    DrawFilledEllipseWithOutline(tex, 100f, 62f, 10f, 22f, spec.HatAccent, OutlineInk, 3f);
                    DrawFilledCircleWithOutline(tex, 64f, 62f, 33f, spec.HatPrimary, OutlineInk, 3.5f);
                    DrawFilledEllipseWithOutline(tex, 64f, 86f, 26f, 11f, spec.HatAccent, OutlineInk, 3f);
                    break;

                case HatStyle.EngineerHardhat:
                    // Vành lưỡi trai công trường phía trước (+Y) + sóng mũ bảo hộ giữa đỉnh
                    DrawFilledEllipseWithOutline(tex, 64f, 86f, 26f, 14f, spec.HatPrimary, OutlineInk, 3f);
                    DrawFilledCircleWithOutline(tex, 64f, 62f, 33f, spec.HatPrimary, OutlineInk, 3.5f);
                    DrawFilledRectWithOutline(tex, 64f, 62f, 14f, 50f, Color.Lerp(spec.HatPrimary, Color.white, 0.25f), OutlineInk, 2.5f);
                    break;

                case HatStyle.MinerHeadlamp:
                    // Mũ thợ mỏ + đèn pha sáng rực ở mũi trước (+Y)
                    DrawFilledCircleWithOutline(tex, 64f, 62f, 33f, spec.HatPrimary, OutlineInk, 3.5f);
                    DrawFilledCircleWithOutline(tex, 64f, 88f, 12f, spec.HatAccent, OutlineInk, 3f);
                    DrawFilledCircle(tex, 64f, 90f, 6f, Color.white);
                    break;
            }

            return SaveSpriteAsset(tex, path, pixelsPerUnit: 128f);
        }

        private static Sprite MakePetCarouselSprite(string path, PetType type)
        {
            const int S = 176;
            Texture2D tex = NewClearTex(S, S);

            switch (type)
            {
                case PetType.Miner:
                    // Chuột Chũi Khai Thác đội mũ thợ mỏ vàng + hai móng đào đất
                    Color moleFur = new Color(0.54f, 0.38f, 0.28f, 1f);
                    DrawFilledEllipseWithOutline(tex, 42f, 56f, 16f, 11f, new Color(0.94f, 0.76f, 0.68f, 1f), OutlineInk, 3.5f);
                    DrawFilledEllipseWithOutline(tex, 134f, 56f, 16f, 11f, new Color(0.94f, 0.76f, 0.68f, 1f), OutlineInk, 3.5f);
                    DrawFilledEllipseWithOutline(tex, 88f, 78f, 44f, 42f, moleFur, OutlineInk, 4f);
                    DrawFilledEllipse(tex, 88f, 66f, 26f, 22f, new Color(0.76f, 0.60f, 0.48f, 1f));
                    DrawFilledCircleWithOutline(tex, 88f, 84f, 10f, new Color(0.96f, 0.52f, 0.58f, 1f), OutlineInk, 3f);
                    DrawFilledCircle(tex, 70f, 94f, 5.5f, OutlineInk);
                    DrawFilledCircle(tex, 106f, 94f, 5.5f, OutlineInk);
                    // Mũ thợ mỏ có đèn trên đầu
                    DrawFilledEllipseWithOutline(tex, 88f, 118f, 42f, 20f, new Color(0.99f, 0.78f, 0.10f, 1f), OutlineInk, 4f);
                    DrawFilledCircleWithOutline(tex, 88f, 122f, 10f, new Color(1f, 0.96f, 0.56f, 1f), OutlineInk, 3f);
                    break;

                case PetType.Lucky:
                    // Heo Đốm Nơ Đỏ May Mắn (lấy cảm hứng trực tiếp từ Dalmatian Pig Ảnh 1!)
                    Color pigBase = new Color(0.98f, 0.92f, 0.92f, 1f);
                    Color bowRed = new Color(0.86f, 0.18f, 0.18f, 1f);
                    // Chân nhỏ + đuôi xoăn
                    DrawFilledRectWithOutline(tex, 64f, 34f, 14f, 18f, pigBase, OutlineInk, 3.5f);
                    DrawFilledRectWithOutline(tex, 112f, 34f, 14f, 18f, pigBase, OutlineInk, 3.5f);
                    DrawThickSegmentWithOutline(tex, new Vector2(132f, 76f), new Vector2(150f, 88f), 5f, new Color(0.96f, 0.62f, 0.68f, 1f), OutlineInk, 3f);
                    // Tai heo
                    DrawFilledTriangleWithOutline(tex, new Vector2(52f, 108f), new Vector2(38f, 134f), new Vector2(72f, 122f), OutlineInk, OutlineInk, 3f);
                    DrawFilledTriangleWithOutline(tex, new Vector2(124f, 108f), new Vector2(138f, 134f), new Vector2(104f, 122f), pigBase, OutlineInk, 3.5f);
                    // Thân heo tròn + đốm đen
                    DrawFilledEllipseWithOutline(tex, 88f, 78f, 48f, 40f, pigBase, OutlineInk, 4f);
                    DrawFilledCircle(tex, 110f, 88f, 14f, new Color(0.20f, 0.20f, 0.22f, 1f));
                    DrawFilledCircle(tex, 66f, 94f, 12f, new Color(0.20f, 0.20f, 0.22f, 1f));
                    // Mũi hồng bầu dục
                    DrawFilledEllipseWithOutline(tex, 80f, 68f, 16f, 11f, new Color(0.98f, 0.64f, 0.70f, 1f), OutlineInk, 3f);
                    DrawFilledCircle(tex, 75f, 68f, 2.5f, OutlineInk);
                    DrawFilledCircle(tex, 85f, 68f, 2.5f, OutlineInk);
                    DrawFilledCircle(tex, 64f, 84f, 5.5f, OutlineInk);
                    DrawFilledCircle(tex, 100f, 84f, 5.5f, OutlineInk);
                    // Chiếc Nơ Đỏ lớn trên đỉnh đầu!
                    DrawFilledEllipseWithOutline(tex, 68f, 130f, 22f, 13f, bowRed, OutlineInk, 3.5f);
                    DrawFilledEllipseWithOutline(tex, 108f, 130f, 22f, 13f, bowRed, OutlineInk, 3.5f);
                    DrawFilledCircleWithOutline(tex, 88f, 128f, 10f, bowRed, OutlineInk, 3.5f);
                    break;

                case PetType.Mechanic:
                    // Gấu Trúc Đỏ / Cáo Thợ Máy đeo kính bảo hộ xanh + tai nhọn lớn
                    Color foxOrange = new Color(0.94f, 0.48f, 0.18f, 1f);
                    Color cream = new Color(0.98f, 0.94f, 0.86f, 1f);
                    // Đuôi bông xù bên phải
                    DrawFilledEllipseWithOutline(tex, 138f, 66f, 22f, 16f, foxOrange, OutlineInk, 3.5f);
                    // 2 Tai nhọn lớn
                    DrawFilledTriangleWithOutline(tex, new Vector2(48f, 108f), new Vector2(36f, 150f), new Vector2(76f, 124f), foxOrange, OutlineInk, 4f);
                    DrawFilledTriangleWithOutline(tex, new Vector2(128f, 108f), new Vector2(140f, 150f), new Vector2(100f, 124f), foxOrange, OutlineInk, 4f);
                    // Thân & đầu
                    DrawFilledEllipseWithOutline(tex, 88f, 78f, 44f, 40f, foxOrange, OutlineInk, 4f);
                    DrawFilledEllipse(tex, 88f, 64f, 28f, 20f, cream);
                    DrawFilledCircle(tex, 72f, 82f, 5.5f, OutlineInk);
                    DrawFilledCircle(tex, 104f, 82f, 5.5f, OutlineInk);
                    DrawFilledCircle(tex, 88f, 70f, 5f, OutlineInk);
                    // Kính bảo hộ Thợ máy trên trán
                    DrawFilledCircleWithOutline(tex, 73f, 108f, 12f, new Color(0.32f, 0.38f, 0.46f, 1f), OutlineInk, 3f);
                    DrawFilledCircleWithOutline(tex, 103f, 108f, 12f, new Color(0.32f, 0.38f, 0.46f, 1f), OutlineInk, 3f);
                    DrawFilledCircle(tex, 73f, 108f, 7f, new Color(0.46f, 0.90f, 1f, 1f));
                    DrawFilledCircle(tex, 103f, 108f, 7f, new Color(0.46f, 0.90f, 1f, 1f));
                    break;

                default:
                    // Sói Con Vệ Sĩ bờm lông bạc + vòng cổ đinh tán chiến binh
                    Color wolfBlueGrey = new Color(0.42f, 0.50f, 0.62f, 1f);
                    Color wolfLight = new Color(0.88f, 0.92f, 0.96f, 1f);
                    // 2 Tai sói dựng đứng + chỏm bờm đầu
                    DrawFilledTriangleWithOutline(tex, new Vector2(48f, 106f), new Vector2(42f, 152f), new Vector2(76f, 124f), wolfBlueGrey, OutlineInk, 4f);
                    DrawFilledTriangleWithOutline(tex, new Vector2(128f, 106f), new Vector2(134f, 152f), new Vector2(100f, 124f), wolfBlueGrey, OutlineInk, 4f);
                    DrawFilledTriangleWithOutline(tex, new Vector2(76f, 122f), new Vector2(88f, 148f), new Vector2(100f, 122f), wolfLight, OutlineInk, 3.5f);
                    // Lông má nhọn hai bên tạo Silhouette sói ngầu
                    DrawFilledTriangleWithOutline(tex, new Vector2(48f, 88f), new Vector2(24f, 76f), new Vector2(52f, 64f), wolfLight, OutlineInk, 3.5f);
                    DrawFilledTriangleWithOutline(tex, new Vector2(128f, 88f), new Vector2(152f, 76f), new Vector2(124f, 64f), wolfLight, OutlineInk, 3.5f);
                    // Đầu & thân
                    DrawFilledEllipseWithOutline(tex, 88f, 80f, 44f, 40f, wolfBlueGrey, OutlineInk, 4f);
                    DrawFilledEllipse(tex, 88f, 66f, 26f, 20f, wolfLight);
                    // Vòng cổ đỏ chiến binh
                    DrawFilledRectWithOutline(tex, 88f, 44f, 56f, 12f, new Color(0.84f, 0.20f, 0.18f, 1f), OutlineInk, 3f);
                    DrawFilledCircleWithOutline(tex, 88f, 40f, 7f, GoldBtnColor, OutlineInk, 2.5f);
                    // Mắt sắc & mũi sói
                    DrawFilledCircle(tex, 72f, 84f, 6f, OutlineInk);
                    DrawFilledCircle(tex, 104f, 84f, 6f, OutlineInk);
                    DrawFilledCircle(tex, 70f, 86f, 2f, Color.white);
                    DrawFilledCircle(tex, 102f, 86f, 2f, Color.white);
                    DrawFilledCircle(tex, 88f, 72f, 6f, OutlineInk);
                    break;
            }

            return SaveSpriteAsset(tex, path, pixelsPerUnit: 100f);
        }

        private static Sprite MakeGachaMachineSprite(string path, bool isPetMachine)
        {
            // Máy Gacha chuẩn Ảnh 3: Đế máy + Lồng kính trong suốt chứa bóng Capsule + Mũ xanh (hoặc Vịt vàng) trên nắp!
            const int W = 256;
            const int H = 320;
            Texture2D tex = NewClearTex(W, H);

            Color bodyColor = isPetMachine ? new Color(0.90f, 0.22f, 0.20f, 1f) : new Color(0.16f, 0.44f, 0.92f, 1f);
            Color baseRimColor = isPetMachine ? new Color(0.96f, 0.76f, 0.14f, 1f) : new Color(0.72f, 0.78f, 0.86f, 1f);
            Color glassTint = new Color(0.82f, 0.95f, 1.00f, 0.76f);
            Color silver = new Color(0.78f, 0.82f, 0.88f, 1f);

            // Đế dưới cùng
            DrawFilledRectWithOutline(tex, 128f, 28f, 168f, 22f, baseRimColor, OutlineInk, 4f);
            // Thân máy dưới
            DrawFilledRectWithOutline(tex, 128f, 78f, 148f, 84f, bodyColor, OutlineInk, 4f);
            // Cửa lấy bóng màu tối ở giữa dưới
            DrawFilledRectWithOutline(tex, 128f, 58f, 48f, 42f, new Color(0.16f, 0.18f, 0.22f, 1f), baseRimColor, 4f);
            // Núm vặn đồng xu tròn bạc
            DrawFilledCircleWithOutline(tex, 128f, 98f, 16f, silver, OutlineInk, 3.5f);
            DrawFilledRect(tex, 128f, 98f, 20f, 6f, OutlineInk);

            // Gờ đỡ lồng kính
            DrawFilledRectWithOutline(tex, 128f, 124f, 162f, 16f, silver, OutlineInk, 3.5f);

            // Lồng kính chứa bóng Gacha
            DrawFilledRectWithOutline(tex, 128f, 184f, 152f, 108f, glassTint, silver, 5f);

            // Các quả bóng Capsule 2 nửa màu bên trong lồng kính
            Vector2[] ballCenters =
            {
                new Vector2(84f, 152f), new Vector2(128f, 150f), new Vector2(170f, 154f),
                new Vector2(102f, 186f), new Vector2(150f, 188f), new Vector2(78f, 194f),
                new Vector2(126f, 216f), new Vector2(168f, 214f)
            };
            for (int i = 0; i < ballCenters.Length; i++)
            {
                Vector2 c = ballCenters[i];
                DrawFilledCircleWithOutline(tex, c.x, c.y, 20f, Color.white, OutlineInk, 2.5f);
                DrawTopHalfCircle(tex, c.x, c.y, 17.5f, bodyColor);
            }

            // Vệt bóng kính chéo trắng mờ
            DrawThickSegment(tex, new Vector2(72f, 224f), new Vector2(96f, 150f), 5f, new Color(1f, 1f, 1f, 0.55f));

            // Nắp máy trên cùng
            DrawFilledRectWithOutline(tex, 128f, 248f, 164f, 24f, bodyColor, OutlineInk, 4f);

            // Biểu tượng trên đỉnh nắp: Mũ xanh (Get Hat) hoặc Chim/Vịt vàng (Get Pet) chuẩn Ảnh 3!
            if (!isPetMachine)
            {
                Color hatBlue = new Color(0.14f, 0.36f, 0.84f, 1f);
                DrawFilledEllipseWithOutline(tex, 128f, 268f, 56f, 12f, hatBlue, OutlineInk, 3.5f);
                DrawFilledEllipseWithOutline(tex, 128f, 286f, 34f, 20f, hatBlue, OutlineInk, 3.5f);
                DrawFilledRect(tex, 128f, 274f, 58f, 7f, new Color(0.08f, 0.20f, 0.52f, 1f));
            }
            else
            {
                Color chickGold = new Color(0.99f, 0.82f, 0.16f, 1f);
                DrawFilledEllipseWithOutline(tex, 130f, 276f, 28f, 20f, chickGold, OutlineInk, 3.5f);
                DrawFilledCircleWithOutline(tex, 114f, 294f, 16f, chickGold, OutlineInk, 3.5f);
                DrawFilledTriangleWithOutline(tex, new Vector2(98f, 296f), new Vector2(86f, 292f), new Vector2(98f, 288f), new Color(0.96f, 0.48f, 0.12f, 1f), OutlineInk, 2.5f);
                DrawFilledCircle(tex, 110f, 297f, 3f, OutlineInk);
            }

            return SaveSpriteAsset(tex, path, pixelsPerUnit: 100f);
        }

        private static Sprite MakeArrowLeftSprite(string path)
        {
            Texture2D tex = NewClearTex(64, 64);
            DrawThickSegment(tex, new Vector2(46f, 32f), new Vector2(18f, 32f), 5.5f, Color.white);
            DrawThickSegment(tex, new Vector2(30f, 46f), new Vector2(16f, 32f), 5.5f, Color.white);
            DrawThickSegment(tex, new Vector2(30f, 18f), new Vector2(16f, 32f), 5.5f, Color.white);
            return SaveSpriteAsset(tex, path, 100f);
        }

        private static Sprite MakeTabHatSprite(string path)
        {
            Texture2D tex = NewClearTex(64, 64);
            DrawFilledEllipse(tex, 32f, 18f, 25f, 6f, Color.white);
            DrawFilledRect(tex, 32f, 34f, 28f, 26f, Color.white);
            DrawFilledEllipse(tex, 32f, 47f, 14f, 4f, Color.white);
            return SaveSpriteAsset(tex, path, 100f);
        }

        private static Sprite MakeTabCatSprite(string path)
        {
            Texture2D tex = NewClearTex(64, 64);
            DrawFilledTriangle(tex, new Vector2(14f, 34f), new Vector2(18f, 52f), new Vector2(28f, 40f), Color.white);
            DrawFilledTriangle(tex, new Vector2(50f, 34f), new Vector2(46f, 52f), new Vector2(36f, 40f), Color.white);
            DrawFilledEllipse(tex, 32f, 28f, 18f, 15f, Color.white);
            DrawThickSegment(tex, new Vector2(8f, 28f), new Vector2(18f, 28f), 1.8f, Color.white);
            DrawThickSegment(tex, new Vector2(46f, 28f), new Vector2(56f, 28f), 1.8f, Color.white);
            // Hai mắt rỗng để hiện màu nền Tab xuyên qua giống Ảnh 1
            EraseCircle(tex, 25f, 30f, 3.0f);
            EraseCircle(tex, 39f, 30f, 3.0f);
            return SaveSpriteAsset(tex, path, 100f);
        }

        private static Sprite MakeTabDiceSprite(string path)
        {
            Texture2D tex = NewClearTex(64, 64);
            DrawFilledRect(tex, 32f, 32f, 38f, 38f, Color.white);
            EraseCircle(tex, 22f, 42f, 3.6f);
            EraseCircle(tex, 32f, 32f, 3.6f);
            EraseCircle(tex, 42f, 22f, 3.6f);
            EraseCircle(tex, 42f, 42f, 3.6f);
            EraseCircle(tex, 22f, 22f, 3.6f);
            return SaveSpriteAsset(tex, path, 100f);
        }

        private static Sprite MakeCheckmarkSprite(string path)
        {
            Texture2D tex = NewClearTex(64, 64);
            Color lime = new Color(0.58f, 0.92f, 0.16f, 1f);
            DrawThickSegmentWithOutline(tex, new Vector2(12f, 32f), new Vector2(26f, 16f), 6.5f, lime, OutlineInk, 2.5f);
            DrawThickSegmentWithOutline(tex, new Vector2(26f, 16f), new Vector2(52f, 48f), 6.5f, lime, OutlineInk, 2.5f);
            return SaveSpriteAsset(tex, path, 100f);
        }

        private static Sprite MakeSoftShadowSprite(string path)
        {
            Texture2D tex = NewClearTex(96, 32);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 96; x++)
                {
                    float nx = (x - 48f) / 46f;
                    float ny = (y - 16f) / 14f;
                    float d = nx * nx + ny * ny;
                    if (d < 1f)
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, (1f - d) * 0.85f));
                }
            }
            return SaveSpriteAsset(tex, path, 100f);
        }

        // ==================== 5. PRIMITIVES VẼ BITMAP MỊN & UI HELPERS ====================

        private static Texture2D NewClearTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] clear = new Color32[w * h];
            tex.SetPixels32(clear);
            return tex;
        }

        private static Sprite SaveSpriteAsset(Texture2D tex, string assetPath, float pixelsPerUnit)
        {
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            File.WriteAllBytes(assetPath, png);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = pixelsPerUnit;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.filterMode = FilterMode.Bilinear;
                ti.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static void BlendPixel(Texture2D tex, int x, int y, Color src)
        {
            if (x < 0 || x >= tex.width || y < 0 || y >= tex.height || src.a <= 0.001f) return;
            Color dst = tex.GetPixel(x, y);
            float outA = src.a + dst.a * (1f - src.a);
            if (outA <= 0.001f) return;
            Color outC = (src * src.a + dst * dst.a * (1f - src.a)) / outA;
            outC.a = outA;
            tex.SetPixel(x, y, outC);
        }

        private static void EraseCircle(Texture2D tex, float cx, float cy, float r)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - r - 1f));
            int maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(cx + r + 1f));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - r - 1f));
            int maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(cy + r + 1f));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    if (d <= r)
                        tex.SetPixel(x, y, Color.clear);
                }
            }
        }

        private static void DrawFilledCircle(Texture2D tex, float cx, float cy, float r, Color col)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - r - 1.5f));
            int maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(cx + r + 1.5f));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - r - 1.5f));
            int maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(cy + r + 1.5f));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(r + 0.5f - d);
                    if (a > 0f)
                        BlendPixel(tex, x, y, new Color(col.r, col.g, col.b, col.a * a));
                }
            }
        }

        private static void DrawTopHalfCircle(Texture2D tex, float cx, float cy, float r, Color col)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - r - 1f));
            int maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(cx + r + 1f));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy));
            int maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(cy + r + 1f));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(r + 0.5f - d);
                    if (a > 0f)
                        BlendPixel(tex, x, y, new Color(col.r, col.g, col.b, col.a * a));
                }
            }
        }

        private static void DrawFilledCircleWithOutline(Texture2D tex, float cx, float cy, float r, Color fill, Color outline, float outlineW)
        {
            DrawFilledCircle(tex, cx, cy, r + outlineW, outline);
            DrawFilledCircle(tex, cx, cy, r, fill);
        }

        private static void DrawFilledEllipse(Texture2D tex, float cx, float cy, float rx, float ry, Color col)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - rx - 2f));
            int maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(cx + rx + 2f));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - ry - 2f));
            int maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(cy + ry + 2f));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float nx = (x - cx) / Mathf.Max(1f, rx);
                    float ny = (y - cy) / Mathf.Max(1f, ry);
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Clamp01((1f - dist) * Mathf.Min(rx, ry));
                    if (a > 0f)
                        BlendPixel(tex, x, y, new Color(col.r, col.g, col.b, col.a * a));
                }
            }
        }

        private static void DrawFilledEllipseWithOutline(Texture2D tex, float cx, float cy, float rx, float ry, Color fill, Color outline, float outlineW)
        {
            DrawFilledEllipse(tex, cx, cy, rx + outlineW, ry + outlineW, outline);
            DrawFilledEllipse(tex, cx, cy, rx, ry, fill);
        }

        private static void DrawFilledRect(Texture2D tex, float cx, float cy, float w, float h, Color col)
        {
            int minX = Mathf.Max(0, Mathf.RoundToInt(cx - w * 0.5f));
            int maxX = Mathf.Min(tex.width - 1, Mathf.RoundToInt(cx + w * 0.5f));
            int minY = Mathf.Max(0, Mathf.RoundToInt(cy - h * 0.5f));
            int maxY = Mathf.Min(tex.height - 1, Mathf.RoundToInt(cy + h * 0.5f));

            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                    BlendPixel(tex, x, y, col);
        }

        private static void DrawFilledRectWithOutline(Texture2D tex, float cx, float cy, float w, float h, Color fill, Color outline, float outlineW)
        {
            DrawFilledRect(tex, cx, cy, w + outlineW * 2f, h + outlineW * 2f, outline);
            DrawFilledRect(tex, cx, cy, w, h, fill);
        }

        private static void DrawThickSegment(Texture2D tex, Vector2 a, Vector2 b, float radius, Color col)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - radius - 2f));
            int maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + radius + 2f));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - radius - 2f));
            int maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + radius + 2f));

            Vector2 ab = b - a;
            float lenSq = Mathf.Max(0.0001f, ab.sqrMagnitude);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 p = new Vector2(x, y);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
                    float d = Vector2.Distance(p, a + ab * t);
                    float alpha = Mathf.Clamp01(radius + 0.5f - d);
                    if (alpha > 0f)
                        BlendPixel(tex, x, y, new Color(col.r, col.g, col.b, col.a * alpha));
                }
            }
        }

        private static void DrawThickSegmentWithOutline(Texture2D tex, Vector2 a, Vector2 b, float radius, Color fill, Color outline, float outlineW)
        {
            DrawThickSegment(tex, a, b, radius + outlineW, outline);
            DrawThickSegment(tex, a, b, radius, fill);
        }

        private static void DrawFilledTriangle(Texture2D tex, Vector2 a, Vector2 b, Vector2 c, Color col)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - 1f));
            int maxX = Mathf.Min(tex.width - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) + 1f));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - 1f));
            int maxY = Mathf.Min(tex.height - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y)) + 1f));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (PointInTriangle(new Vector2(x, y), a, b, c))
                        BlendPixel(tex, x, y, col);
                }
            }
        }

        private static void DrawFilledTriangleWithOutline(Texture2D tex, Vector2 a, Vector2 b, Vector2 c, Color fill, Color outline, float outlineW)
        {
            DrawThickSegment(tex, a, b, outlineW, outline);
            DrawThickSegment(tex, b, c, outlineW, outline);
            DrawThickSegment(tex, c, a, outlineW, outline);
            DrawFilledTriangle(tex, a, b, c, fill);
        }

        private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Sign2D(p, a, b);
            float d2 = Sign2D(p, b, c);
            float d3 = Sign2D(p, c, a);
            bool hasNeg = (d1 < 0f) || (d2 < 0f) || (d3 < 0f);
            bool hasPos = (d1 > 0f) || (d2 > 0f) || (d3 > 0f);
            return !(hasNeg && hasPos);
        }

        private static float Sign2D(Vector2 p1, Vector2 p2, Vector2 p3)
        {
            return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
        }

        private static Button CreateRoundIconButton(string name, Transform parent, Sprite circleSolid, Sprite circleRing, Color fillColor, Sprite iconSpr, float size)
        {
            GameObject obj = CreateUIObject(name, parent);
            obj.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);

            Image bg = obj.AddComponent<Image>();
            bg.sprite = circleSolid;
            bg.color = fillColor;

            Button btn = obj.AddComponent<Button>();
            btn.targetGraphic = bg;

            if (circleRing != null)
            {
                GameObject ringObj = CreateUIObject("WhiteRing", obj.transform);
                SetStretch(ringObj.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
                Image ringImg = ringObj.AddComponent<Image>();
                ringImg.sprite = circleRing;
                ringImg.color = Color.white;
                ringImg.raycastTarget = false;
            }

            GameObject iconObj = CreateUIObject("Icon", obj.transform);
            SetStretch(iconObj.GetComponent<RectTransform>(), 16f, 16f, 16f, 16f);
            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.sprite = iconSpr;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            return btn;
        }

        private static Button CreateSquareTabButton(string name, Transform parent, Sprite roundedSpr, Color bgCol, Sprite iconSpr, float size, out Image innerBg)
        {
            GameObject outer = CreateUIObject(name, parent);
            outer.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);
            Image borderImg = outer.AddComponent<Image>();
            borderImg.sprite = roundedSpr;
            borderImg.type = Image.Type.Sliced;
            borderImg.color = Color.white;

            GameObject inner = CreateUIObject("TabFill", outer.transform);
            SetStretch(inner.GetComponent<RectTransform>(), 4f, 4f, 4f, 4f);
            innerBg = inner.AddComponent<Image>();
            innerBg.sprite = roundedSpr;
            innerBg.type = Image.Type.Sliced;
            innerBg.color = bgCol;

            Button btn = outer.AddComponent<Button>();
            btn.targetGraphic = innerBg;

            GameObject iconObj = CreateUIObject("TabIcon", outer.transform);
            SetStretch(iconObj.GetComponent<RectTransform>(), 14f, 14f, 14f, 14f);
            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.sprite = iconSpr;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            return btn;
        }

        private static Button CreateStyledActionButton(
            string name,
            Transform parent,
            Sprite roundedSpr,
            Color bgCol,
            TMP_FontAsset font,
            string label,
            float fontSize,
            out Image bgImg,
            out TMP_Text labelTxt)
        {
            GameObject obj = CreateUIObject(name, parent);
            bgImg = obj.AddComponent<Image>();
            bgImg.sprite = roundedSpr;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = bgCol;

            Button btn = obj.AddComponent<Button>();
            btn.targetGraphic = bgImg;

            labelTxt = CreateTMP("Label", obj.transform, font, label, fontSize, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetStretch(labelTxt.rectTransform, 10f, 10f, 6f, 6f);
            AddSoftOutline(labelTxt.gameObject);

            return btn;
        }

        private static Button CreateSimpleTextButton(string name, Transform parent, Sprite bgSpr, Color bgCol, TMP_FontAsset font, string text, float fontSize)
        {
            GameObject obj = CreateUIObject(name, parent);
            Image bg = obj.AddComponent<Image>();
            bg.sprite = bgSpr;
            bg.color = bgCol;

            Button btn = obj.AddComponent<Button>();
            btn.targetGraphic = bg;

            TMP_Text lbl = CreateTMP("Text", obj.transform, font, text, fontSize, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            SetStretch(lbl.rectTransform, 0f, 0f, 0f, 0f);
            return btn;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static TMP_Text CreateTMP(
            string name,
            Transform parent,
            TMP_FontAsset font,
            string content,
            float size,
            Color color,
            TextAlignmentOptions align,
            FontStyles style)
        {
            GameObject go = CreateUIObject(name, parent);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = content;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = style;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void AddSoftOutline(GameObject target)
        {
            Shadow sh = GetOrAddComponent<Shadow>(target);
            sh.effectColor = new Color(0f, 0f, 0f, 0.48f);
            sh.effectDistance = new Vector2(2f, -2f);
        }

        private static void SetAnchored(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Vector2 pos)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
        }

        private static void SetStretch(RectTransform rt, float left, float right, float top, float bottom)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            if (!go.TryGetComponent(out T comp))
                comp = go.AddComponent<T>();
            return comp;
        }

        private static T FindFirstAsset<T>() where T : Object
        {
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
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

        private static void EnsureFolder(string path)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
                AssetDatabase.Refresh();
            }
        }
    }
}
#endif

