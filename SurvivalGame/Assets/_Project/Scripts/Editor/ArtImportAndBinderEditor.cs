#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using SurvivalGame.Data;
using SurvivalGame.Gameplay;
using SurvivalGame.Gameplay.Animals;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Pets;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Gameplay.Resources;
using SurvivalGame.Gameplay.Towers;

namespace SurvivalGame.Editor
{
    /// <summary>
    /// Công cụ 1-Click chuẩn hóa toàn bộ TextureImporter (PPU, Pivot, Alpha, Uncompressed)
    /// và tự động gán Sprite Chibi 2D (Bước 13.1) vào mọi ScriptableObject, Prefab & Tilemap.
    /// Thiết kế Idempotent: chạy lặp an toàn sau từng đợt tạo ảnh mới, không phá vỡ logic gameplay.
    /// </summary>
    public static class ArtImportAndBinderEditor
    {
        private static readonly string[] PriorityArtFolders =
        {
            "Assets/_Project/Art/Characters",
            "Assets/_Project/Art/Pets",
            "Assets/_Project/Art/Entities",
            "Assets/_Project/Art/Animals",
            "Assets/_Project/Art/Items",
            "Assets/_Project/Art/Resources",
            "Assets/_Project/Art/Buildings",
            "Assets/_Project/Art/Tilemaps",
            "Assets/_Project/Art/GeneratedPrefabs"
        };

