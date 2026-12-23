using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click xây dựng & mở rộng Đảo hoang 12x ngay trong 02_Gameplay.unity
    /// bằng bộ Tile tại Assets/_Project/Art/Tilemaps và hiệu năng cao (SetTilesBlock).
    /// </summary>
    public static class IslandTerrainBuilderEditor
    {
        private const string TilemapsFolder = "Assets/_Project/Art/Tilemaps";
        private const string WorldPalettePath = TilemapsFolder + "/WorldPalette.prefab";
        private const string ConfigFolder = "Assets/_Project/ScriptableObjects/Config";
        private const string ConfigPath = ConfigFolder + "/IslandTerrainConfig_Default.asset";
        private const string GameplayScenePath = "Assets/_Project/Scenes/02_Gameplay.unity";

        private const string HillTilePath = TilemapsFolder + "/HillTile.asset";
        private const string OceanTilePath = TilemapsFolder + "/OceanTile.asset";
        private const string SandTilePath = TilemapsFolder + "/SandTile.asset";
        private const string DarkRockTilePath = TilemapsFolder + "/DarkRockTile.asset";
        private const string DirtPathTilePath = TilemapsFolder + "/DirtPathTile.asset";

        [MenuItem("SurvivalGame/Island Terrain Setup/1. Đồng bộ Tile vào Art-Tilemaps, WorldPalette & Nối GridSystem")]
        public static void CreateTilesPaletteAndWireGrid()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolder(TilemapsFolder);
            EnsureFolder(ConfigFolder);

            Tile hillTile = EnsureTileAsset(HillTilePath, TilemapsFolder + "/Tile_Hill.png", CreateHillSprite, Tile.ColliderType.Grid);
            Tile oceanTile = EnsureTileAsset(OceanTilePath, TilemapsFolder + "/Tile_Ocean.png", CreateOceanSprite, Tile.ColliderType.Grid);
            Tile sandTile = EnsureTileAsset(SandTilePath, TilemapsFolder + "/Tile_Sand.png", CreateSandSprite, Tile.ColliderType.None);
            Tile darkRockTile = EnsureTileAsset(DarkRockTilePath, TilemapsFolder + "/Tile_DarkRock.png", CreateDarkRockSprite, Tile.ColliderType.None);
            Tile dirtPathTile = EnsureTileAsset(DirtPathTilePath, TilemapsFolder + "/Tile_DirtPath.png", CreateDirtPathSprite, Tile.ColliderType.None);

            AddTilesToWorldPalette(hillTile, oceanTile, sandTile, darkRockTile, dirtPathTile);

            IslandTerrainConfigSO config = GetOrCreateConfig();
            BindDefaultTiles(config, hillTile, oceanTile, sandTile, darkRockTile, dirtPathTile);

            if (File.Exists(GameplayScenePath))
            {
                string prevScene = SceneManager.GetActiveScene().path;
                Scene gameplay = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

                EnsureAllSceneTilemapsAndWireGrid(out _, out _, out _, out _);
                EditorSceneManager.SaveScene(gameplay, GameplayScenePath);

                if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene) && prevScene != GameplayScenePath)
                    EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = config;
            EditorGUIUtility.PingObject(config);
            Debug.Log("[IslandTerrain] Hoàn tất Bước 1! Đã đồng bộ bộ Tile & nối GridSystem.");
        }

        [MenuItem("SurvivalGame/Island Terrain Setup/2. Mở rộng Đảo gấp 12 lần (97x76) & Phủ kín nền 02_Gameplay")]
        public static void ExpandTo12xAndPaintIsland()
        {
            if (SceneManager.GetActiveScene().path != GameplayScenePath)
            {
                Debug.LogWarning("[IslandTerrain] Hãy mở Scene 02_Gameplay.unity trước khi mở rộng & phủ nền Đảo!");
                return;
            }

            IslandTerrainConfigSO config = GetOrCreateConfig();
            config.islandRadiusX = 97f;
            config.islandRadiusY = 76f;
            config.oceanPadding = 16;
            config.paintInlandLakes = true;
            config.inlandLakeCount = 6;
            config.paintSampleHills = true;
            config.hillClusterCount = 14;
            BindMissingTilesOnly(config);
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();

            PaintIslandFromConfig();
        }

        [MenuItem("SurvivalGame/Island Terrain Setup/3. Phủ lại nền Đảo theo thông số hiện tại trong IslandTerrainConfigSO")]
        public static void PaintIslandFromConfig()
        {
            if (SceneManager.GetActiveScene().path != GameplayScenePath)
            {
                Debug.LogWarning("[IslandTerrain] Hãy mở Scene 02_Gameplay.unity trước khi phủ nền Đảo!");
                return;
            }

            IslandTerrainConfigSO config = AssetDatabase.LoadAssetAtPath<IslandTerrainConfigSO>(ConfigPath);
            if (config == null)
            {
                Debug.LogWarning("[IslandTerrain] Chưa có IslandTerrainConfig_Default.asset! Hãy chạy Bước 1 trước.");
                return;
            }

            BindMissingTilesOnly(config);
            if (config.grassTile == null)
            {
                Debug.LogWarning("[IslandTerrain] Ô 'Grass Tile' đang trống! Hãy kéo GrassTile từ Assets/_Project/Art/Tilemaps vào.");
                Selection.activeObject = config;
                return;
            }

            EnsureAllSceneTilemapsAndWireGrid(out Tilemap groundTm, out Tilemap waterTm, out Tilemap oceanTm, out Tilemap hillTm);

            TileBase grass = config.grassTile;
            TileBase grassAlt = config.grassAltTile != null ? config.grassAltTile : grass;
            TileBase sand = config.sandBeachTile != null ? config.sandBeachTile : grass;
            TileBase darkRock = config.darkRockTile != null ? config.darkRockTile : grass;
            TileBase dirt = config.dirtPathTile != null ? config.dirtPathTile : grass;
            TileBase water = config.waterTile;
            TileBase ocean = config.oceanTile;
            TileBase hill = config.hillTile;

            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            Vector2 center = player != null ? (Vector2)player.transform.position : Vector2.zero;
            Vector2Int origin = new Vector2Int(Mathf.FloorToInt(center.x), Mathf.FloorToInt(center.y));

            Undo.RegisterCompleteObjectUndo(groundTm, "Paint 12x Island Ground");
            Undo.RegisterCompleteObjectUndo(oceanTm, "Paint 12x Island Ocean");
            Undo.RegisterCompleteObjectUndo(hillTm, "Paint 12x Island Hills");
            if (config.paintInlandLakes && waterTm != null)
                Undo.RegisterCompleteObjectUndo(waterTm, "Paint 12x Island Lakes");

            float rX = Mathf.Max(8f, config.islandRadiusX);
            float rY = Mathf.Max(8f, config.islandRadiusY);
            int pad = Mathf.Max(8, config.oceanPadding);

            int minX = origin.x - Mathf.RoundToInt(rX) - pad;
            int maxX = origin.x + Mathf.RoundToInt(rX) + pad;
            int minY = origin.y - Mathf.RoundToInt(rY) - pad;
            int maxY = origin.y + Mathf.RoundToInt(rY) + pad;

            int width = maxX - minX + 1;
            int height = maxY - minY + 1;
            BoundsInt area = new BoundsInt(minX, minY, 0, width, height, 1);

            TileBase[] groundArr = new TileBase[width * height];
            TileBase[] oceanArr = new TileBase[width * height];
            TileBase[] hillArr = new TileBase[width * height];
            TileBase[] waterArr = (config.paintInlandLakes && waterTm != null && water != null)
                ? new TileBase[width * height]
                : null;

            float seedOffX = (config.terrainSeed % 997) * 1.37f;
            float seedOffY = ((config.terrainSeed / 7) % 991) * 1.91f;

            // --- Bước A: Tính mặt nạ Đảo (Biển vs Đất liền + Phân vùng Sinh thái) ---
            bool[] isLand = new bool[width * height];
            float[] edgeMetrics = new float[width * height];

            for (int y = minY; y <= maxY; y++)
            {
                int rowOffset = (y - minY) * width;
                for (int x = minX; x <= maxX; x++)
                {
                    int idx = rowOffset + (x - minX);
                    float dx = (x - origin.x) / rX;
                    float dy = (y - origin.y) / rY;
                    float radial = Mathf.Sqrt(dx * dx + dy * dy);

                    // Uốn lượn bờ biển tự nhiên theo 2 tần số Perlin Noise
                    float n1 = (Mathf.PerlinNoise((x + seedOffX) * 0.045f, (y + seedOffY) * 0.045f) - 0.5f) * 0.22f;
                    float n2 = (Mathf.PerlinNoise((x + seedOffX + 500f) * 0.11f, (y + seedOffY + 500f) * 0.11f) - 0.5f) * 0.08f;
                    float edgeMetric = radial + n1 + n2;
                    edgeMetrics[idx] = edgeMetric;

                    bool keepExistingWater = waterArr == null && waterTm != null && waterTm.HasTile(new Vector3Int(x, y, 0));

                    if (edgeMetric >= 1.0f && !keepExistingWater)
                    {
                        oceanArr[idx] = ocean;
                        continue;
                    }

                    isLand[idx] = true;
                    float distFromSpawn = Vector2.Distance(new Vector2(x, y), origin);
                    float biomeNoise = Mathf.PerlinNoise((x + seedOffX + 310f) * 0.07f, (y + seedOffY + 310f) * 0.07f);
                    float grassNoise = Mathf.PerlinNoise((x + seedOffX + 50f) * 0.22f, (y + seedOffY + 50f) * 0.22f);

                    if (edgeMetric >= 0.90f)
                        groundArr[idx] = sand;
                    else if (distFromSpawn <= 3.2f)
                        groundArr[idx] = dirt;
                    else if (edgeMetric >= 0.62f && biomeNoise > 0.48f)
                        groundArr[idx] = darkRock;
                    else
                        groundArr[idx] = grassNoise > 0.54f ? grassAlt : grass;
                }
            }

            // --- Bước B: Vẽ Hồ nước ngọt nội địa (1 hồ gần Spawn + các hồ rải đều quanh đảo) ---
            System.Random rng = new System.Random(config.terrainSeed);
            if (waterArr != null)
            {
                // Hồ 1: Hồ khởi đầu cách Spawn ~11 ô về phía Đông để Ngày 1 dễ múc nước
                StampEllipse(waterArr, isLand, edgeMetrics, minX, minY, width, height,
                    origin + new Vector2Int(11, 2), rx: 4, ry: 3, water, origin, minSpawnDist: 6.5f, maxEdgeMetric: 0.84f, sandBorderArr: groundArr, sandTile: sand);

                int extraLakes = Mathf.Max(0, config.inlandLakeCount - 1);
                for (int i = 0; i < extraLakes; i++)
                {
                    float baseAngle = (i / (float)Mathf.Max(1, extraLakes)) * Mathf.PI * 2f + 0.45f;
                    float angle = baseAngle + (float)(rng.NextDouble() * 0.45 - 0.225);
                    float distRatio = 0.36f + (float)rng.NextDouble() * 0.34f;
                    Vector2Int lakeCenter = origin + new Vector2Int(
                        Mathf.RoundToInt(Mathf.Cos(angle) * rX * distRatio),
                        Mathf.RoundToInt(Mathf.Sin(angle) * rY * distRatio));

                    int lrx = rng.Next(4, 8);
                    int lry = rng.Next(3, 6);
                    StampEllipse(waterArr, isLand, edgeMetrics, minX, minY, width, height,
                        lakeCenter, lrx, lry, water, origin, minSpawnDist: 14f, maxEdgeMetric: 0.82f, sandBorderArr: groundArr, sandTile: sand);
                }
            }

            // --- Bước C: Vẽ các cụm Đồi tự nhiên (14 cụm rải đều vòng trung & vòng ngoài, tránh Hồ & vùng Spawn) ---
            if (config.paintSampleHills && hill != null)
            {
                int hillCount = Mathf.Max(1, config.hillClusterCount);
                for (int i = 0; i < hillCount; i++)
                {
                    float baseAngle = (i / (float)hillCount) * Mathf.PI * 2f + 0.2f;
                    float angle = baseAngle + (float)(rng.NextDouble() * 0.35 - 0.175);
                    // Xen kẽ vòng trung (0.30..0.52) và vòng ngoài (0.55..0.78)
                    float distRatio = (i % 2 == 0)
                        ? 0.30f + (float)rng.NextDouble() * 0.22f
                        : 0.56f + (float)rng.NextDouble() * 0.22f;

                    Vector2Int hillCenter = origin + new Vector2Int(
                        Mathf.RoundToInt(Mathf.Cos(angle) * rX * distRatio),
                        Mathf.RoundToInt(Mathf.Sin(angle) * rY * distRatio));

                    int hrx = rng.Next(4, 9);
                    int hry = rng.Next(3, 7);
                    StampHillAvoidingWater(hillArr, waterArr, waterTm, isLand, edgeMetrics, minX, minY, width, height,
                        hillCenter, hrx, hry, hill, origin, Mathf.Max(12f, config.spawnSafeRadius + 4f), maxEdgeMetric: 0.84f);
                }
            }

            // --- Bước D: Nạp đồng loạt toàn bộ Tile chỉ bằng 1 lệnh SetTilesBlock mỗi Tilemap ---
            ApplyBlock(groundTm, area, groundArr);
            ApplyBlock(oceanTm, area, oceanArr);
            ApplyBlock(hillTm, area, hillArr);
            if (waterArr != null) ApplyBlock(waterTm, area, waterArr);

            Camera mainCam = Camera.main ?? Object.FindFirstObjectByType<Camera>();
            if (mainCam != null)
            {
                mainCam.backgroundColor = config.cameraOceanBackground;
                EditorUtility.SetDirty(mainCam);
            }

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log($"[IslandTerrain] Phủ xong Đảo hoang ({width}x{height} = {width * height:N0} ô, bán kính {rX:0}x{rY:0} — lớn gấp ~12 lần)! Nhớ bấm Ctrl+S để lưu Scene.");
        }

        // ==================== HELPERS VẼ CỤM & SET BLOCK ====================

        private static void ApplyBlock(Tilemap tm, BoundsInt area, TileBase[] tiles)
        {
            if (tm == null) return;
            tm.ClearAllTiles();
            tm.SetTilesBlock(area, tiles);
            tm.CompressBounds();
            if (tm.TryGetComponent(out CompositeCollider2D comp))
                comp.GenerateGeometry();
            EditorUtility.SetDirty(tm.gameObject);
        }

        private static void StampEllipse(
            TileBase[] targetArr, bool[] isLand, float[] edgeMetrics,
            int minX, int minY, int width, int height,
            Vector2Int center, int rx, int ry, TileBase tile,
            Vector2Int spawnOrigin, float minSpawnDist, float maxEdgeMetric,
            TileBase[] sandBorderArr, TileBase sandTile)
        {
            int padRx = rx + 2;
            int padRy = ry + 2;
            for (int dy = -padRy; dy <= padRy; dy++)
            {
                int y = center.y + dy;
                if (y < minY || y >= minY + height) continue;
                int row = (y - minY) * width;

                for (int dx = -padRx; dx <= padRx; dx++)
                {
                    int x = center.x + dx;
                    if (x < minX || x >= minX + width) continue;

                    int idx = row + (x - minX);
                    if (!isLand[idx] || edgeMetrics[idx] > maxEdgeMetric) continue;
                    if (Vector2.Distance(new Vector2(x, y), spawnOrigin) < minSpawnDist) continue;

                    float nx = dx / (float)Mathf.Max(1, rx);
                    float ny = dy / (float)Mathf.Max(1, ry);
                    float d2 = nx * nx + ny * ny;

                    if (d2 <= 0.92f)
                    {
                        targetArr[idx] = tile;
                    }
                    else if (sandBorderArr != null && sandTile != null && d2 <= 1.55f)
                    {
                        // Viền cát mỏng bao quanh mép hồ nước ngọt
                        sandBorderArr[idx] = sandTile;
                    }
                }
            }
        }

        private static void StampHillAvoidingWater(
            TileBase[] hillArr, TileBase[] waterArr, Tilemap existingWaterTm, bool[] isLand, float[] edgeMetrics,
            int minX, int minY, int width, int height,
            Vector2Int center, int rx, int ry, TileBase hillTile,
            Vector2Int spawnOrigin, float minSpawnDist, float maxEdgeMetric)
        {
            for (int dy = -ry; dy <= ry; dy++)
            {
                int y = center.y + dy;
                if (y < minY || y >= minY + height) continue;
                int row = (y - minY) * width;

                for (int dx = -rx; dx <= rx; dx++)
                {
                    int x = center.x + dx;
                    if (x < minX || x >= minX + width) continue;

                    float nx = dx / (float)Mathf.Max(1, rx);
                    float ny = dy / (float)Mathf.Max(1, ry);
                    if (nx * nx + ny * ny > 0.90f) continue;

                    int idx = row + (x - minX);
                    if (!isLand[idx] || edgeMetrics[idx] > maxEdgeMetric) continue;
                    if (Vector2.Distance(new Vector2(x, y), spawnOrigin) < minSpawnDist) continue;
                    if (waterArr != null && waterArr[idx] != null) continue;
                    if (waterArr == null && existingWaterTm != null && existingWaterTm.HasTile(new Vector3Int(x, y, 0))) continue;

                    hillArr[idx] = hillTile;
                }
            }
        }

        private static IslandTerrainConfigSO GetOrCreateConfig()
        {
            EnsureFolder(ConfigFolder);
            IslandTerrainConfigSO config = AssetDatabase.LoadAssetAtPath<IslandTerrainConfigSO>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<IslandTerrainConfigSO>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }
            return config;
        }

        private static void BindDefaultTiles(IslandTerrainConfigSO config, Tile hill, Tile ocean, Tile sand, Tile darkRock, Tile dirt)
        {
            TileBase grass = AssetDatabase.LoadAssetAtPath<TileBase>(TilemapsFolder + "/GrassTile.asset") ?? FindTileByExactName("GrassTile");
            TileBase water = AssetDatabase.LoadAssetAtPath<TileBase>(TilemapsFolder + "/WaterTile.asset") ?? FindTileByExactName("WaterTile");
            if (grass != null) config.grassTile = grass;
            if (water != null) config.waterTile = water;
            config.sandBeachTile = sand;
            config.darkRockTile = darkRock;
            config.dirtPathTile = dirt;
            config.hillTile = hill;
            config.oceanTile = ocean;
            EditorUtility.SetDirty(config);
        }

        private static void BindMissingTilesOnly(IslandTerrainConfigSO config)
        {
            if (config.grassTile == null) config.grassTile = AssetDatabase.LoadAssetAtPath<TileBase>(TilemapsFolder + "/GrassTile.asset") ?? FindTileByExactName("GrassTile");
            if (config.waterTile == null) config.waterTile = AssetDatabase.LoadAssetAtPath<TileBase>(TilemapsFolder + "/WaterTile.asset") ?? FindTileByExactName("WaterTile");
            if (config.sandBeachTile == null) config.sandBeachTile = AssetDatabase.LoadAssetAtPath<TileBase>(SandTilePath);
            if (config.darkRockTile == null) config.darkRockTile = AssetDatabase.LoadAssetAtPath<TileBase>(DarkRockTilePath);
            if (config.dirtPathTile == null) config.dirtPathTile = AssetDatabase.LoadAssetAtPath<TileBase>(DirtPathTilePath);
            if (config.hillTile == null) config.hillTile = AssetDatabase.LoadAssetAtPath<TileBase>(HillTilePath);
            if (config.oceanTile == null) config.oceanTile = AssetDatabase.LoadAssetAtPath<TileBase>(OceanTilePath);
        }

        // ==================== TẠO TILE, WORLDPALETTE & DỰNG TILEMAP ====================

        private static Tile EnsureTileAsset(
            string tilePath, string spritePath, System.Func<string, Sprite> spriteBuilder, Tile.ColliderType colliderType)
        {
            Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (spr == null) spr = spriteBuilder(spritePath);

            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = spr;
                tile.color = Color.white;
                tile.colliderType = colliderType;
                AssetDatabase.CreateAsset(tile, tilePath);
            }
            else if (tile.sprite == null)
            {
                tile.sprite = spr;
                tile.colliderType = colliderType;
                EditorUtility.SetDirty(tile);
            }
            return tile;
        }

        private static void AddTilesToWorldPalette(params TileBase[] tilesToAdd)
        {
            if (!File.Exists(WorldPalettePath) || tilesToAdd == null || tilesToAdd.Length == 0) return;

            GameObject paletteRoot = PrefabUtility.LoadPrefabContents(WorldPalettePath);
            if (paletteRoot == null) return;

            try
            {
                Tilemap paletteTm = paletteRoot.GetComponentInChildren<Tilemap>(true);
                if (paletteTm == null) return;

                HashSet<TileBase> existing = new HashSet<TileBase>();
                foreach (Vector3Int p in paletteTm.cellBounds.allPositionsWithin)
                {
                    TileBase t = paletteTm.GetTile(p);
                    if (t != null) existing.Add(t);
                }

                int nextX = 0;
                bool changed = false;
                for (int i = 0; i < tilesToAdd.Length; i++)
                {
                    TileBase t = tilesToAdd[i];
                    if (t == null || existing.Contains(t)) continue;
                    while (paletteTm.HasTile(new Vector3Int(nextX, 0, 0))) nextX++;
                    paletteTm.SetTile(new Vector3Int(nextX, 0, 0), t);
                    existing.Add(t);
                    nextX++;
                    changed = true;
                }

                if (changed) PrefabUtility.SaveAsPrefabAsset(paletteRoot, WorldPalettePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(paletteRoot);
            }
        }

        private static void EnsureAllSceneTilemapsAndWireGrid(
            out Tilemap groundTm, out Tilemap waterTm, out Tilemap oceanTm, out Tilemap hillTm)
        {
            GridSystem gridSystem = Object.FindFirstObjectByType<GridSystem>();
            Grid grid = Object.FindFirstObjectByType<Grid>();
            if (grid == null)
            {
                GameObject gridGo = new GameObject("Grid");
                grid = gridGo.AddComponent<Grid>();
                Undo.RegisterCreatedObjectUndo(gridGo, "Create Grid");
            }

            waterTm = FindTilemapByName(grid.transform, "WaterTilemap");
            groundTm = FindTilemapByName(grid.transform, "GroundTilemap");

            string sortingLayer = "Default";
            if (groundTm != null && groundTm.TryGetComponent(out TilemapRenderer gRend)) sortingLayer = gRend.sortingLayerName;
            else if (waterTm != null && waterTm.TryGetComponent(out TilemapRenderer wRend)) sortingLayer = wRend.sortingLayerName;
            else if (SortingLayer.IsValid(SortingLayer.NameToID("Ground"))) sortingLayer = "Ground";

            int blockingLayer = waterTm != null ? waterTm.gameObject.layer : 0;

            groundTm = EnsureWalkableTilemap(grid.transform, "GroundTilemap", sortingLayer, sortingOrder: 0);
            if (waterTm == null)
                waterTm = EnsureBlockingTilemap(grid.transform, "WaterTilemap", blockingLayer, sortingLayer, sortingOrder: 1);
            else if (waterTm.TryGetComponent(out TilemapRenderer waterRend))
            {
                waterRend.sortingLayerName = sortingLayer;
                waterRend.sortingOrder = 1;
                EditorUtility.SetDirty(waterTm.gameObject);
            }

            oceanTm = EnsureBlockingTilemap(grid.transform, "OceanTilemap", blockingLayer, sortingLayer, sortingOrder: 1);
            hillTm = EnsureBlockingTilemap(grid.transform, "HillTilemap", blockingLayer, sortingLayer, sortingOrder: 2);

            if (gridSystem != null)
            {
                SerializedObject so = new SerializedObject(gridSystem);
                so.FindProperty("_waterTilemap").objectReferenceValue = waterTm;
                so.FindProperty("_hillTilemap").objectReferenceValue = hillTm;
                so.FindProperty("_oceanTilemap").objectReferenceValue = oceanTm;
                so.FindProperty("_allowNaturalTerrainEnclosure").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(gridSystem);
            }
        }

        private static Tilemap EnsureWalkableTilemap(Transform gridParent, string name, string sortingLayer, int sortingOrder)
        {
            Tilemap tm = FindTilemapByName(gridParent, name);
            GameObject go;
            if (tm == null)
            {
                go = new GameObject(name);
                go.transform.SetParent(gridParent, false);
                Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
                tm = go.AddComponent<Tilemap>();
                go.AddComponent<TilemapRenderer>();
            }
            else go = tm.gameObject;

            TilemapRenderer rend = GetOrAddComponent<TilemapRenderer>(go);
            if (SortingLayer.IsValid(SortingLayer.NameToID(sortingLayer))) rend.sortingLayerName = sortingLayer;
            rend.sortingOrder = sortingOrder;
            EditorUtility.SetDirty(go);
            return tm;
        }

        private static Tilemap EnsureBlockingTilemap(Transform gridParent, string name, int layer, string sortingLayer, int sortingOrder)
        {
            Tilemap tm = FindTilemapByName(gridParent, name);
            GameObject go;
            if (tm == null)
            {
                go = new GameObject(name);
                go.transform.SetParent(gridParent, false);
                Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
                tm = go.AddComponent<Tilemap>();
                go.AddComponent<TilemapRenderer>();
            }
            else go = tm.gameObject;

            go.layer = layer;
            TilemapRenderer rend = GetOrAddComponent<TilemapRenderer>(go);
            if (SortingLayer.IsValid(SortingLayer.NameToID(sortingLayer))) rend.sortingLayerName = sortingLayer;
            rend.sortingOrder = sortingOrder;

            Rigidbody2D rb = GetOrAddComponent<Rigidbody2D>(go);
            rb.bodyType = RigidbodyType2D.Static;
            CompositeCollider2D compCol = GetOrAddComponent<CompositeCollider2D>(go);
            compCol.geometryType = CompositeCollider2D.GeometryType.Polygons;
            TilemapCollider2D tmCol = GetOrAddComponent<TilemapCollider2D>(go);
            tmCol.compositeOperation = Collider2D.CompositeOperation.Merge;

            EditorUtility.SetDirty(go);
            return tm;
        }

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            if (!go.TryGetComponent(out T comp)) comp = go.AddComponent<T>();
            return comp;
        }

        private static Tilemap FindTilemapByName(Transform parent, string name)
        {
            Transform tr = parent.Find(name);
            return tr != null ? tr.GetComponent<Tilemap>() : null;
        }

        private static TileBase FindTileByExactName(string exactName)
        {
            foreach (string g in AssetDatabase.FindAssets("t:TileBase"))
            {
                TileBase t = AssetDatabase.LoadAssetAtPath<TileBase>(AssetDatabase.GUIDToAssetPath(g));
                if (t != null && string.Equals(t.name, exactName, System.StringComparison.OrdinalIgnoreCase))
                    return t;
            }
            return null;
        }

        private static Sprite CreateHillSprite(string path)
        {
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color baseRock = new Color(0.42f, 0.44f, 0.40f, 1f);
            Color cliffDark = new Color(0.28f, 0.30f, 0.28f, 1f);
            Color topMoss = new Color(0.34f, 0.54f, 0.24f, 1f);
            Color topHighlight = new Color(0.44f, 0.64f, 0.32f, 1f);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, y < 14 ? ((x % 8 < 4) ? cliffDark : baseRock) : (y < 24 ? baseRock : ((y > 56 || x < 3 || x >= s - 3) ? topHighlight : (((x + y) % 13 == 0) ? topHighlight : topMoss))));
            tex.Apply();
            return SaveTileSprite(tex, path);
        }

        private static Sprite CreateOceanSprite(string path)
        {
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color deepSea = new Color(0.08f, 0.30f, 0.56f, 1f);
            Color midSea = new Color(0.10f, 0.34f, 0.62f, 1f);
            Color foam = new Color(0.42f, 0.72f, 0.92f, 1f);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    bool wave = ((y == 18 || y == 19) && x >= 10 && x <= 26) || ((y == 44 || y == 45) && x >= 34 && x <= 52);
                    tex.SetPixel(x, y, wave ? foam : (((x / 32 + y / 32) % 2 == 0) ? deepSea : midSea));
                }
            tex.Apply();
            return SaveTileSprite(tex, path);
        }

        private static Sprite CreateSandSprite(string path)
        {
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color sand = new Color(0.92f, 0.84f, 0.54f, 1f);
            Color grain = new Color(0.84f, 0.75f, 0.44f, 1f);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, ((x * 7 + y * 13) % 29 == 0) ? grain : sand);
            tex.Apply();
            return SaveTileSprite(tex, path);
        }

        private static Sprite CreateDarkRockSprite(string path)
        {
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color ground = new Color(0.46f, 0.48f, 0.46f, 1f);
            Color speckle = new Color(0.38f, 0.40f, 0.38f, 1f);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, ((x * 11 + y * 17) % 23 == 0) ? speckle : ground);
            tex.Apply();
            return SaveTileSprite(tex, path);
        }

        private static Sprite CreateDirtPathSprite(string path)
        {
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color dirt = new Color(0.68f, 0.54f, 0.36f, 1f);
            Color pebble = new Color(0.58f, 0.45f, 0.29f, 1f);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, ((x * 5 + y * 9) % 27 == 0) ? pebble : dirt);
            tex.Apply();
            return SaveTileSprite(tex, path);
        }

        private static Sprite SaveTileSprite(Texture2D tex, string path)
        {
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

        private static void EnsureFolder(string path)
        {
            if (!Directory.Exists(path)) { Directory.CreateDirectory(path); AssetDatabase.Refresh(); }
        }
    }
}