using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click thiết lập Địa hình Đảo hoang trên 02_Gameplay:
    /// 1) Sinh bộ Tile mẫu (HillTile, OceanTile, SandBeachTile, DarkRockTile, DirtPathTile)
    ///    tại Assets/_Project/Art/Tiles/, tạo HillTilemap + OceanTilemap có Collider chuẩn và nối dây GridSystem.
    /// 2) (Tùy chọn) Vẽ nhanh khung Đảo hoang mẫu: Biển bao kín 4 phía + Bãi cát ven bờ + 3 cụm Đồi tự nhiên,
    ///    bảo toàn nguyên vẹn Hồ nước ngọt (WaterTilemap) và vùng Spawn Player.
    /// </summary>
    public static class IslandTerrainBuilderEditor
    {
        private const string TileArtFolder = "Assets/_Project/Art/Tiles";
        private const string GameplayScenePath = "Assets/_Project/Scenes/02_Gameplay.unity";

        private const string HillTilePath = TileArtFolder + "/HillTile.asset";
        private const string OceanTilePath = TileArtFolder + "/OceanTile.asset";
        private const string SandTilePath = TileArtFolder + "/SandBeachTile.asset";
        private const string DarkRockTilePath = TileArtFolder + "/DarkRockGroundTile.asset";
        private const string DirtPathTilePath = TileArtFolder + "/DirtPathTile.asset";

        [MenuItem("SurvivalGame/Island Terrain Setup/1. Tạo HillTilemap, OceanTilemap, Bộ Tile Đảo & Nối GridSystem")]
        public static void SetupIslandTilemaps()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolder(TileArtFolder);

            // 1. Tạo trọn bộ 5 Tile địa hình (Sprite 64x64 PPU=64 -> vừa khít lưới 1x1)
            UpsertTile(HillTilePath, CreateHillSprite(TileArtFolder + "/Spr_Tile_Hill.png"), Tile.ColliderType.Grid);
            UpsertTile(OceanTilePath, CreateOceanSprite(TileArtFolder + "/Spr_Tile_Ocean.png"), Tile.ColliderType.Grid);
            UpsertTile(SandTilePath, CreateSandSprite(TileArtFolder + "/Spr_Tile_SandBeach.png"), Tile.ColliderType.None);
            UpsertTile(DarkRockTilePath, CreateDarkRockSprite(TileArtFolder + "/Spr_Tile_DarkRock.png"), Tile.ColliderType.None);
            UpsertTile(DirtPathTilePath, CreateDirtPathSprite(TileArtFolder + "/Spr_Tile_DirtPath.png"), Tile.ColliderType.None);

            // 2. Mở 02_Gameplay và dựng HillTilemap + OceanTilemap trong cùng Grid với WaterTilemap
            if (!File.Exists(GameplayScenePath))
            {
                Debug.LogWarning($"[IslandTerrain] Không tìm thấy {GameplayScenePath}!");
                return;
            }

            string prevScene = SceneManager.GetActiveScene().path;
            Scene gameplay = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            GridSystem gridSystem = Object.FindFirstObjectByType<GridSystem>();
            Grid grid = Object.FindFirstObjectByType<Grid>();
            if (grid == null)
            {
                GameObject gridGo = new GameObject("Grid");
                grid = gridGo.AddComponent<Grid>();
                Undo.RegisterCreatedObjectUndo(gridGo, "Create Grid");
            }

            Tilemap waterTm = FindTilemapByName(grid.transform, "WaterTilemap");
            Tilemap groundTm = FindTilemapByName(grid.transform, "GroundTilemap");

            int blockingLayer = waterTm != null ? waterTm.gameObject.layer : 0;
            string sortingLayer = "Default";
            int baseOrder = 1;
            if (waterTm != null && waterTm.TryGetComponent(out TilemapRenderer waterRend))
            {
                sortingLayer = waterRend.sortingLayerName;
                baseOrder = waterRend.sortingOrder;
            }
            else if (groundTm != null && groundTm.TryGetComponent(out TilemapRenderer groundRend))
            {
                sortingLayer = groundRend.sortingLayerName;
                baseOrder = groundRend.sortingOrder + 1;
            }

            Tilemap oceanTm = EnsureBlockingTilemap(grid.transform, "OceanTilemap", blockingLayer, sortingLayer, baseOrder);
            Tilemap hillTm = EnsureBlockingTilemap(grid.transform, "HillTilemap", blockingLayer, sortingLayer, baseOrder + 1);

            // 3. Tự nối dây vào GridSystem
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

            EditorSceneManager.SaveScene(gameplay, GameplayScenePath);

            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene) && prevScene != GameplayScenePath)
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[IslandTerrain] Hoàn tất! Đã tạo bộ 5 Tile (Hill, Ocean, Sand, DarkRock, DirtPath), dựng HillTilemap + OceanTilemap và nối dây GridSystem!");
        }

        [MenuItem("SurvivalGame/Island Terrain Setup/2. Vẽ nhanh Khung Đảo hoang mẫu (Biển bao bọc + Bãi cát + Cụm Đồi)")]
        public static void PaintSampleIslandLayout()
        {
            if (SceneManager.GetActiveScene().path != GameplayScenePath)
            {
                Debug.LogWarning("[IslandTerrain] Hãy mở Scene 02_Gameplay.unity trước khi vẽ khung Đảo mẫu!");
                return;
            }

            Grid grid = Object.FindFirstObjectByType<Grid>();
            if (grid == null)
            {
                Debug.LogWarning("[IslandTerrain] Không tìm thấy Grid trong Scene! Hãy chạy bước 1 trước.");
                return;
            }

            Tilemap groundTm = FindTilemapByName(grid.transform, "GroundTilemap");
            Tilemap waterTm = FindTilemapByName(grid.transform, "WaterTilemap");
            Tilemap oceanTm = FindTilemapByName(grid.transform, "OceanTilemap");
            Tilemap hillTm = FindTilemapByName(grid.transform, "HillTilemap");

            Tile oceanTile = AssetDatabase.LoadAssetAtPath<Tile>(OceanTilePath);
            Tile hillTile = AssetDatabase.LoadAssetAtPath<Tile>(HillTilePath);
            Tile sandTile = AssetDatabase.LoadAssetAtPath<Tile>(SandTilePath);
            Tile darkRockTile = AssetDatabase.LoadAssetAtPath<Tile>(DarkRockTilePath);

            if (oceanTm == null || hillTm == null || oceanTile == null || hillTile == null)
            {
                Debug.LogWarning("[IslandTerrain] Thiếu Tilemap hoặc Tile! Hãy chạy bước 1 trước.");
                return;
            }

            TileBase defaultGrassTile = FindFirstExistingTile(groundTm);

            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            Vector2 center = player != null ? (Vector2)player.transform.position : Vector2.zero;
            Vector2Int origin = new Vector2Int(Mathf.FloorToInt(center.x), Mathf.FloorToInt(center.y));

            Undo.RegisterCompleteObjectUndo(oceanTm, "Paint Sample Island Ocean");
            Undo.RegisterCompleteObjectUndo(hillTm, "Paint Sample Island Hills");
            if (groundTm != null) Undo.RegisterCompleteObjectUndo(groundTm, "Paint Sample Island Ground");

            oceanTm.ClearAllTiles();
            hillTm.ClearAllTiles();

            const float islandRadiusX = 28f;
            const float islandRadiusY = 22f;
            const int seaPadding = 14;

            int minX = origin.x - Mathf.RoundToInt(islandRadiusX) - seaPadding;
            int maxX = origin.x + Mathf.RoundToInt(islandRadiusX) + seaPadding;
            int minY = origin.y - Mathf.RoundToInt(islandRadiusY) - seaPadding;
            int maxY = origin.y + Mathf.RoundToInt(islandRadiusY) + seaPadding;

            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    Vector3Int cell = new Vector3Int(x, y, 0);
                    float dx = (x - origin.x) / islandRadiusX;
                    float dy = (y - origin.y) / islandRadiusY;
                    float radial = Mathf.Sqrt(dx * dx + dy * dy);

                    float coastNoise = (Mathf.PerlinNoise((x + 100f) * 0.11f, (y + 100f) * 0.11f) - 0.5f) * 0.24f;
                    float edgeMetric = radial + coastNoise;

                    bool hasFreshWater = waterTm != null && waterTm.HasTile(cell);

                    if (edgeMetric >= 1.0f && !hasFreshWater)
                    {
                        oceanTm.SetTile(cell, oceanTile);
                    }
                    else if (groundTm != null)
                    {
                        if (edgeMetric >= 0.87f && sandTile != null)
                        {
                            groundTm.SetTile(cell, sandTile);
                        }
                        else if (edgeMetric >= 0.68f && darkRockTile != null &&
                                 Mathf.PerlinNoise((x + 300f) * 0.14f, (y + 300f) * 0.14f) > 0.52f)
                        {
                            groundTm.SetTile(cell, darkRockTile);
                        }
                        else if (!groundTm.HasTile(cell) && defaultGrassTile != null)
                        {
                            groundTm.SetTile(cell, defaultGrassTile);
                        }
                    }
                }
            }

            PaintHillCluster(hillTm, waterTm, oceanTm, hillTile, origin + new Vector2Int(-13, 8), radiusX: 4, radiusY: 3, origin, safeSpawnRadius: 7f);
            PaintHillCluster(hillTm, waterTm, oceanTm, hillTile, origin + new Vector2Int(14, 9), radiusX: 3, radiusY: 4, origin, safeSpawnRadius: 7f);
            PaintHillCluster(hillTm, waterTm, oceanTm, hillTile, origin + new Vector2Int(11, -11), radiusX: 4, radiusY: 3, origin, safeSpawnRadius: 7f);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[IslandTerrain] Đã vẽ xong khung Đảo hoang mẫu (Biển bao bọc + Bãi cát + 3 cụm Đồi). Bạn có thể chỉnh sửa thêm tùy ý bằng Tile Palette!");
        }

        // ==================== TIỆN ÍCH DỰNG TILEMAP & VẼ ĐỒI ====================

        private static void PaintHillCluster(
            Tilemap hillTm, Tilemap waterTm, Tilemap oceanTm, Tile hillTile,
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

            // Dùng TryGetComponent tránh lỗi fake-null của toán tử ?? trên Component Unity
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
            if (!go.TryGetComponent(out T comp))
                comp = go.AddComponent<T>();
            return comp;
        }

        private static Tilemap FindTilemapByName(Transform parent, string name)
        {
            Transform tr = parent.Find(name);
            return tr != null ? tr.GetComponent<Tilemap>() : null;
        }

        private static TileBase FindFirstExistingTile(Tilemap tm)
        {
            if (tm == null) return null;
            BoundsInt b = tm.cellBounds;
            foreach (Vector3Int p in b.allPositionsWithin)
            {
                TileBase t = tm.GetTile(p);
                if (t != null) return t;
            }
            return null;
        }

        // ==================== SINH SPRITE & TILE 64x64 ====================

        private static Tile UpsertTile(string tilePath, Sprite sprite, Tile.ColliderType colliderType)
        {
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, tilePath);
            }

            tile.sprite = sprite;
            tile.color = Color.white;
            tile.colliderType = colliderType;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static Sprite CreateHillSprite(string path)
        {
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color baseRock = new Color(0.42f, 0.44f, 0.40f, 1f);
            Color cliffDark = new Color(0.28f, 0.30f, 0.28f, 1f);
            Color topMoss = new Color(0.36f, 0.56f, 0.26f, 1f);
            Color topHighlight = new Color(0.46f, 0.66f, 0.34f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    if (y < 14) tex.SetPixel(x, y, (x % 8 < 4) ? cliffDark : baseRock);
                    else if (y < 24) tex.SetPixel(x, y, baseRock);
                    else if (y > 54 || x < 4 || x >= s - 4) tex.SetPixel(x, y, topHighlight);
                    else tex.SetPixel(x, y, ((x + y) % 11 == 0) ? topHighlight : topMoss);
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
            Color midSea = new Color(0.11f, 0.38f, 0.66f, 1f);
            Color foam = new Color(0.42f, 0.72f, 0.92f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    bool wave1 = (y == 18 || y == 19) && (x >= 10 && x <= 26);
                    bool wave2 = (y == 44 || y == 45) && (x >= 34 && x <= 52);
                    if (wave1 || wave2) tex.SetPixel(x, y, foam);
                    else tex.SetPixel(x, y, ((x / 16 + y / 16) % 2 == 0) ? deepSea : midSea);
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
                    tex.SetPixel(x, y, ((x * 7 + y * 13) % 19 == 0) ? grain : sand);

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
                    tex.SetPixel(x, y, ((x * 11 + y * 17) % 13 == 0) ? speckle : ground);

            tex.Apply();
            return SaveTileSprite(tex, path);
        }

        private static Sprite CreateDirtPathSprite(string path)
        {
            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color dirt = new Color(0.68f, 0.52f, 0.34f, 1f);
            Color pebble = new Color(0.56f, 0.42f, 0.26f, 1f);

            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, ((x * 5 + y * 9) % 17 == 0) ? pebble : dirt);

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