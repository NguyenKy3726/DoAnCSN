using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click xử lý triệt để lỗi lệch lưới giữa Tilemap và Tài nguyên/Công trình:
    /// 1) Chuẩn hóa Transform (0,0,0 / Scale 1,1,1) và CellSize (1,1,0) cho Grid & toàn bộ Tilemap con.
    /// 2) Đồng bộ GridSystem._cellSize = 1f và tái tạo lại CompositeCollider2D cho các lớp chặn.
    /// 3) Căn lại mọi Công trình đang có về đúng tâm ô (x.5, y.5) và rải lại Tài nguyên/Động vật khít 100%.
    /// </summary>
    public static class GridAlignmentFixEditor
    {
        private const string GameplayScenePath = "Assets/_Project/Scenes/02_Gameplay.unity";

        [MenuItem("SurvivalGame/Sửa lỗi Lưới 1x1/1. Chuẩn hóa Grid, Tilemaps về 1x1 & Rải lại Tài nguyên khít ô")]
        public static void FixGridAlignmentAndRepopulate()
        {
            if (SceneManager.GetActiveScene().path != GameplayScenePath)
            {
                Debug.LogWarning("[GridFix] Hãy mở Scene 02_Gameplay.unity trước khi bấm lệnh này!");
                return;
            }

            Grid grid = Object.FindFirstObjectByType<Grid>();
            if (grid == null)
            {
                Debug.LogWarning("[GridFix] Không tìm thấy đối tượng Grid trong 02_Gameplay!");
                return;
            }

            // 1. In log chẩn đoán giá trị cũ trước khi sửa để dễ đối chiếu
            Debug.Log($"[GridFix] Trước khi sửa — Grid Pos: {grid.transform.position}, Scale: {grid.transform.localScale}, CellSize: {grid.cellSize}, CellGap: {grid.cellGap}");

            Undo.RecordObject(grid.transform, "Reset Grid Transform");
            Undo.RecordObject(grid, "Reset Grid CellSize");

            grid.transform.position = Vector3.zero;
            grid.transform.rotation = Quaternion.identity;
            grid.transform.localScale = Vector3.one;
            grid.cellSize = new Vector3(1f, 1f, 0f);
            grid.cellGap = Vector3.zero;
            grid.cellLayout = GridLayout.CellLayout.Rectangle;
            grid.cellSwizzle = GridLayout.CellSwizzle.XYZ;
            EditorUtility.SetDirty(grid.gameObject);

            // 2. Chuẩn hóa toàn bộ Tilemap con (Ground, Water, Hill, Ocean...) về Local (0,0,0), Scale (1,1,1), Anchor (0.5, 0.5, 0)
            Tilemap[] tilemaps = grid.GetComponentsInChildren<Tilemap>(true);
            for (int i = 0; i < tilemaps.Length; i++)
            {
                Tilemap tm = tilemaps[i];
                if (tm == null) continue;

                Undo.RecordObject(tm.transform, "Reset Tilemap Transform");
                Undo.RecordObject(tm, "Reset Tilemap Anchor");

                tm.transform.localPosition = Vector3.zero;
                tm.transform.localRotation = Quaternion.identity;
                tm.transform.localScale = Vector3.one;
                tm.tileAnchor = new Vector3(0.5f, 0.5f, 0f);
                tm.RefreshAllTiles();

                if (tm.TryGetComponent(out CompositeCollider2D compCol))
                {
                    compCol.GenerateGeometry();
                }

                EditorUtility.SetDirty(tm.gameObject);
            }

            // 3. Khóa GridSystem._cellSize = 1f khớp tuyệt đối với Unity Grid
            GridSystem gridSystem = Object.FindFirstObjectByType<GridSystem>();
            if (gridSystem != null)
            {
                SerializedObject gsSO = new SerializedObject(gridSystem);
                SerializedProperty cellSizeProp = gsSO.FindProperty("_cellSize");
                if (cellSizeProp != null)
                {
                    cellSizeProp.floatValue = 1f;
                    gsSO.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(gridSystem);
                }

                // 4. Căn lại mọi Công trình đang đặt sẵn trên Scene về đúng tâm ô (x.5, y.5)
                BaseBuilding[] buildings = Object.FindObjectsByType<BaseBuilding>(FindObjectsSortMode.None);
                for (int i = 0; i < buildings.Length; i++)
                {
                    BaseBuilding b = buildings[i];
                    if (b == null) continue;

                    Undo.RecordObject(b.transform, "Snap Building To 1x1 Center");
                    Vector2Int cell = gridSystem.WorldToCell(b.transform.position);
                    b.transform.position = gridSystem.CellToWorldCenter(cell);
                    EditorUtility.SetDirty(b.gameObject);
                }
            }

            Physics2D.SyncTransforms();

            // 5. Rải lại toàn bộ Tài nguyên & Động vật để 100% khớp vào đúng tâm ô đất sau khi Grid về chuẩn 1x1
            WorldMapPopulatorEditor.PopulateIslandWorld();

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[GridFix] Hoàn tất! Grid, toàn bộ Tilemap, Công trình và Tài nguyên đã căn khít 100% theo lưới vuông 1x1 (tâm x.5, y.5). Hãy bấm Ctrl+S để lưu Scene!");
        }
    }
}