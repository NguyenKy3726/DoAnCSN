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
    /// Công cụ Editor 1-click chuẩn hóa Địa hình Đảo hoang ngay trong thư mục gốc Assets/_Project/Art/Tilemaps:
    /// 1) Sinh các cặp Sprite + Tile còn thiếu (Hill, Ocean, Sand, DarkRock, DirtPath) cạnh GrassTile & WaterTile,
    ///    tự nạp vào WorldPalette.prefab, cập nhật IslandTerrainConfig_Default.asset và nối dây GridSystem.
    /// 2) Phủ nền Đảo hoang trên 02_Gameplay bằng chính bộ Tile trong IslandTerrainConfig_Default.asset.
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

        [MenuItem("SurvivalGame/Island Terrain Setup/1. Tạo bộ Tile vào Art-Tilemaps, Nạp WorldPalette & Nối GridSystem")]
        public static void CreateTilesPaletteAndWireGrid()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolder(TilemapsFolder);
            EnsureFolder(ConfigFolder);

            // 1. Tạo các Sprite + Tile mới ngay trong Assets/_Project/Art/Tilemaps (không đụng GrassTile & WaterTile cũ)
            Tile hillTile = EnsureTileAsset(HillTilePath, TilemapsFolder + "/Tile_Hill.png", CreateHillSprite, Tile.ColliderType.Grid);
            Tile oceanTile = EnsureTileAsset(OceanTilePath, TilemapsFolder + "/Tile_Ocean.png", CreateOceanSprite, Tile.ColliderType.Grid);
            Tile sandTile = EnsureTileAsset(SandTilePath, TilemapsFolder + "/Tile_Sand.png", CreateSandSprite, Tile.ColliderType.None);
            Tile darkRockTile = EnsureTileAsset(DarkRockTilePath, TilemapsFolder + "/Tile_DarkRock.png", CreateDarkRockSprite, Tile.ColliderType.None);
            Tile dirtPathTile = EnsureTileAsset(DirtPathTilePath, TilemapsFolder + "/Tile_DirtPath.png", CreateDirtPathSprite, Tile.ColliderType.None);

            // 2. Tự động nạp các Tile mới vào WorldPalette.prefab để bạn mở Tile Palette vẽ tay được ngay
            AddTilesToWorldPalette(hillTile, oceanTile, sandTile, darkRockTile, dirtPathTile);

            // 3. Tạo / cập nhật IslandTerrainConfig_Default.asset trỏ đúng các Tile trong Art/Tilemaps
            IslandTerrainConfigSO config = AssetDatabase.LoadAssetAtPath<IslandTerrainConfigSO>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<IslandTerrainConfigSO>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            TileBase grassTile = AssetDatabase.LoadAssetAtPath<TileBase>(TilemapsFolder + "/GrassTile.asset")
                              ?? FindTileByExactName("GrassTile");
            if (grassTile != null) config.grassTile = grassTile;

            config.sandBeachTile = sandTile;
            config.darkRockTile = darkRockTile;
            config.dirtPathTile = dirtPathTile;
            config.hillTile = hillTile;
            config.oceanTile = oceanTile;
            EditorUtility.SetDirty(config);

            // 4. Đảm bảo 02_Gameplay có đủ 4 Tilemap và nối dây vào GridSystem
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
            Debug.Log("[IslandTerrain] Hoàn tất Bước 1! Đã tạo đủ Tile trong Assets/_Project/Art/Tilemaps, nạp vào WorldPalette & nối GridSystem!");
        }

        [MenuItem("SurvivalGame/Island Terrain Setup/2. Phủ nền Đảo hoang bằng bộ Tile trong IslandTerrainConfigSO")]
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
            TileBase ocean = config.oceanTile;
            TileBase hill = config.hillTile;

            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            Vector2 center = player != null ? (Vector2)player.transform.position : Vector2.zero;
            Vector2Int origin = new Vector2Int(Mathf.FloorToInt(center.x), Mathf.FloorToInt(center.y));

            Undo.RegisterCompleteObjectUndo(groundTm, "Paint Island Ground");
            Undo.RegisterCompleteObjectUndo(oceanTm, "Paint Island Ocean");
            Undo.RegisterCompleteObjectUndo(hillTm, "Paint Island Hills");

            groundTm.ClearAllTiles();
            oceanTm.ClearAllTiles();
            hillTm.ClearAllTiles();

            float rX = Mathf.Max(8f, config.islandRadiusX);
            float rY = Mathf.Max(8f, config.islandRadiusY);
            int pad = Mathf.Max(4, config.oceanPadding);

            int minX = origin.x - Mathf.RoundToInt(rX) - pad;
            int maxX = origin.x + Mathf.RoundToInt(rX) + pad;
            int minY = origin.y - Mathf.RoundToInt(rY) - pad;
            int maxY = origin.y + Mathf.RoundToInt(rY) + pad;

            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    Vector3Int cell = new Vector3Int(x, y, 0);
                    float dx = (x - origin.x) / rX;
                    float dy = (y - origin.y) / rY;
                    float radial = Mathf.Sqrt(dx * dx + dy * dy);

                    float coastNoise = (Mathf.PerlinNoise((x + 120f) * 0.11f, (y + 120f) * 0.11f) - 0.5f) * 0.24f;
                    float edgeMetric = radial + coastNoise;

                    bool hasFreshWater = waterTm != null && waterTm.HasTile(cell);

                    if (edgeMetric >= 1.0f && !hasFreshWater)
                    {
                        if (ocean != null) oceanTm.SetTile(cell, ocean);
                        continue;
                    }

                    float distFromSpawn = Vector2.Distance(new Vector2(x, y), origin);
                    float biomeNoise = Mathf.PerlinNoise((x + 310f) * 0.15f, (y + 310f) * 0.15f);
                    float grassNoise = Mathf.PerlinNoise((x + 50f) * 0.28f, (y + 50f) * 0.28f);

                    if (edgeMetric >= 0.87f)
                        groundTm.SetTile(cell, sand);
                    else if (distFromSpawn <= 2.4f)
                        groundTm.SetTile(cell, dirt);
                    else if (edgeMetric >= 0.66f && biomeNoise > 0.52f)
                        groundTm.SetTile(cell, darkRock);
                    else
                        groundTm.SetTile(cell, grassNoise > 0.55f ? grassAlt : grass);
                }
            }

            if (config.paintSampleHills && hill != null)
            {
                PaintHillCluster(hillTm, waterTm, oceanTm, hill, origin + new Vector2Int(-13, 8), 4, 3, origin, config.spawnSafeRadius);
                PaintHillCluster(hillTm, waterTm, oceanTm, hill, origin + new Vector2Int(14, 9), 3, 4, origin, config.spawnSafeRadius);
                PaintHillCluster(hillTm, waterTm, oceanTm, hill, origin + new Vector2Int(11, -11), 4, 3, origin, config.spawnSafeRadius);
            }

            Camera mainCam = Camera.main ?? Object.FindFirstObjectByType<Camera>();
            if (mainCam != null)
            {
                mainCam.backgroundColor = config.cameraOceanBackground;
                EditorUtility.SetDirty(mainCam);
            }

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[IslandTerrain] Đã phủ nền Đảo hoang thành công! Bạn có thể mở Tile Palette (WorldPalette) để chỉnh sửa tự do.");
        }

        // ==================== TẠO TILE & NẠP VÀO WORLDPALETTE ====================

        private static Tile EnsureTileAsset(
            string tilePath, string spritePath, System.Func<string, Sprite> spriteBuilder, Tile.ColliderType colliderType)
        {
            Sprite spr = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (spr == null)
                spr = spriteBuilder(spritePath);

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
            if (!File.Exists(WorldPalettePath) || tilesToAdd == null || tilesToAdd.Length == 0)
                return;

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

                    while (paletteTm.HasTile(new Vector3Int(nextX, 0, 0)))
                        nextX++;

                    paletteTm.SetTile(new Vector3Int(nextX, 0, 0), t);
                    existing.Add(t);
                    nextX++;
                    changed = true;
                }

                if (changed)
                    PrefabUtility.SaveAsPrefabAsset(paletteRoot, WorldPalettePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(paletteRoot);
            }
        }

        // ==================== DỰNG TILEMAP & NỐI DÂY ====================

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
            if (groundTm != null && groundTm.TryGetComponent(out TilemapRenderer gRend))
                sortingLayer = gRend.sortingLayerName;
            else if (waterTm != null && waterTm.TryGetComponent(out TilemapRenderer wRend))
                sortingLayer = wRend.sortingLayerName;
            else if (SortingLayer.IsValid(SortingLayer.NameToID("Ground")))
                sortingLayer = "Ground";

            int blockingLayer = waterTm != null ? waterTm.gameObject.layer : 0;

            groundTm = EnsureWalkableTilemap(grid.transform, "GroundTilemap", sortingLayer, sortingOrder: 0);

            if (waterTm != null && waterTm.TryGetComponent(out TilemapRenderer waterRend))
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
                if (waterTm != null) so.FindProperty("_waterTilemap").objectReferenceValue = waterTm;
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
            else
            {
                go = tm.gameObject;
            }

            TilemapRenderer rend = GetOrAddComponent<TilemapRenderer>(go);
            if (SortingLayer.IsValid(SortingLayer.NameToID(sortingLayer)))
                rend.sortingLayerName = sortingLayer;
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
            else
            {
                go = tm.gameObject;
            }

            go.layer = layer;

            TilemapRenderer rend = GetOrAddComponent<TilemapRenderer>(go);
            if (SortingLayer.IsValid(SortingLayer.NameToID(sortingLayer)))
                rend.sortingLayerName = sortingLayer;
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

        private static void PaintHillCluster(
            Tilemap hillTm, Tilemap waterTm, Tilemap oceanTm, TileBase hillTile,
            Vector2Int center, int radiusX, int radiusY, Vector2Int spawnOrigin, float safeSpawnRadius)
        {
            for (int dx = -radiusX; dx <= radiusX; dx++)
            {
                for (int dy = -radiusY; dy <= radiusY; dy++)
                {
                    float nx = dx / (float)Mathf.Max(1, radiusX);
                    float ny = dy / (float)Mathf.Max(1, radiusY);
                    if (nx * nx + ny * ny > 0.92f) continue;

                    Vector2Int pos = new Vector2Int(center.x + dx, center.y + dy);
                    if (Vector2.Distance(pos, spawnOrigin) < safeSpawnRadius) continue;

                    Vector3Int cell = new Vector3Int(pos.x, pos.y, 0);
                    if (waterTm != null && waterTm.HasTile(cell)) continue;
                    if (oceanTm != null && oceanTm.HasTile(cell)) continue;

                    hillTm.SetTile(cell, hillTile);
                }
            }
        }

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            if (!go.TryGetComponent(out T comp))
                comp = go.AddComponent<T>();
            return comp;
        }

        private static Tilemap FindTilemapByName(Transform parent, string name)
        {
            Transform tr = parent.Find(name);
            return tr != null ? tr.GetComponent<Tilemap>() : null;
        }

        private static TileBase FindTileByExactName(string exactName)
        {
            string[] guids = AssetDatabase.FindAssets("t:TileBase");
            foreach (string g in guids)
            {
                TileBase t = AssetDatabase.LoadAssetAtPath<TileBase>(AssetDatabase.GUIDToAssetPath(g));
                if (t != null && string.Equals(t.name, exactName, System.StringComparison.OrdinalIgnoreCase))
                    return t;
            }
            return null;
        }

        // ==================== SINH SPRITE MẪU (CHỈ TẠO NẾU CHƯA CÓ) ====================

        private static Sprite CreateHillSprite(string path)
        {
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color baseRock = new Color(0.42f, 0.44f, 0.40f, 1f);
            Color cliffDark = new Color(0.28f, 0.30f, 0.28f, 1f);
            Color topMoss = new Color(0.34f, 0.54f, 0.24f, 1f);
            Color topHighlight = new Color(0.44f, 0.64f, 0.32f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    if (y < 14) tex.SetPixel(x, y, (x % 8 < 4) ? cliffDark : baseRock);
                    else if (y < 24) tex.SetPixel(x, y, baseRock);
                    else if (y > 56 || x < 3 || x >= s - 3) tex.SetPixel(x, y, topHighlight);
                    else tex.SetPixel(x, y, ((x + y) % 13 == 0) ? topHighlight : topMoss);
                }
            }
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
            {
                for (int x = 0; x < s; x++)
                {
                    bool wave1 = (y == 18 || y == 19) && (x >= 10 && x <= 26);
                    bool wave2 = (y == 44 || y == 45) && (x >= 34 && x <= 52);
                    if (wave1 || wave2) tex.SetPixel(x, y, foam);
                    else tex.SetPixel(x, y, ((x / 32 + y / 32) % 2 == 0) ? deepSea : midSea);
                }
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
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
                AssetDatabase.Refresh();
            }
        }
    }
}