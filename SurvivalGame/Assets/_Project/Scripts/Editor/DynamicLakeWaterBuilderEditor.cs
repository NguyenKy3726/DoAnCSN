using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Systems.Grid;
using SurvivalGame.Systems.Save;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click cho Hồ nước cạn đồng loạt theo lớp viền nối kín (Chebyshev 8 hướng) & giữ chuột liên tục:
    /// 1) Cấu hình DryWaterTile, WorldConfigSO & nối LakeWaterManager vào 02_Gameplay.
    /// 2) Vẽ 2 hồ mẫu cạnh Player (Chữ Thập 5 ô + Hồ Vuông 3x3) để nghiệm thu song song cả 2 trường hợp.
    /// 3) Cấp 20 Xô rỗng, 10 Chai rỗng, 10 Thịt chín & 10 Chai nước sạch khi đang Play.
    /// </summary>
    public static class DynamicLakeWaterBuilderEditor
    {
        private const string TilemapsFolder = "Assets/_Project/Art/Tilemaps";
        private const string WorldPalettePath = TilemapsFolder + "/WorldPalette.prefab";
        private const string DryWaterTilePath = TilemapsFolder + "/DryWaterTile.asset";
        private const string DryWaterSpritePath = TilemapsFolder + "/Tile_DryWater.png";
        private const string ConfigFolder = "Assets/_Project/ScriptableObjects/Config";
        private const string SoItems = "Assets/_Project/ScriptableObjects/Items";
        private const string GameplayScenePath = "Assets/_Project/Scenes/02_Gameplay.unity";

        [MenuItem("SurvivalGame/Hồ nước cạn động/1. Tạo DryWaterTile, Cấu hình SO & Gắn LakeWaterManager vào 02_Gameplay")]
        public static void SetupDynamicLakeWaterSystem()
        {
            if (Application.isPlaying)
            {
                Debug.LogWarning("[DynamicLakeWater] Hãy tắt Play Mode trước khi chạy Mục 1!");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolder(TilemapsFolder);

            Tile dryTile = EnsureDryWaterTile();
            AddTileToWorldPalette(dryTile);

            IslandTerrainConfigSO terrainCfg = AssetDatabase.LoadAssetAtPath<IslandTerrainConfigSO>(ConfigFolder + "/IslandTerrainConfig_Default.asset")
                                            ?? FindFirstAsset<IslandTerrainConfigSO>();
            if (terrainCfg != null)
            {
                terrainCfg.dryWaterTile = dryTile;
                EditorUtility.SetDirty(terrainCfg);
            }

            WorldConfigSO worldCfg = FindFirstAsset<WorldConfigSO>();
            if (worldCfg != null)
            {
                worldCfg.waterUnitsPerTile = 2;
                worldCfg.waterScoopCooldown = 0.35f;
                worldCfg.consumeRepeatInterval = 0.35f;
                worldCfg.holdInteractRepeatInterval = 0.35f;
                EditorUtility.SetDirty(worldCfg);
            }

            if (File.Exists(GameplayScenePath))
            {
                string prevScene = SceneManager.GetActiveScene().path;
                Scene gameplay = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

                GridSystem gridSystem = Object.FindFirstObjectByType<GridSystem>();
                Tilemap waterTm = FindWaterTilemap();

                LakeWaterManager lakeMgr = Object.FindFirstObjectByType<LakeWaterManager>();
                if (lakeMgr == null)
                {
                    GameObject go = new GameObject("LakeWaterManager");
                    Undo.RegisterCreatedObjectUndo(go, "Create LakeWaterManager");
                    lakeMgr = go.AddComponent<LakeWaterManager>();
                }

                SerializedObject lSO = new SerializedObject(lakeMgr);
                lSO.FindProperty("_worldConfig").objectReferenceValue = worldCfg;
                lSO.FindProperty("_terrainConfig").objectReferenceValue = terrainCfg;
                lSO.FindProperty("_gridSystem").objectReferenceValue = gridSystem;
                lSO.FindProperty("_waterTilemap").objectReferenceValue = waterTm;
                if (terrainCfg != null)
                {
                    lSO.FindProperty("_wetWaterTile").objectReferenceValue = terrainCfg.waterTile;
                    lSO.FindProperty("_dryWaterTile").objectReferenceValue = dryTile;
                }
                lSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(lakeMgr);

                PlayerHotbarActionController hotbarCtrl = Object.FindFirstObjectByType<PlayerHotbarActionController>();
                if (hotbarCtrl != null)
                {
                    SerializedObject hSO = new SerializedObject(hotbarCtrl);
                    hSO.FindProperty("_lakeWaterManager").objectReferenceValue = lakeMgr;
                    hSO.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(hotbarCtrl);
                }

                GameSaveManager saveMgr = Object.FindFirstObjectByType<GameSaveManager>();
                if (saveMgr != null)
                {
                    SerializedObject sSO = new SerializedObject(saveMgr);
                    sSO.FindProperty("_lakeWaterManager").objectReferenceValue = lakeMgr;
                    sSO.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(saveMgr);
                }

                EditorSceneManager.SaveScene(gameplay, GameplayScenePath);

                if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene) && prevScene != GameplayScenePath)
                    EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[DynamicLakeWater] Hoàn tất cấu hình Hồ cạn theo viền nối kín 8 hướng!");
        }

        [MenuItem("SurvivalGame/Hồ nước cạn động/2. Vẽ 2 hồ mẫu Test (Chữ Thập 5 ô & Hồ Vuông 3x3) cạnh Player")]
        public static void PaintTestLakesNearPlayer()
        {
            if (SceneManager.GetActiveScene().path != GameplayScenePath)
            {
                Debug.LogWarning("[DynamicLakeWater] Hãy mở Scene 02_Gameplay.unity trước khi vẽ hồ mẫu!");
                return;
            }

            Tilemap waterTm = FindWaterTilemap();
            IslandTerrainConfigSO terrainCfg = AssetDatabase.LoadAssetAtPath<IslandTerrainConfigSO>(ConfigFolder + "/IslandTerrainConfig_Default.asset")
                                            ?? FindFirstAsset<IslandTerrainConfigSO>();

            if (waterTm == null || terrainCfg == null || terrainCfg.waterTile == null)
            {
                Debug.LogWarning("[DynamicLakeWater] Thiếu WaterTilemap hoặc WaterTile trong IslandTerrainConfig_Default!");
                return;
            }

            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            Vector3 pPos = player != null ? player.transform.position : Vector3.zero;
            int px = Mathf.FloorToInt(pPos.x);
            int py = Mathf.FloorToInt(pPos.y);

            // Hồ mẫu A: Chữ thập 5 ô (bên trái-trên Player -> 1 viền 5 ô, cạn cùng lúc ở Xô thứ 5)
            Vector3Int crossCenter = new Vector3Int(px - 4, py + 3, 0);
            Vector3Int[] crossOffsets =
            {
                Vector3Int.zero, Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right
            };

            // Hồ mẫu B: Vuông 3x3 = 9 ô (bên trái-dưới Player -> Viền 8 ô cạn cùng lúc ở Xô 8, còn 1 ô giữa; Xô 9 cạn sạch)
            Vector3Int squareCenter = new Vector3Int(px - 4, py - 3, 0);

            if (!Application.isPlaying)
                Undo.RegisterCompleteObjectUndo(waterTm, "Paint Cross & 3x3 Test Lakes");

            for (int i = 0; i < crossOffsets.Length; i++)
                waterTm.SetTile(crossCenter + crossOffsets[i], terrainCfg.waterTile);

            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    waterTm.SetTile(squareCenter + new Vector3Int(dx, dy, 0), terrainCfg.waterTile);

            waterTm.CompressBounds();
            if (waterTm.TryGetComponent(out CompositeCollider2D comp))
                comp.GenerateGeometry();

            if (Application.isPlaying)
            {
                LakeWaterManager lakeMgr = LakeWaterManager.Instance ?? Object.FindFirstObjectByType<LakeWaterManager>();
                if (lakeMgr != null)
                    lakeMgr.ScanWaterTilemapAndBuildLakes();

                Debug.Log("[DynamicLakeWater] (Play Mode) Đã vẽ 2 hồ mẫu bên trái Player: Trên = Chữ Thập 5 ô (cạn cùng lúc ở Xô 5), Dưới = Vuông 3x3 (viền 8 ô cạn ở Xô 8 -> còn 1 ô giữa -> Xô 9 cạn hết)!");
            }
            else
            {
                EditorUtility.SetDirty(waterTm.gameObject);
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                Debug.Log("[DynamicLakeWater] Đã vẽ 2 hồ mẫu Chữ Thập 5 ô & Vuông 3x3 bên trái Player!");
            }
        }

        [MenuItem("SurvivalGame/Hồ nước cạn động/3. Cấp đồ Test (20 Xô, 10 Chai, 10 Thịt chín, 10 Nước sạch) khi Play")]
        public static void GrantContainersInPlayMode()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[DynamicLakeWater] Hãy bấm Play ở 02_Gameplay trước!");
                return;
            }

            PlayerInventoryController inv = Object.FindFirstObjectByType<PlayerInventoryController>();
            if (inv == null || inv.Model == null)
            {
                Debug.LogWarning("[DynamicLakeWater] Không tìm thấy PlayerInventoryController trong Scene!");
                return;
            }

            AddItem(inv.Model, SoItems + "/Item_EmptyBucket.asset", "empty_bucket", 20);
            AddItem(inv.Model, SoItems + "/Item_EmptyBottle.asset", "empty_bottle", 10);
            AddItem(inv.Model, SoItems + "/Item_CookedMeat.asset", "cooked_meat", 10);
            AddItem(inv.Model, SoItems + "/Item_CleanWater.asset", "clean_water", 10);

            Debug.Log("[DynamicLakeWater] Đã cấp 20 Xô rỗng, 10 Chai rỗng, 10 Thịt chín & 10 Chai nước sạch!");
        }

        // ==================== HELPERS ====================

        private static void AddItem(InventoryModel model, string assetPath, string itemId, int amount)
        {
            ItemDataSO item = FindItemByPathOrId(assetPath, itemId);
            if (item != null) model.AddItem(item, amount);
            else Debug.LogWarning($"[DynamicLakeWater] Không tìm thấy {itemId} ({assetPath})!");
        }

        private static ItemDataSO FindItemByPathOrId(string assetPath, string itemId)
        {
            ItemDataSO direct = AssetDatabase.LoadAssetAtPath<ItemDataSO>(assetPath);
            if (direct != null) return direct;

            string[] guids = AssetDatabase.FindAssets("t:ItemDataSO");
            for (int i = 0; i < guids.Length; i++)
            {
                ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (item != null && item.itemId == itemId) return item;
            }
            return null;
        }

        private static Tile EnsureDryWaterTile()
        {
            Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(DryWaterSpritePath);
            if (spr == null) spr = CreateDryLakebedSprite(DryWaterSpritePath);

            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(DryWaterTilePath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = spr;
                tile.color = Color.white;
                tile.colliderType = Tile.ColliderType.Grid;
                AssetDatabase.CreateAsset(tile, DryWaterTilePath);
            }
            else
            {
                tile.sprite = spr;
                tile.colliderType = Tile.ColliderType.Grid;
                EditorUtility.SetDirty(tile);
            }
            return tile;
        }

        private static Sprite CreateDryLakebedSprite(string path)
        {
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color mudBase = new Color(0.74f, 0.65f, 0.46f, 1f);
            Color mudRim = new Color(0.62f, 0.52f, 0.34f, 1f);
            Color crack = new Color(0.45f, 0.36f, 0.22f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    bool rim = x < 3 || x >= s - 3 || y < 3 || y >= s - 3;
                    bool crackLine = (Mathf.Abs((x + y) - 48) <= 1 && x > 10 && x < 42)
                                  || (Mathf.Abs((x - y) - 10) <= 1 && y > 14 && y < 44)
                                  || (Mathf.Abs(y - 22) <= 1 && x > 28 && x < 54);
                    tex.SetPixel(x, y, crackLine ? crack : (rim ? mudRim : mudBase));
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
                imp.spritePixelsPerUnit = 64f;
                imp.filterMode = FilterMode.Point;
                imp.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void AddTileToWorldPalette(TileBase tileToAdd)
        {
            if (!File.Exists(WorldPalettePath) || tileToAdd == null) return;

            GameObject paletteRoot = PrefabUtility.LoadPrefabContents(WorldPalettePath);
            if (paletteRoot == null) return;

            try
            {
                Tilemap paletteTm = paletteRoot.GetComponentInChildren<Tilemap>(true);
                if (paletteTm == null) return;

                foreach (Vector3Int p in paletteTm.cellBounds.allPositionsWithin)
                {
                    if (paletteTm.GetTile(p) == tileToAdd) return;
                }

                int nextX = 0;
                while (paletteTm.HasTile(new Vector3Int(nextX, 0, 0))) nextX++;
                paletteTm.SetTile(new Vector3Int(nextX, 0, 0), tileToAdd);
                PrefabUtility.SaveAsPrefabAsset(paletteRoot, WorldPalettePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(paletteRoot);
            }
        }

        private static Tilemap FindWaterTilemap()
        {
            UnityEngine.Grid grid = Object.FindFirstObjectByType<UnityEngine.Grid>();
            if (grid == null) return null;
            Transform tr = grid.transform.Find("WaterTilemap");
            return tr != null && tr.TryGetComponent(out Tilemap tm) ? tm : null;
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
    }
}