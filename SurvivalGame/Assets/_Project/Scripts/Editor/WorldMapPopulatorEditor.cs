using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click cho Bước 12.3c:
    /// Rải trọn bộ 13 loại Mỏ tài nguyên (gọn ô lưới 1x1 tâm x.5, y.5) & 6 loài Động vật hoang dã
    /// lên hòn đảo 12x trong 02_Gameplay.unity, tránh tuyệt đối Nước, Đồi, Biển, Công trình & vùng Spawn.
    /// Giữ nguyên liên kết Prefab để Bước 13 đổi Art cập nhật đồng loạt.
    /// </summary>
    public static class WorldMapPopulatorEditor
    {
        private const string ConfigFolder = "Assets/_Project/ScriptableObjects/Config";
        private const string PopConfigPath = ConfigFolder + "/WorldMapPopulationConfig_Default.asset";
        private const string TerrainConfigPath = ConfigFolder + "/IslandTerrainConfig_Default.asset";
        private const string PrefabsWorld = "Assets/_Project/Prefabs/World";
        private const string PrefabsAnimals = "Assets/_Project/Prefabs/Animals";
        private const string GameplayScenePath = "Assets/_Project/Scenes/02_Gameplay.unity";

        private const string ResourcesRootName = "WorldResources";
        private const string AnimalsRootName = "WorldAnimals";

        [MenuItem("SurvivalGame/Step 12.3c Setup/1. Tạo WorldMapPopulationConfigSO (13 Tài nguyên + 6 Động vật cho Đảo 12x)")]
        public static void CreateOrResetPopulationConfig()
        {
            if (!Directory.Exists(ConfigFolder))
            {
                Directory.CreateDirectory(ConfigFolder);
                AssetDatabase.Refresh();
            }

            WorldMapPopulationConfigSO cfg = AssetDatabase.LoadAssetAtPath<WorldMapPopulationConfigSO>(PopConfigPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<WorldMapPopulationConfigSO>();
                AssetDatabase.CreateAsset(cfg, PopConfigPath);
            }

            cfg.randomSeed = 2026;
            cfg.safeSpawnRadius = 6f;
            cfg.minAnimalSpacing = 5f;
            cfg.guaranteeStarterClusterNearSpawn = true;

            // Tổng ~635 Mỏ tài nguyên trải đều 3 vòng sinh thái trên đảo 12x (~23.160 ô)
            cfg.resourceRules = new List<ResourceSpawnRule>
            {
                // Vòng gần -> toàn đảo: Tài nguyên cơ bản sinh tồn
                MakeResRule("Cây Gỗ",          "Resource_Tree",        180, 0.08f, 0.86f, 2, BiomePreference.Any),
                MakeResRule("Mỏ Đá",           "Resource_Stone",        75, 0.09f, 0.88f, 3, BiomePreference.Any),
                MakeResRule("Mỏ Than",         "Resource_Coal",         55, 0.10f, 0.82f, 3, BiomePreference.Any),
                MakeResRule("Bụi Cỏ",          "Resource_Grass",        70, 0.08f, 0.80f, 2, BiomePreference.Any),
                MakeResRule("Hoa trắng",       "Resource_WhiteFlower",  45, 0.08f, 0.78f, 3, BiomePreference.Any),

                // Vòng trung & Ven biển/Hồ: Cát, Sắt, Bạc
                MakeResRule("Bãi Cát",         "Resource_Sand",         55, 0.14f, 0.96f, 3, BiomePreference.PreferSand),
                MakeResRule("Mỏ Quặng Sắt",    "Resource_IronOre",      55, 0.22f, 0.85f, 3, BiomePreference.Any),
                MakeResRule("Mỏ Quặng Bạc",    "Resource_SilverOre",    36, 0.40f, 0.88f, 4, BiomePreference.PreferDarkRock),

                // Vòng xa (Đất đá sẫm): Vàng, Kim Cương, 3 Đá Ma Pháp
                MakeResRule("Mỏ Quặng Vàng",   "Resource_GoldOre",      24, 0.56f, 0.90f, 5, BiomePreference.PreferDarkRock),
                MakeResRule("Mỏ Kim Cương",    "Resource_DiamondOre",   16, 0.66f, 0.92f, 6, BiomePreference.PreferDarkRock),
                MakeResRule("Đá Ma Pháp Xanh", "Resource_MagicBlue",     8, 0.68f, 0.92f, 8, BiomePreference.PreferDarkRock),
                MakeResRule("Đá Ma Pháp Đỏ",   "Resource_MagicRed",      8, 0.68f, 0.92f, 8, BiomePreference.PreferDarkRock),
                MakeResRule("Đá Ma Pháp Vàng", "Resource_MagicYellow",   8, 0.68f, 0.92f, 8, BiomePreference.PreferDarkRock)
            };

            // Tổng 70 Động vật hoang dã phân tầng tính cách: Hiền (gần) -> Trung lập (trung) -> Hung dữ (xa)
            cfg.animalRules = new List<AnimalSpawnRule>
            {
                MakeAnimalRule("Gà rừng (Hiền lành)",      "Animal_Chicken", 14, 0.10f, 0.50f),
                MakeAnimalRule("Thỏ trắng (Hiền lành)",    "Animal_Rabbit",  14, 0.10f, 0.55f),
                MakeAnimalRule("Hươu (Trung lập)",         "Animal_Deer",    12, 0.26f, 0.72f),
                MakeAnimalRule("Lợn rừng (Trung lập)",     "Animal_Boar",    12, 0.30f, 0.76f),
                MakeAnimalRule("Sói hoang (Hung dữ)",      "Animal_Wolf",    10, 0.54f, 0.90f),
                MakeAnimalRule("Gấu nâu (Hung dữ)",        "Animal_Bear",     8, 0.62f, 0.92f)
            };

            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = cfg;
            EditorGUIUtility.PingObject(cfg);
            Debug.Log("[Step 12.3c] Đã tạo WorldMapPopulationConfig_Default.asset (635 Mỏ tài nguyên + 70 Động vật)!");
        }

        [MenuItem("SurvivalGame/Step 12.3c Setup/2. Rải Tài nguyên (1x1) & 6 Động vật lên Đảo 02_Gameplay")]
        public static void PopulateIslandWorld()
        {
            if (SceneManager.GetActiveScene().path != GameplayScenePath)
            {
                Debug.LogWarning("[Step 12.3c] Hãy mở Scene 02_Gameplay.unity trước khi rải tài nguyên!");
                return;
            }

            WorldMapPopulationConfigSO popCfg = AssetDatabase.LoadAssetAtPath<WorldMapPopulationConfigSO>(PopConfigPath);
            if (popCfg == null)
            {
                CreateOrResetPopulationConfig();
                popCfg = AssetDatabase.LoadAssetAtPath<WorldMapPopulationConfigSO>(PopConfigPath);
            }

            IslandTerrainConfigSO terrainCfg = AssetDatabase.LoadAssetAtPath<IslandTerrainConfigSO>(TerrainConfigPath);
            GridSystem gridSystem = Object.FindFirstObjectByType<GridSystem>();
            Grid grid = Object.FindFirstObjectByType<Grid>();
            if (gridSystem == null || grid == null)
            {
                Debug.LogWarning("[Step 12.3c] Không tìm thấy GridSystem hoặc Grid trong 02_Gameplay!");
                return;
            }

            Tilemap groundTm = FindTilemap(grid.transform, "GroundTilemap");
            Tilemap waterTm = FindTilemap(grid.transform, "WaterTilemap");
            Tilemap hillTm = FindTilemap(grid.transform, "HillTilemap");
            Tilemap oceanTm = FindTilemap(grid.transform, "OceanTilemap");
            if (groundTm == null)
            {
                Debug.LogWarning("[Step 12.3c] GroundTilemap đang trống! Hãy chạy bước mở rộng Đảo 12x trước.");
                return;
            }

            PlayerController player = Object.FindFirstObjectByType<PlayerController>();
            Vector2 spawnPos = player != null ? (Vector2)player.transform.position : Vector2.zero;
            Vector2Int origin = gridSystem.WorldToCell(spawnPos);

            float rX = terrainCfg != null ? Mathf.Max(12f, terrainCfg.islandRadiusX) : 97f;
            float rY = terrainCfg != null ? Mathf.Max(12f, terrainCfg.islandRadiusY) : 76f;
            TileBase sandTile = terrainCfg != null ? terrainCfg.sandBeachTile : null;
            TileBase darkRockTile = terrainCfg != null ? terrainCfg.darkRockTile : null;

            // Dọn các đối tượng rải cũ & gom danh sách ô đã có công trình
            ClearPopulatedObjectsInternal();
            HashSet<Vector2Int> usedCells = CollectExistingBuildingCells(gridSystem);

            GameObject resRoot = new GameObject(ResourcesRootName);
            GameObject aniRoot = new GameObject(AnimalsRootName);
            Undo.RegisterCreatedObjectUndo(resRoot, "Create WorldResources");
            Undo.RegisterCreatedObjectUndo(aniRoot, "Create WorldAnimals");

            // Quét toàn bộ ô đất liền hợp lệ trên GroundTilemap (bỏ qua Nước, Đồi, Biển, vùng Spawn & Công trình)
            List<Vector2Int> validLandCells = new List<Vector2Int>(24000);
            BoundsInt bounds = groundTm.cellBounds;
            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                {
                    Vector3Int c3 = new Vector3Int(x, y, 0);
                    if (!groundTm.HasTile(c3)) continue;
                    if (waterTm != null && waterTm.HasTile(c3)) continue;
                    if (hillTm != null && hillTm.HasTile(c3)) continue;
                    if (oceanTm != null && oceanTm.HasTile(c3)) continue;

                    Vector2Int c2 = new Vector2Int(x, y);
                    if (usedCells.Contains(c2)) continue;

                    Vector3 worldCenter = gridSystem.CellToWorldCenter(c2);
                    if (Vector2.Distance(worldCenter, spawnPos) < popCfg.safeSpawnRadius) continue;

                    validLandCells.Add(c2);
                }
            }

            if (validLandCells.Count == 0)
            {
                Debug.LogWarning("[Step 12.3c] Không tìm thấy ô đất trống nào trên GroundTilemap! Hãy chạy bước phủ nền Đảo 12x trước.");
                return;
            }

            System.Random rng = new System.Random(popCfg.randomSeed);
            int totalResourcesSpawned = 0;
            int totalAnimalsSpawned = 0;

            // 1. Cụm tài nguyên khởi đầu gần Spawn (bán kính 7..15m) để Ngày 1 chơi mượt ngay lập tức
            if (popCfg.guaranteeStarterClusterNearSpawn)
            {
                totalResourcesSpawned += SpawnStarterCluster(
                    resRoot.transform, gridSystem, validLandCells, usedCells, spawnPos, rng);
            }

            // 2. Rải trọn bộ 13 loại Mỏ tài nguyên theo luật 3 vòng sinh thái
            for (int i = 0; i < popCfg.resourceRules.Count; i++)
            {
                ResourceSpawnRule rule = popCfg.resourceRules[i];
                if (rule == null || rule.prefab == null || rule.targetCount <= 0) continue;

                totalResourcesSpawned += SpawnResourcesByRule(
                    rule, resRoot.transform, gridSystem, groundTm,
                    validLandCells, usedCells, origin, rX, rY, sandTile, darkRockTile, rng);
            }

            // 3. Rải trọn bộ 6 loài Động vật hoang dã
            List<Vector2> animalPositions = new List<Vector2>();
            for (int i = 0; i < popCfg.animalRules.Count; i++)
            {
                AnimalSpawnRule rule = popCfg.animalRules[i];
                if (rule == null || rule.prefab == null || rule.targetCount <= 0) continue;

                totalAnimalsSpawned += SpawnAnimalsByRule(
                    rule, aniRoot.transform, gridSystem, validLandCells, usedCells,
                    animalPositions, origin, rX, rY, popCfg.minAnimalSpacing, rng);
            }

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log($"[Step 12.3c] Hoàn tất rải Bản đồ thực chiến! Đã đặt {totalResourcesSpawned} Mỏ tài nguyên (chuẩn lưới 1x1) & {totalAnimalsSpawned} Động vật hoang dã trên {validLandCells.Count:N0} ô đất liền. Nhớ bấm Ctrl+S!");
        }

        [MenuItem("SurvivalGame/Step 12.3c Setup/3. Dọn sạch Tài nguyên & Động vật đã rải")]
        public static void ClearPopulatedObjects()
        {
            ClearPopulatedObjectsInternal();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[Step 12.3c] Đã dọn sạch WorldResources và WorldAnimals.");
        }

        // ==================== THUẬT TOÁN RẢI TÀI NGUYÊN & ĐỘNG VẬT ====================

        private static int SpawnStarterCluster(
            Transform parent, GridSystem gridSystem, List<Vector2Int> validCells,
            HashSet<Vector2Int> usedCells, Vector2 spawnPos, System.Random rng)
        {
            // Gom ứng viên ngay quanh điểm xuất phát (7m -> 15m)
            List<Vector2Int> nearCells = new List<Vector2Int>();
            for (int i = 0; i < validCells.Count; i++)
            {
                float d = Vector2.Distance(gridSystem.CellToWorldCenter(validCells[i]), spawnPos);
                if (d >= 7f && d <= 15f) nearCells.Add(validCells[i]);
            }

            Shuffle(nearCells, rng);

            (string prefabName, int count)[] starterPack =
            {
                ("Resource_Tree", 6),
                ("Resource_Stone", 4),
                ("Resource_Coal", 3),
                ("Resource_Grass", 4),
                ("Resource_WhiteFlower", 3)
            };

            int spawned = 0;
            int cursor = 0;

            foreach (var entry in starterPack)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsWorld}/{entry.prefabName}.prefab");
                if (prefab == null) continue;

                int placedForType = 0;
                while (placedForType < entry.count && cursor < nearCells.Count)
                {
                    Vector2Int cell = nearCells[cursor++];
                    if (HasNeighborWithin(cell, usedCells, spacing: 2)) continue;

                    InstantiateAtGridCell(prefab, cell, gridSystem, parent);
                    usedCells.Add(cell);
                    placedForType++;
                    spawned++;
                }
            }

            return spawned;
        }

        private static int SpawnResourcesByRule(
            ResourceSpawnRule rule, Transform parent, GridSystem gridSystem, Tilemap groundTm,
            List<Vector2Int> allLandCells, HashSet<Vector2Int> usedCells,
            Vector2Int origin, float rX, float rY, TileBase sandTile, TileBase darkRockTile, System.Random rng)
        {
            List<Vector2Int> preferred = new List<Vector2Int>();
            List<Vector2Int> fallback = new List<Vector2Int>();

            for (int i = 0; i < allLandCells.Count; i++)
            {
                Vector2Int c = allLandCells[i];
                if (usedCells.Contains(c)) continue;

                float normDist = ComputeNormalizedDist(c, origin, rX, rY);
                if (normDist < rule.minNormalizedRadius || normDist > rule.maxNormalizedRadius) continue;

                if (rule.biomePreference == BiomePreference.Any)
                {
                    preferred.Add(c);
                }
                else
                {
                    TileBase tile = groundTm.GetTile(new Vector3Int(c.x, c.y, 0));
                    bool match = (rule.biomePreference == BiomePreference.PreferSand && sandTile != null && tile == sandTile)
                              || (rule.biomePreference == BiomePreference.PreferDarkRock && darkRockTile != null && tile == darkRockTile);
                    if (match) preferred.Add(c);
                    else fallback.Add(c);
                }
            }

            Shuffle(preferred, rng);
            Shuffle(fallback, rng);

            int placed = 0;
            placed += TryPlaceFromPool(rule.prefab, rule.targetCount - placed, rule.minCellSpacing, preferred, usedCells, gridSystem, parent);
            if (placed < rule.targetCount)
                placed += TryPlaceFromPool(rule.prefab, rule.targetCount - placed, rule.minCellSpacing, fallback, usedCells, gridSystem, parent);

            return placed;
        }

        private static int TryPlaceFromPool(
            GameObject prefab, int needed, int spacing, List<Vector2Int> candidates,
            HashSet<Vector2Int> usedCells, GridSystem gridSystem, Transform parent)
        {
            int placed = 0;
            for (int i = 0; i < candidates.Count && placed < needed; i++)
            {
                Vector2Int cell = candidates[i];
                if (usedCells.Contains(cell)) continue;
                if (HasNeighborWithin(cell, usedCells, spacing)) continue;

                InstantiateAtGridCell(prefab, cell, gridSystem, parent);
                usedCells.Add(cell);
                placed++;
            }
            return placed;
        }

        private static int SpawnAnimalsByRule(
            AnimalSpawnRule rule, Transform parent, GridSystem gridSystem,
            List<Vector2Int> allLandCells, HashSet<Vector2Int> usedCells, List<Vector2> animalPositions,
            Vector2Int origin, float rX, float rY, float minAnimalSpacing, System.Random rng)
        {
            List<Vector2Int> candidates = new List<Vector2Int>();
            for (int i = 0; i < allLandCells.Count; i++)
            {
                Vector2Int c = allLandCells[i];
                if (usedCells.Contains(c)) continue;

                float normDist = ComputeNormalizedDist(c, origin, rX, rY);
                if (normDist >= rule.minNormalizedRadius && normDist <= rule.maxNormalizedRadius)
                    candidates.Add(c);
            }

            Shuffle(candidates, rng);
            float minSqr = minAnimalSpacing * minAnimalSpacing;
            int placed = 0;

            for (int i = 0; i < candidates.Count && placed < rule.targetCount; i++)
            {
                Vector2 pos = gridSystem.CellToWorldCenter(candidates[i]);
                bool tooClose = false;
                for (int j = 0; j < animalPositions.Count; j++)
                {
                    if ((animalPositions[j] - pos).sqrMagnitude < minSqr)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;

                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(rule.prefab, parent);
                inst.transform.position = new Vector3(pos.x, pos.y, 0f);
                animalPositions.Add(pos);
                placed++;
            }

            return placed;
        }

        // ==================== TIỆN ÍCH ====================

        private static void InstantiateAtGridCell(GameObject prefab, Vector2Int cell, GridSystem gridSystem, Transform parent)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.position = gridSystem.CellToWorldCenter(cell);
        }

        private static bool HasNeighborWithin(Vector2Int cell, HashSet<Vector2Int> used, int spacing)
        {
            int r = Mathf.Max(1, spacing - 1);
            for (int dx = -r; dx <= r; dx++)
                for (int dy = -r; dy <= r; dy++)
                    if (used.Contains(new Vector2Int(cell.x + dx, cell.y + dy)))
                        return true;
            return false;
        }

        private static float ComputeNormalizedDist(Vector2Int cell, Vector2Int origin, float rX, float rY)
        {
            float dx = (cell.x - origin.x) / rX;
            float dy = (cell.y - origin.y) / rY;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static HashSet<Vector2Int> CollectExistingBuildingCells(GridSystem gridSystem)
        {
            HashSet<Vector2Int> cells = new HashSet<Vector2Int>();
            BaseBuilding[] buildings = Object.FindObjectsByType<BaseBuilding>(FindObjectsSortMode.None);
            for (int i = 0; i < buildings.Length; i++)
            {
                if (buildings[i] == null) continue;
                cells.Add(gridSystem.WorldToCell(buildings[i].transform.position));
            }
            return cells;
        }

        private static void ClearPopulatedObjectsInternal()
        {
            GameObject oldRes = GameObject.Find(ResourcesRootName);
            if (oldRes != null) Undo.DestroyObjectImmediate(oldRes);

            GameObject oldAni = GameObject.Find(AnimalsRootName);
            if (oldAni != null) Undo.DestroyObjectImmediate(oldAni);
        }

        private static Tilemap FindTilemap(Transform parent, string name)
        {
            Transform tr = parent.Find(name);
            return tr != null ? tr.GetComponent<Tilemap>() : null;
        }

        private static ResourceSpawnRule MakeResRule(string label, string prefabName, int count, float minR, float maxR, int spacing, BiomePreference biome)
        {
            return new ResourceSpawnRule
            {
                label = label,
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsWorld}/{prefabName}.prefab"),
                targetCount = count,
                minNormalizedRadius = minR,
                maxNormalizedRadius = maxR,
                minCellSpacing = spacing,
                biomePreference = biome
            };
        }

        private static AnimalSpawnRule MakeAnimalRule(string label, string prefabName, int count, float minR, float maxR)
        {
            return new AnimalSpawnRule
            {
                label = label,
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsAnimals}/{prefabName}.prefab"),
                targetCount = count,
                minNormalizedRadius = minR,
                maxNormalizedRadius = maxR
            };
        }

        private static void Shuffle<T>(List<T> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}