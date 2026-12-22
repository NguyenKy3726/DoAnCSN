using UnityEngine;
using UnityEngine.Tilemaps;

namespace SurvivalGame.Data
{
    /// <summary>
    /// Hồ sơ cấu hình bộ Tile (Tile / RuleTile / AnimatedTile) và kích thước Đảo hoang.
    /// Mọi Tile do người dùng tự quản lý trong Project & Tile Palette; Editor Tool chỉ đọc từ SO này để phủ nền.
    /// </summary>
    [CreateAssetMenu(fileName = "IslandTerrainConfig_Default", menuName = "SurvivalGame/Data/Island Terrain Config")]
    public class IslandTerrainConfigSO : ScriptableObject
    {
        [Header("Bộ Tile của bạn (Kéo Tile / RuleTile / AnimatedTile vào đây)")]
        [Tooltip("Tile nền cỏ chính (VD: GrassTile bạn đã tạo trong WorldPalette)")]
        public TileBase grassTile;

        [Tooltip("Tùy chọn: Tile cỏ sắc độ phụ (để trống sẽ tự dùng Grass Tile)")]
        public TileBase grassAltTile;

        [Tooltip("Tùy chọn: Tile cát vàng ven biển (để trống sẽ tự dùng Grass Tile)")]
        public TileBase sandBeachTile;

        [Tooltip("Tùy chọn: Tile đất đá vùng xa (để trống sẽ tự dùng Grass Tile)")]
        public TileBase darkRockTile;

        [Tooltip("Tùy chọn: Tile đất/đường mòn quanh Spawn (để trống sẽ tự dùng Grass Tile)")]
        public TileBase dirtPathTile;

        [Tooltip("Tile Đồi / Vách đá (vẽ lên HillTilemap - chặn đi & tựa bo kín)")]
        public TileBase hillTile;

        [Tooltip("Tile Biển bao quanh đảo (vẽ lên OceanTilemap - chặn đi, không múc nước)")]
        public TileBase oceanTile;

        [Header("Kích thước Đảo hoang (Đơn vị: ô lưới 1x1)")]
        [Min(8f)] public float islandRadiusX = 28f;
        [Min(8f)] public float islandRadiusY = 22f;
        [Min(4)] public int oceanPadding = 16;
        [Min(2f)] public float spawnSafeRadius = 7f;
        public Color cameraOceanBackground = new Color(0.08f, 0.30f, 0.56f, 1f);

        [Header("Tùy chọn phủ nền")]
        public bool paintSampleHills = true;
    }
}