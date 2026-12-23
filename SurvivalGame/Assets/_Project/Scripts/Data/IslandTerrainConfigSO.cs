using UnityEngine;
using UnityEngine.Tilemaps;

namespace SurvivalGame.Data
{
    /// <summary>
    /// Hồ sơ cấu hình bộ Tile và thông số Đảo hoang (Zero-Hardcode).
    /// Mặc định kích thước 97x76 (~23.160 ô đất liền = gấp 12 lần bản đồ 28x22 ban đầu).
    /// </summary>
    [CreateAssetMenu(fileName = "IslandTerrainConfig_Default", menuName = "SurvivalGame/Data/Island Terrain Config")]
    public class IslandTerrainConfigSO : ScriptableObject
    {
        [Header("Bộ Tile của bạn (Assets/_Project/Art/Tilemaps)")]
        public TileBase grassTile;
        public TileBase grassAltTile;
        public TileBase sandBeachTile;
        public TileBase darkRockTile;
        public TileBase dirtPathTile;
        public TileBase waterTile;
        public TileBase dryWaterTile; // Tile đáy hồ khi nước tại ô đó đã cạn
        public TileBase hillTile;
        public TileBase oceanTile;

        [Header("Kích thước Đảo hoang (Đơn vị: ô lưới 1x1)")]
        [Min(8f)] public float islandRadiusX = 97f;
        [Min(8f)] public float islandRadiusY = 76f;
        [Min(8)] public int oceanPadding = 16;
        [Min(4f)] public float spawnSafeRadius = 7f;
        public Color cameraOceanBackground = new Color(0.08f, 0.30f, 0.56f, 1f);

        [Header("Địa hình nội địa (Hồ nước ngọt & Cụm Đồi)")]
        public int terrainSeed = 2026;
        public bool paintInlandLakes = true;
        [Range(1, 12)] public int inlandLakeCount = 6;
        public bool paintSampleHills = true;
        [Range(1, 24)] public int hillClusterCount = 14;
    }
}