        private static readonly Dictionary<string, string> ItemIdToSpriteName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "wood", "Spr_Item_Wood" },
            { "stone", "Spr_Item_Stone" },
            { "grass", "Spr_Item_Grass" },
            { "white_flower", "Spr_Item_WhiteFlower" },
            { "sand", "Spr_Item_Sand" },
            { "coal", "Spr_Item_Coal" },
            { "iron_ore", "Spr_Item_IronOre" },
            { "silver_ore", "Spr_Item_SilverOre" },
            { "gold_ore", "Spr_Item_GoldOre" },
            { "diamond", "Spr_Item_Diamond" },
            { "sapling", "Spr_Item_Sapling" },
            { "bone", "Spr_Item_Bone" },
            { "leather", "Spr_Item_Leather" },
            { "magic_red", "Spr_Item_MagicRed" },
            { "magic_blue", "Spr_Item_MagicBlue" },
            { "magic_yellow", "Spr_Item_MagicYellow" },
            { "raw_meat", "Spr_Item_RawMeat" },
            { "cooked_meat", "Spr_Item_CookedMeat" },
            { "empty_bottle", "Spr_Item_EmptyBottle" },
            { "dirty_water", "Spr_Item_DirtyBottle" },
            { "clean_water", "Spr_Item_CleanBottle" },
            { "empty_bucket", "Spr_Item_EmptyBucket" },
            { "dirty_water_bucket", "Spr_Item_DirtyBucket" },
            { "clean_water_bucket", "Spr_Item_CleanBucket" },
            { "bandage", "Spr_Item_Bandage" },
            { "poo", "Spr_Item_Poo" },
            { "hearthstone", "Spr_Item_Hearthstone" }
        };

        private static readonly Dictionary<string, string> ToolItemIdToSuffix = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "wood_axe", "WoodAxe" }, { "stone_axe", "StoneAxe" }, { "iron_axe", "IronAxe" },
            { "silver_axe", "SilverAxe" }, { "gold_axe", "GoldAxe" }, { "diamond_axe", "DiamondAxe" },
            { "wood_pickaxe", "WoodPickaxe" }, { "stone_pickaxe", "StonePickaxe" }, { "iron_pickaxe", "IronPickaxe" },
            { "silver_pickaxe", "SilverPickaxe" }, { "gold_pickaxe", "GoldPickaxe" }, { "diamond_pickaxe", "DiamondPickaxe" },
            { "wood_sword", "WoodSword" }, { "stone_sword", "StoneSword" }, { "iron_sword", "IronSword" },
            { "silver_sword", "SilverSword" }, { "gold_sword", "GoldSword" }, { "diamond_sword", "DiamondSword" },
            { "wrench", "Wrench" }, { "hammer", "Hammer" }
        };

        private static readonly Dictionary<string, string> EquipItemIdToSprite = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "armor_iron", "Spr_Equip_Armor_Iron" },
            { "armor_silver", "Spr_Equip_Armor_Silver" },
            { "armor_gold", "Spr_Equip_Armor_Gold" },
            { "armor_diamond", "Spr_Equip_Armor_Diamond" },
            { "shoes_iron", "Spr_Equip_Shoes_Iron" },
            { "shoes_silver", "Spr_Equip_Shoes_Silver" },
            { "shoes_gold", "Spr_Equip_Shoes_Gold" },
            { "shoes_diamond", "Spr_Equip_Shoes_Diamond" }
        };

        private static readonly Dictionary<string, string> NodeIdToSprite = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "node_tree", "Spr_Resource_Tree" },
            { "node_grass", "Spr_Resource_Grass" },
            { "node_flower", "Spr_Resource_WhiteFlower" },
            { "node_sand", "Spr_Resource_Sand" },
            { "node_stone", "Spr_Resource_Stone" },
            { "node_coal", "Spr_Resource_Coal" },
            { "node_iron", "Spr_Resource_IronOre" },
            { "node_silver", "Spr_Resource_SilverOre" },
            { "node_gold", "Spr_Resource_GoldOre" },
            { "node_diamond", "Spr_Resource_DiamondOre" },
            { "node_magic_red", "Spr_Resource_MagicRed" },
            { "node_magic_blue", "Spr_Resource_MagicBlue" },
            { "node_magic_yellow", "Spr_Resource_MagicYellow" }
        };

        private readonly struct AnimalTopDownSpec
        {
            public readonly float TargetLengthMeters;
            public readonly float TextureHeightFill;
            public readonly bool UseCapsuleCollider;
            public readonly Vector2 ColliderSize;
            public readonly float HpBarYOffset;
            public readonly float HpBarWidth;

            public AnimalTopDownSpec(
                float targetLengthMeters,
                float textureHeightFill,
                bool useCapsuleCollider,
                Vector2 colliderSize,
                float hpBarYOffset,
                float hpBarWidth)
            {
                TargetLengthMeters = targetLengthMeters;
                TextureHeightFill = textureHeightFill;
                UseCapsuleCollider = useCapsuleCollider;
                ColliderSize = colliderSize;
                HpBarYOffset = hpBarYOffset;
                HpBarWidth = hpBarWidth;
            }
        }

        // Bảng kích thước phân cấp tự nhiên Top-Down (+Y): Gà 1x1 | Thỏ 1x1.1 | Sói 1.1x1.8 | Heo 1.2x2.0 | Hươu 1.1x2.0 | Gấu 1.5x2.4
        private static readonly Dictionary<string, AnimalTopDownSpec> AnimalSpecs =
            new Dictionary<string, AnimalTopDownSpec>(StringComparer.OrdinalIgnoreCase)
        {
            { "Chicken", new AnimalTopDownSpec(1.00f, 0.99f,  false, new Vector2(0.84f, 0.84f), 0.68f, 0.68f) },
            { "Rabbit",  new AnimalTopDownSpec(1.10f, 0.92f,  true,  new Vector2(0.76f, 0.96f), 0.74f, 0.68f) },
            { "Wolf",    new AnimalTopDownSpec(1.80f, 0.945f, true,  new Vector2(0.94f, 1.62f), 1.10f, 0.86f) },
            { "Boar",    new AnimalTopDownSpec(2.00f, 0.96f,  true,  new Vector2(1.06f, 1.80f), 1.20f, 0.92f) },
            { "Deer",    new AnimalTopDownSpec(2.00f, 0.97f,  true,  new Vector2(0.94f, 1.78f), 1.20f, 0.88f) },
            { "Bear",    new AnimalTopDownSpec(2.40f, 0.95f,  true,  new Vector2(1.36f, 2.16f), 1.40f, 1.10f) }
        };

        private static readonly (string tileAsset, string spriteName)[] TileBindings =
        {
            ("GrassTile", "Tile_Grass"),
            ("DirtPathTile", "Tile_DirtPath"),
            ("SandTile", "Tile_Sand"),
            ("WaterTile", "Tile_Water"),
            ("DryWaterTile", "Tile_DryWater"),
            ("OceanTile", "Tile_Ocean"),
            ("HillTile", "Tile_Hill"),
            ("DarkRockTile", "Tile_DarkRock")
        };

        [MenuItem("SurvivalGame/Tools/3. Import & Auto-Bind All Art Sprites (1-Click)", false, 12)]
        public static void ImportAndAutoBindAllArt()
        {
            if (Application.isPlaying)
            {
                Debug.LogWarning("[ArtBinder] Hãy tắt Play Mode trước khi chạy Import & Auto-Bind Art.");
                return;
            }

            AssetDatabase.Refresh();

            int reimportedCount = ConfigureAllArtTextureImporters();
            Dictionary<string, Sprite> spriteMap = BuildPrioritizedSpriteLookup();

            int charCount = BindCharactersAndPlayerPrefab(spriteMap);
            int petCount = BindPets(spriteMap);
            int equipCount = BindToolsAndEquipment(spriteMap);
            int itemCount = BindMaterialAndConsumableItems(spriteMap);
            int entityCount = BindZombieAndWildAnimals(spriteMap);
            int resCount = BindResourceNodes(spriteMap);
            int bldCount = BindBuildingsAndProjectiles(spriteMap);
            int kitCount = SyncBuildingKitIcons(spriteMap);
            int tileCount = BindTerrainTiles(spriteMap);

            string prevScene = SceneManager.GetActiveScene().path;
            List<string> lobbyReport = new List<string>();
            PrefabFactoryAndValidatorEditor.RepairLobbyAndGameplayCharacterWiring(lobbyReport);
            PrefabFactoryAndValidatorEditor.UpgradeAndBindCrispVietnameseFont(lobbyReport);
            PrefabFactoryAndValidatorEditor.SyncSaveCatalog(out string catalogSummary);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene) &&
                SceneManager.GetActiveScene().path != prevScene)
            {
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
            }

            Debug.Log(
                $"[ArtBinder] HOÀN TẤT IMPORT & AUTO-BIND ART (BƯỚC 13.1)!\n" +
                $"• Texture chuẩn hóa lại Importer: {reimportedCount} file (Tổng Sprite nhận diện: {spriteMap.Count})\n" +
                $"• Nhân vật & Player.prefab (+HandItemRenderer): {charCount} cập nhật\n" +
                $"• Thú cưng (SO + Prefab): {petCount} cập nhật\n" +
                $"• Công cụ / Vũ khí cầm tay & Giáp/Giày: {equipCount} cập nhật\n" +
                $"• Vật phẩm & BuildingKit: {itemCount + kitCount} cập nhật\n" +
                $"• Zombie & Động vật hoang dã: {entityCount} cập nhật\n" +
                $"• Mỏ tài nguyên & Công trình / Đạn pháo: {resCount + bldCount} cập nhật\n" +
                $"• Ô địa hình Tilemap: {tileCount} cập nhật\n" +
                $"{string.Join("\n", lobbyReport)}\n" +
                $"• SaveCatalog: {catalogSummary}");
        }

        // ==================== 1. CHUẨN HÓA TEXTURE IMPORTER (PPU & PIVOT) ====================

        private static int ConfigureAllArtTextureImporters()
        {
            int updated = 0;

            for (int f = 0; f < PriorityArtFolders.Length; f++)
            {
                string folder = PriorityArtFolders[f];
                if (!Directory.Exists(folder)) continue;

                string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    if (string.IsNullOrEmpty(path) || !path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (ApplyImporterRule(path))
                        updated++;
                }
            }

            return updated;
        }

        private static bool ApplyImporterRule(string assetPath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return false;

            string fileName = Path.GetFileNameWithoutExtension(assetPath);
            importer.GetSourceTextureWidthAndHeight(out int texW, out int texH);
            if (texW <= 0) texW = 128;
            if (texH <= 0) texH = texW;

            ResolvePpuAndPivot(fileName, texW, texH, out float targetPpu, out Vector2 targetPivot);

            bool isCenterPivot = Mathf.Approximately(targetPivot.x, 0.5f) && Mathf.Approximately(targetPivot.y, 0.5f);
            SpriteAlignment targetAlignment = isCenterPivot ? SpriteAlignment.Center : SpriteAlignment.Custom;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);

            bool changed = false;

            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }

            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }

            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }

            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                changed = true;
            }

            if (importer.filterMode != FilterMode.Bilinear)
            {
                importer.filterMode = FilterMode.Bilinear;
                changed = true;
            }

            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                changed = true;
            }

            if (importer.maxTextureSize < 1024)
            {
                importer.maxTextureSize = 1024;
                changed = true;
            }

            if (!Mathf.Approximately(importer.spritePixelsPerUnit, targetPpu))
            {
                importer.spritePixelsPerUnit = targetPpu;
                changed = true;
            }

            bool isTerrainTile = fileName.StartsWith("Tile_", StringComparison.OrdinalIgnoreCase);
            TextureWrapMode targetWrap = isTerrainTile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (importer.wrapMode != targetWrap)
            {
                importer.wrapMode = targetWrap;
                changed = true;
            }

            if (isTerrainTile && settings.spriteMeshType != SpriteMeshType.FullRect)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                changed = true;
            }

            if (settings.spriteAlignment != (int)targetAlignment ||
                Vector2.Distance(settings.spritePivot, targetPivot) > 0.001f)
            {
                settings.spriteAlignment = (int)targetAlignment;
                settings.spritePivot = targetPivot;
                importer.SetTextureSettings(settings);
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }

            return changed;
        }

        private static void ResolvePpuAndPivot(string fileName, int texWidth, int texHeight, out float ppu, out Vector2 pivot)
        {
            pivot = new Vector2(0.5f, 0.5f);
            int safeWidth = texWidth > 0 ? texWidth : 128;
            int safeHeight = texHeight > 0 ? texHeight : safeWidth;

            // 1. Vũ khí cầm trên tay (HandItemRenderer): mũi hướng +Y, tâm xoay ở chuôi (0.5, 0.18), tự khớp khung 1x1m theo cỡ ảnh bất kỳ
            if (fileName.StartsWith("Held_Tool_", StringComparison.OrdinalIgnoreCase))
            {
                ppu = safeWidth;
                pivot = new Vector2(0.5f, 0.18f);
                return;
            }

            // 2. Nòng Tháp Pháo (TurretHead): miệng chĩa sang +X, tâm xoay lùi về bệ (0.35, 0.5)
            if (fileName.StartsWith("Spr_Bld_CannonHead_", StringComparison.OrdinalIgnoreCase))
            {
                ppu = safeWidth;
                pivot = new Vector2(0.35f, 0.5f);
                return;
            }

            // 3. Ô địa hình Seamless -> luôn phủ khít đúng 1x1m dù người dùng thay bằng ảnh 256, 512 hay 1024
            if (fileName.StartsWith("Tile_", StringComparison.OrdinalIgnoreCase))
            {
                ppu = safeWidth;
                return;
            }

            // 4. Avatar Sảnh chờ (UI Image có preserveAspect = true)
            if (fileName.StartsWith("Preview_Char_", StringComparison.OrdinalIgnoreCase) ||
                fileName.StartsWith("Preview_pet_", StringComparison.OrdinalIgnoreCase))
            {
                ppu = 128f;
                return;
            }

            // 5. 6 Động vật hoang dã Top-Down (+Y): tự tính PPU theo chiều dài thân thực tế (Gà 1.0m, Thỏ 1.1m, Sói 1.8m, Heo 2.0m, Hươu 2.0m, Gấu 2.4m)
            if (fileName.StartsWith("Spr_Animal_", StringComparison.OrdinalIgnoreCase))
            {
                string shortAnimal = fileName.Substring("Spr_Animal_".Length);
                if (AnimalSpecs.TryGetValue(shortAnimal, out AnimalTopDownSpec spec))
                {
                    ppu = Mathf.Max(16f, Mathf.Round((safeHeight * spec.TextureHeightFill) / spec.TargetLengthMeters));
                    return;
                }
            }

            // 6. Zombie Top-Down (+Y): khớp kích thước 1.0x1.0m với Player
            if (fileName.Equals("Spr_Zombie_Normal", StringComparison.OrdinalIgnoreCase))
            {
                ppu = Mathf.Max(16f, Mathf.Round(safeWidth * 0.88f));
                return;
            }

            // 7. Mọi thực thể & công trình Top-Down 1x1m còn lại: PPU = chiều rộng ảnh để thay ảnh độ phân giải nào cũng vừa khít 1 ô lưới!
            ppu = safeWidth;
        }

        private static Dictionary<string, Sprite> BuildPrioritizedSpriteLookup()
        {
            Dictionary<string, Sprite> map = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);

            for (int f = 0; f < PriorityArtFolders.Length; f++)
            {
                string folder = PriorityArtFolders[f];
                if (!Directory.Exists(folder)) continue;

                string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folder });
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    string key = Path.GetFileNameWithoutExtension(path);
                    if (string.IsNullOrEmpty(key) || map.ContainsKey(key))
                        continue;

                    Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (spr != null)
                        map[key] = spr;
                }
            }

            return map;
        }

        private static Sprite GetSprite(Dictionary<string, Sprite> map, params string[] candidateNames)
        {
            if (candidateNames == null) return null;
            for (int i = 0; i < candidateNames.Length; i++)
            {
                string name = candidateNames[i];
                if (!string.IsNullOrEmpty(name) && map.TryGetValue(name, out Sprite spr) && spr != null)
                    return spr;
            }
            return null;
        }

        // ==================== 2. NHÂN VẬT & PLAYER.PREFAB (+ HANDITEMRENDERER) ====================

        private static int BindCharactersAndPlayerPrefab(Dictionary<string, Sprite> map)
        {
            int count = 0;
            List<CharacterDataSO> characters = EditorAssetHelper.FindAllAssets<CharacterDataSO>();
            Sprite baseBodyChibi = GetSprite(map, "Spr_Player_Body_Chibi");

            for (int i = 0; i < characters.Count; i++)
            {
                CharacterDataSO ch = characters[i];
                if (ch == null) continue;

                string id = !string.IsNullOrEmpty(ch.characterId) ? ch.characterId : ch.name;
                Sprite preview = GetSprite(map, $"Preview_{id}");
                Sprite hat = GetSprite(map, $"HatTopDown_{id}");
                Sprite customBody = GetSprite(map, $"BodyTopDown_{id}");

                bool dirty = false;

                if (preview != null && ch.previewSprite != preview)
                {
                    ch.previewSprite = preview;
                    dirty = true;
                }

                if (hat != null && ch.hatAccessorySprite != hat)
                {
                    ch.hatAccessorySprite = hat;
                    dirty = true;
                }

                if (customBody != null)
                {
                    if (ch.inGameBodySprite != customBody || ch.bodyTint != Color.white ||
                        ch.hatLocalOffset != Vector2.zero || !Mathf.Approximately(ch.hatLocalScale, 1f))
                    {
                        ch.inGameBodySprite = customBody;
                        ch.bodyTint = Color.white;
                        ch.hatLocalOffset = Vector2.zero;
                        ch.hatLocalScale = 1f;
                        dirty = true;
                    }
                }
                else if (baseBodyChibi != null && ch.inGameBodySprite != baseBodyChibi)
                {
                    ch.inGameBodySprite = baseBodyChibi;
                    dirty = true;
                }

                if (dirty)
                {
                    EditorUtility.SetDirty(ch);
                    count++;
                }
            }

            string playerPrefabPath = "Assets/_Project/Prefabs/Entities/Player.prefab";
            if (File.Exists(playerPrefabPath))
            {
                Sprite handChibi = GetSprite(map, "Spr_Player_Hand_Chibi");
                GameObject root = PrefabUtility.LoadPrefabContents(playerPrefabPath);
                try
                {
                    bool modified = false;
                    Transform visualRoot = root.transform.Find("VisualRoot");
                    if (visualRoot != null)
                    {
                        Transform bodyTr = visualRoot.Find("BodyVisual");
                        if (bodyTr != null && bodyTr.TryGetComponent(out SpriteRenderer bodySr))
                        {
                            if (baseBodyChibi != null && bodySr.sprite != baseBodyChibi)
                            {
                                bodySr.sprite = baseBodyChibi;
                                bodySr.color = Color.white;
                                bodyTr.localScale = Vector3.one;
                                modified = true;
                            }
                            if (bodySr.sortingOrder != 10)
                            {
                                bodySr.sortingOrder = 10;
                                modified = true;
                            }
                        }

                        Transform armorTr = visualRoot.Find("ArmorVisual");
                        if (armorTr != null && armorTr.TryGetComponent(out SpriteRenderer armorSr) && armorSr.sortingOrder != 11)
                        {
                            armorSr.sortingOrder = 11;
                            modified = true;
                        }

                        Transform leftHand = visualRoot.Find("LeftHand");
                        if (leftHand != null && leftHand.TryGetComponent(out SpriteRenderer leftSr))
                        {
                            if (handChibi != null && leftSr.sprite != handChibi)
                            {
                                leftSr.sprite = handChibi;
                                leftHand.localScale = new Vector3(0.26f, 0.26f, 1f);
                                modified = true;
                            }
                            if (leftSr.sortingOrder != 13)
                            {
                                leftSr.sortingOrder = 13;
                                modified = true;
                            }
                        }

                        Transform rightHand = visualRoot.Find("RightHand");
                        if (rightHand != null && rightHand.TryGetComponent(out SpriteRenderer rightSr))
                        {
                            if (handChibi != null && rightSr.sprite != handChibi)
                            {
                                rightSr.sprite = handChibi;
                                rightHand.localScale = new Vector3(0.26f, 0.26f, 1f);
                                modified = true;
                            }
                            if (rightSr.sortingOrder != 13)
                            {
                                rightSr.sortingOrder = 13;
                                modified = true;
                            }

                            if (!rightHand.TryGetComponent(out HandItemRenderer _))
                            {
                                rightHand.gameObject.AddComponent<HandItemRenderer>();
                                modified = true;
                            }
                        }

                        Transform hatTr = visualRoot.Find("HatVisual");
                        if (hatTr != null && hatTr.TryGetComponent(out SpriteRenderer hatSr))
                        {
                            Sprite defaultHat = GetSprite(map, "HatTopDown_Char_Survivor");
                            if (defaultHat != null && hatSr.sprite != defaultHat)
                            {
                                hatSr.sprite = defaultHat;
                                hatTr.localPosition = Vector3.zero;
                                hatTr.localScale = Vector3.one;
                                modified = true;
                            }
                            if (hatSr.sortingOrder != 14)
                            {
                                hatSr.sortingOrder = 14;
                                modified = true;
                            }
                        }
                    }

                    if (modified)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, playerPrefabPath);
                        count++;
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            return count;
        }

        // ==================== 3. THÚ CƯNG (4 PET SO + 4 PET PREFAB) ====================

        private static int BindPets(Dictionary<string, Sprite> map)
        {
            int count = 0;
            List<PetDataSO> pets = EditorAssetHelper.FindAllAssets<PetDataSO>();

            for (int i = 0; i < pets.Count; i++)
            {
                PetDataSO pet = pets[i];
                if (pet == null) continue;

                string id = !string.IsNullOrEmpty(pet.petId) ? pet.petId : pet.name.ToLowerInvariant();
                string shortType = pet.petType.ToString(); // Miner, Lucky, Mechanic, Combat

                Sprite preview = GetSprite(map, $"Preview_{id}", $"Preview_pet_{shortType.ToLowerInvariant()}", $"Spr_Pet_{shortType}");
                if (preview != null && pet.icon != preview)
                {
                    pet.icon = preview;
                    EditorUtility.SetDirty(pet);
                    count++;
                }

                Sprite inGameSpr = GetSprite(map, $"Spr_Pet_{shortType}", $"Preview_{id}");
                if (inGameSpr != null && pet.prefab != null)
                {
                    string prefabPath = AssetDatabase.GetAssetPath(pet.prefab);
                    if (UpdatePetTopDownPrefab(prefabPath, inGameSpr))
                        count++;
                }
            }

            return count;
        }

        // ==================== 4. CÔNG CỤ CẦM TAY & TRANG BỊ GIÁP / GIÀY ====================

        private static int BindToolsAndEquipment(Dictionary<string, Sprite> map)
        {
            int count = 0;
            List<EquipmentDataSO> equipments = EditorAssetHelper.FindAllAssets<EquipmentDataSO>();

            for (int i = 0; i < equipments.Count; i++)
            {
                EquipmentDataSO eq = equipments[i];
                if (eq == null) continue;

                string suffix = null;
                if (!string.IsNullOrEmpty(eq.itemId) && ToolItemIdToSuffix.TryGetValue(eq.itemId, out string mappedSuffix))
                    suffix = mappedSuffix;
                else if (eq.name.StartsWith("Tool_", StringComparison.OrdinalIgnoreCase))
                    suffix = eq.name.Substring("Tool_".Length);

                bool dirty = false;

                if (!string.IsNullOrEmpty(suffix))
                {
                    Sprite iconSpr = GetSprite(map, $"Spr_Tool_{suffix}");
                    Sprite heldSpr = GetSprite(map, $"Held_Tool_{suffix}", $"Spr_Tool_{suffix}");

                    if (iconSpr != null && eq.icon != iconSpr)
                    {
                        eq.icon = iconSpr;
                        dirty = true;
                    }

                    if (heldSpr != null && eq.equippedVisualSprite != heldSpr)
                    {
                        eq.equippedVisualSprite = heldSpr;
                        dirty = true;
                    }
                }
                else
                {
                    string eqSprName = null;
                    if (!string.IsNullOrEmpty(eq.itemId) && EquipItemIdToSprite.TryGetValue(eq.itemId, out string mappedEq))
                        eqSprName = mappedEq;
                    else if (eq.name.StartsWith("Equip_", StringComparison.OrdinalIgnoreCase))
                        eqSprName = $"Spr_{eq.name}";

                    if (!string.IsNullOrEmpty(eqSprName))
                    {
                        Sprite spr = GetSprite(map, eqSprName);
                        if (spr != null && (eq.icon != spr || eq.equippedVisualSprite != spr))
                        {
                            eq.icon = spr;
                            eq.equippedVisualSprite = spr;
                            dirty = true;
                        }
                    }
                }

                if (dirty)
                {
                    EditorUtility.SetDirty(eq);
                    count++;
                }
            }

            return count;
        }

        // ==================== 5. VẬT PHẨM NGUYÊN LIỆU & NHU YẾU PHẨM ====================

        private static int BindMaterialAndConsumableItems(Dictionary<string, Sprite> map)
        {
            int count = 0;
            List<ItemDataSO> items = EditorAssetHelper.FindAllAssets<ItemDataSO>();

            for (int i = 0; i < items.Count; i++)
            {
                ItemDataSO item = items[i];
                if (item == null || item is EquipmentDataSO || item.category == ItemCategory.BuildingKit)
                    continue;

                Sprite spr = null;
                if (!string.IsNullOrEmpty(item.itemId) && ItemIdToSpriteName.TryGetValue(item.itemId, out string mappedName))
                {
                    spr = GetSprite(map, mappedName);
                }
                else if (item.name.StartsWith("Item_", StringComparison.OrdinalIgnoreCase))
                {
                    string suffix = item.name.Substring("Item_".Length);
                    spr = GetSprite(map, $"Spr_Item_{suffix}", $"Spr_Bld_Station_{suffix}");
                }

                if (spr != null && item.icon != spr)
                {
                    item.icon = spr;
                    EditorUtility.SetDirty(item);
                    count++;
                }
            }

            return count;
        }

        // ==================== 6. ZOMBIE & 6 ĐỘNG VẬT HOANG DÃ (TOP-DOWN +Y & KÍCH THƯỚC THỰC) ====================

        private static int BindZombieAndWildAnimals(Dictionary<string, Sprite> map)
        {
            int count = 0;
            WorldConfigSO worldConfig = EditorAssetHelper.FindFirstAsset<WorldConfigSO>();

            Sprite zombieSpr = GetSprite(map, "Spr_Zombie_Normal");
            if (zombieSpr != null)
            {
                string zombiePath = "Assets/_Project/Prefabs/Entities/Zombie_Normal.prefab";
                if (UpdateSinglePrefabRootSprite(zombiePath, zombieSpr, resetTintToWhite: true))
                    count++;
            }

            List<AnimalDataSO> animals = EditorAssetHelper.FindAllAssets<AnimalDataSO>();
            for (int i = 0; i < animals.Count; i++)
            {
                AnimalDataSO ani = animals[i];
                if (ani == null) continue;

                string shortName = ani.name.StartsWith("Animal_", StringComparison.OrdinalIgnoreCase)
                    ? ani.name.Substring("Animal_".Length)
                    : ani.name;

                Sprite spr = GetSprite(map, $"Spr_Animal_{shortName}");
                if (spr == null) continue;

                if (ani.icon != spr)
                {
                    ani.icon = spr;
                    EditorUtility.SetDirty(ani);
                    count++;
                }

                if (!AnimalSpecs.TryGetValue(shortName, out AnimalTopDownSpec spec))
                    spec = new AnimalTopDownSpec(1.00f, 0.95f, false, new Vector2(0.84f, 0.84f), 0.68f, 0.68f);

                string prefabPath = $"Assets/_Project/Prefabs/Animals/Animal_{shortName}.prefab";
                if (UpdateAnimalTopDownPrefab(prefabPath, spr, spec, worldConfig))
                    count++;
            }

            return count;
        }

        private static bool UpdatePetTopDownPrefab(string prefabPath, Sprite newSprite)
        {
            if (string.IsNullOrEmpty(prefabPath) || !File.Exists(prefabPath) || newSprite == null)
                return false;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                bool changed = false;
                Vector3 targetScale = new Vector3(0.80f, 0.80f, 1f);
                if (Vector3.Distance(root.transform.localScale, targetScale) > 0.001f)
                {
                    root.transform.localScale = targetScale;
                    changed = true;
                }

                SpriteRenderer sr = root.GetComponent<SpriteRenderer>() ?? root.GetComponentInChildren<SpriteRenderer>();
                if (sr != null)
                {
                    if (sr.sprite != newSprite || sr.color != Color.white || sr.flipX || sr.flipY)
                    {
                        sr.sprite = newSprite;
                        sr.color = Color.white;
                        sr.flipX = false;
                        sr.flipY = false;
                        changed = true;
                    }
                }

                if (changed)
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

                return changed;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static bool UpdateAnimalTopDownPrefab(
            string prefabPath,
            Sprite newSprite,
            AnimalTopDownSpec spec,
            WorldConfigSO worldConfig)
        {
            if (string.IsNullOrEmpty(prefabPath) || !File.Exists(prefabPath) || newSprite == null)
                return false;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                bool changed = false;

                // Chuẩn hóa localScale về (1, 1, 1) để PPU và Collider2D phản ánh đúng kích thước mét thực trên lưới
                if (Vector3.Distance(root.transform.localScale, Vector3.one) > 0.001f)
                {
                    root.transform.localScale = Vector3.one;
                    changed = true;
                }

                SpriteRenderer sr = root.GetComponent<SpriteRenderer>() ?? root.GetComponentInChildren<SpriteRenderer>();
                if (sr != null && (sr.sprite != newSprite || sr.color != Color.white || sr.flipX || sr.flipY))
                {
                    sr.sprite = newSprite;
                    sr.color = Color.white;
                    sr.flipX = false;
                    sr.flipY = false;
                    changed = true;
                }

                // Cập nhật Collider2D: thêm Collider mới TRƯỚC khi xóa Collider cũ để thỏa [RequireComponent(typeof(Collider2D))]
                if (spec.UseCapsuleCollider)
                {
                    if (!root.TryGetComponent(out CapsuleCollider2D cap))
                    {
                        cap = root.AddComponent<CapsuleCollider2D>();
                        changed = true;
                    }

                    if (cap.direction != CapsuleDirection2D.Vertical ||
                        Vector2.Distance(cap.size, spec.ColliderSize) > 0.001f ||
                        cap.offset != Vector2.zero ||
                        cap.isTrigger)
                    {
                        cap.direction = CapsuleDirection2D.Vertical;
                        cap.size = spec.ColliderSize;
                        cap.offset = Vector2.zero;
                        cap.isTrigger = false;
                        changed = true;
                    }

                    Collider2D[] allCols = root.GetComponents<Collider2D>();
                    for (int i = allCols.Length - 1; i >= 0; i--)
                    {
                        if (allCols[i] != null && allCols[i] != cap)
                        {
                            UnityEngine.Object.DestroyImmediate(allCols[i]);
                            changed = true;
                        }
                    }
                }
                else
                {
                    float targetRadius = spec.ColliderSize.x * 0.5f;
                    if (!root.TryGetComponent(out CircleCollider2D cir))
                    {
                        cir = root.AddComponent<CircleCollider2D>();
                        changed = true;
                    }

                    if (!Mathf.Approximately(cir.radius, targetRadius) || cir.offset != Vector2.zero || cir.isTrigger)
                    {
                        cir.radius = targetRadius;
                        cir.offset = Vector2.zero;
                        cir.isTrigger = false;
                        changed = true;
                    }

                    Collider2D[] allCols = root.GetComponents<Collider2D>();
                    for (int i = allCols.Length - 1; i >= 0; i--)
                    {
                        if (allCols[i] != null && allCols[i] != cir)
                        {
                            UnityEngine.Object.DestroyImmediate(allCols[i]);
                            changed = true;
                        }
                    }
                }

                // Đồng bộ vị trí & bề rộng thanh máu WorldHealthBar2D khớp kích thước loài thú
                WorldHealthBar2D hpBar = EditorAssetHelper.GetOrAddComponent<WorldHealthBar2D>(root);
                SerializedObject hbSO = new SerializedObject(hpBar);
                Vector3 desiredOffset = new Vector3(0f, spec.HpBarYOffset, 0f);
                Vector2 desiredBarSize = new Vector2(spec.HpBarWidth, 0.09f);

                SerializedProperty offsetProp = hbSO.FindProperty("_headOffset");
                SerializedProperty sizeProp = hbSO.FindProperty("_barInnerSize");
                if (offsetProp != null && Vector3.Distance(offsetProp.vector3Value, desiredOffset) > 0.001f)
                {
                    offsetProp.vector3Value = desiredOffset;
                    changed = true;
                }
                if (sizeProp != null && Vector2.Distance(sizeProp.vector2Value, desiredBarSize) > 0.001f)
                {
                    sizeProp.vector2Value = desiredBarSize;
                    changed = true;
                }
                if (changed)
                {
                    hbSO.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                }

                return changed;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ==================== 7. 13 MỎ TÀI NGUYÊN THIÊN NHIÊN ====================

        private static int BindResourceNodes(Dictionary<string, Sprite> map)
        {
            int count = 0;
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/World" });

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (pf == null || !pf.TryGetComponent(out ResourceNode node))
                    continue;

                string sprName = null;
                if (node.NodeData != null && !string.IsNullOrEmpty(node.NodeData.nodeId) &&
                    NodeIdToSprite.TryGetValue(node.NodeData.nodeId, out string byId))
                {
                    sprName = byId;
                }
                else if (pf.name.StartsWith("Resource_", StringComparison.OrdinalIgnoreCase))
                {
                    sprName = $"Spr_{pf.name}";
                }

                Sprite spr = GetSprite(map, sprName);
                if (spr != null && UpdateSinglePrefabRootSprite(path, spr, resetTintToWhite: true))
                    count++;
            }

            return count;
        }

        // ==================== 8. 45 CÔNG TRÌNH & ĐẠN ĐẠI BÁC ====================

        private static int BindBuildingsAndProjectiles(Dictionary<string, Sprite> map)
        {
            int count = 0;
            List<BuildingDataSO> buildings = EditorAssetHelper.FindAllAssets<BuildingDataSO>();

            for (int i = 0; i < buildings.Count; i++)
            {
                BuildingDataSO bld = buildings[i];
                if (bld == null) continue;

                ResolveBuildingSprites(bld, map, out Sprite iconSpr, out Sprite baseSpr, out Sprite cannonHeadSpr);

                if (iconSpr != null && bld.icon != iconSpr)
                {
                    bld.icon = iconSpr;
                    EditorUtility.SetDirty(bld);
                    count++;
                }

                if (bld.prefab != null && baseSpr != null)
                {
                    string pfPath = AssetDatabase.GetAssetPath(bld.prefab);
                    if (UpdateBuildingPrefabSprites(pfPath, baseSpr, cannonHeadSpr))
                        count++;
                }
            }

            // Quét toàn bộ Prefab trong Prefabs/Buildings để đảm bảo cả các bản sao dự phòng đều đồng bộ
            string[] bldPfGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Buildings" });
            for (int i = 0; i < bldPfGuids.Length; i++)
            {
                string pfPath = AssetDatabase.GUIDToAssetPath(bldPfGuids[i]);
                GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(pfPath);
                if (pf == null || !pf.TryGetComponent(out BaseBuilding bComp) || bComp.Data == null)
                    continue;

                ResolveBuildingSprites(bComp.Data, map, out _, out Sprite baseSpr, out Sprite cannonHeadSpr);
                if (baseSpr != null && UpdateBuildingPrefabSprites(pfPath, baseSpr, cannonHeadSpr))
                    count++;
            }

            Sprite cannonBallSpr = GetSprite(map, "Spr_Projectile_CannonBall");
            if (cannonBallSpr != null)
            {
                string cbPath = "Assets/_Project/Prefabs/Projectiles/CannonBall.prefab";
                if (File.Exists(cbPath))
                {
                    GameObject root = PrefabUtility.LoadPrefabContents(cbPath);
                    try
                    {
                        if (root.TryGetComponent(out SpriteRenderer sr))
                        {
                            bool changed = sr.sprite != cannonBallSpr || sr.color != Color.white || sr.sortingOrder < 14;
                            if (changed)
                            {
                                sr.sprite = cannonBallSpr;
                                sr.color = Color.white;
                                if (sr.sortingOrder < 14) sr.sortingOrder = 15;
                                PrefabUtility.SaveAsPrefabAsset(root, cbPath);
                                count++;
                            }
                        }
                    }
                    finally
                    {
                        PrefabUtility.UnloadPrefabContents(root);
                    }
                }
            }

            return count;
        }

        private static void ResolveBuildingSprites(
            BuildingDataSO bld,
            Dictionary<string, Sprite> map,
            out Sprite iconSpr,
            out Sprite baseSpr,
            out Sprite cannonHeadSpr)
        {
            iconSpr = null;
            baseSpr = null;
            cannonHeadSpr = null;

            string id = (bld.buildingId ?? string.Empty).Trim().ToLowerInvariant();
            int tier = Mathf.Clamp(bld.tier, 1, 6);

            if (bld.category == BuildingCategory.CannonTower || id.StartsWith("cannon_") || id.Contains("cannon"))
            {
                baseSpr = GetSprite(map, $"Spr_Bld_CannonBase_T{tier}", $"Spr_Bld_CannonTower_T{tier}");
                cannonHeadSpr = GetSprite(map, $"Spr_Bld_CannonHead_T{tier}");
                iconSpr = GetSprite(map, $"Spr_Bld_CannonTower_T{tier}", $"Spr_Bld_CannonBase_T{tier}");
                return;
            }

            string spriteKey = null;
            if (bld.category == BuildingCategory.Wall || id.Contains("wall"))
                spriteKey = $"Spr_Bld_Wall_T{tier}";
            else if (bld.category == BuildingCategory.Door || id.StartsWith("door_"))
                spriteKey = $"Spr_Bld_Door_T{tier}";
            else if (bld.category == BuildingCategory.TeslaTower || id.Contains("tesla"))
                spriteKey = $"Spr_Bld_TeslaTower_T{tier}";
            else if (bld.category == BuildingCategory.PowerTower || id.Contains("power_tower") || id.Contains("pwr_p"))
                spriteKey = $"Spr_Bld_PowerTower_P{tier}";
            else if (bld.category == BuildingCategory.AuraTower || id.StartsWith("aura_") || id.Contains("twr_"))
            {
                if (bld.auraType == AuraType.SpeedDown || id.Contains("speed"))
                    spriteKey = "Spr_Bld_AuraTower_SpeedDown";
                else if (bld.auraType == AuraType.PowerDown || id.Contains("power"))
                    spriteKey = "Spr_Bld_AuraTower_PowerDown";
                else
                    spriteKey = "Spr_Bld_AuraTower_Healing";
            }
            else if (id.Contains("trap_wood") || bld.name.Contains("WoodTrap"))
                spriteKey = "Spr_Bld_WoodTrap";
            else if (id.Contains("trap_iron") || bld.name.Contains("IronTrap"))
                spriteKey = "Spr_Bld_IronTrap";
            else if (id.Contains("worktable"))
                spriteKey = "Spr_Bld_Station_Worktable";
            else if (id.Contains("factory"))
                spriteKey = "Spr_Bld_Station_Factory";
            else if (id.Contains("anvil"))
                spriteKey = "Spr_Bld_Station_Anvil";
            else if (id.Contains("laboratory"))
                spriteKey = "Spr_Bld_Station_Laboratory";
            else if (id.Contains("campfire"))
                spriteKey = "Spr_Bld_Campfire";
            else if (id.Contains("torch"))
                spriteKey = "Spr_Bld_Torch";
            else if (id.Contains("tent"))
                spriteKey = "Spr_Bld_Tent";
            else if (id.Contains("storage"))
                spriteKey = "Spr_Bld_Storage";
            else if (id.Contains("water_purifier"))
                spriteKey = "Spr_Bld_WaterPurifier";
            else if (id.Contains("toilet"))
                spriteKey = "Spr_Bld_Toilet";
            else if (id.Contains("sapling"))
                spriteKey = "Spr_Bld_Sapling";

            baseSpr = GetSprite(map, spriteKey);
            iconSpr = baseSpr;
        }

        private static bool UpdateBuildingPrefabSprites(string prefabPath, Sprite baseSpr, Sprite cannonHeadSpr)
        {
            if (string.IsNullOrEmpty(prefabPath) || !File.Exists(prefabPath) || baseSpr == null)
                return false;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                bool changed = false;

                SpriteRenderer rootSr = null;
                if (root.TryGetComponent(out DoorBuilding _))
                {
                    Transform doorVis = root.transform.Find("DoorVisual");
                    if (doorVis != null) doorVis.TryGetComponent(out rootSr);
                }
                if (rootSr == null)
                    root.TryGetComponent(out rootSr);

                if (rootSr != null && (rootSr.sprite != baseSpr || rootSr.color != Color.white))
                {
                    rootSr.sprite = baseSpr;
                    rootSr.color = Color.white;
                    changed = true;
                }

                if (cannonHeadSpr != null && root.TryGetComponent(out BaseTower _))
                {
                    Transform turretHead = root.transform.Find("TurretHead");
                    if (turretHead != null)
                    {
                        if (!turretHead.TryGetComponent(out SpriteRenderer headSr))
                        {
                            headSr = turretHead.gameObject.AddComponent<SpriteRenderer>();
                            changed = true;
                        }

                        int targetOrder = rootSr != null ? rootSr.sortingOrder + 1 : 6;
                        int targetLayer = rootSr != null ? rootSr.sortingLayerID : headSr.sortingLayerID;

                        if (headSr.sprite != cannonHeadSpr ||
                            headSr.color != Color.white ||
                            headSr.sortingOrder != targetOrder ||
                            headSr.sortingLayerID != targetLayer)
                        {
                            headSr.sprite = cannonHeadSpr;
                            headSr.color = Color.white;
                            headSr.sortingLayerID = targetLayer;
                            headSr.sortingOrder = targetOrder;
                            if (rootSr != null && rootSr.sharedMaterial != null)
                                headSr.sharedMaterial = rootSr.sharedMaterial;
                            changed = true;
                        }
                    }
                }

                if (changed)
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

                return changed;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static int SyncBuildingKitIcons(Dictionary<string, Sprite> map)
        {
            int count = 0;
            List<ItemDataSO> items = EditorAssetHelper.FindAllAssets<ItemDataSO>();

            for (int i = 0; i < items.Count; i++)
            {
                ItemDataSO kit = items[i];
                if (kit == null || kit.category != ItemCategory.BuildingKit)
                    continue;

                Sprite targetIcon = null;
                if (kit.buildingToPlace != null && kit.buildingToPlace.icon != null)
                {
                    targetIcon = kit.buildingToPlace.icon;
                }
                else if (kit.name.StartsWith("Kit_", StringComparison.OrdinalIgnoreCase))
                {
                    string suffix = kit.name.Substring("Kit_".Length);
                    targetIcon = GetSprite(map, $"Spr_Bld_{suffix}", $"Spr_Bld_Station_{suffix}");
                }

                if (targetIcon != null && kit.icon != targetIcon)
                {
                    kit.icon = targetIcon;
                    EditorUtility.SetDirty(kit);
                    count++;
                }
            }

            return count;
        }

        // ==================== 9. 8 Ô NỀN ĐỊA HÌNH TILEMAP ====================

        private static int BindTerrainTiles(Dictionary<string, Sprite> map)
        {
            int count = 0;

            for (int i = 0; i < TileBindings.Length; i++)
            {
                string tilePath = $"Assets/_Project/Art/Tilemaps/{TileBindings[i].tileAsset}.asset";
                Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
                Sprite spr = GetSprite(map, TileBindings[i].spriteName);

                if (tile == null || spr == null) continue;

                if (tile.sprite != spr || tile.color != Color.white)
                {
                    tile.sprite = spr;
                    tile.color = Color.white;
                    EditorUtility.SetDirty(tile);
                    count++;
                }
            }

            return count;
        }

        private static bool UpdateSinglePrefabRootSprite(string prefabPath, Sprite newSprite, bool resetTintToWhite)
        {
            if (string.IsNullOrEmpty(prefabPath) || !File.Exists(prefabPath) || newSprite == null)
                return false;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                SpriteRenderer sr = root.GetComponent<SpriteRenderer>();
                if (sr == null)
                    sr = root.GetComponentInChildren<SpriteRenderer>();

                if (sr == null)
                    return false;

                bool needColorReset = resetTintToWhite && sr.color != Color.white;
                if (sr.sprite == newSprite && !needColorReset)
                    return false;

                sr.sprite = newSprite;
                if (resetTintToWhite)
                    sr.color = Color.white;

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
#endif

