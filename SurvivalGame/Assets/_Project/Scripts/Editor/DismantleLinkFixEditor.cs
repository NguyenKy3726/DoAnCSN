using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;

namespace SurvivalGame.EditorTools
{
    /// <summary>
    /// Công cụ Editor 1-click tự động nối ngược mọi BuildingKit -> BuildingDataSO.returnItemOnDismantle
    /// và gán ItemDrop Prefab vào PlayerInventoryController trong Scene đang mở.
    /// </summary>
    public static class DismantleLinkFixEditor
    {
        [MenuItem("SurvivalGame/Sửa lỗi tháo dỡ/Tự nối Return Item cho mọi công trình & Player")]
        public static void LinkAllDismantleItems()
        {
            int linkedCount = 0;

            // 1. Quét toàn bộ ItemDataSO là BuildingKit có gắn buildingToPlace
            string[] itemGuids = AssetDatabase.FindAssets("t:ItemDataSO");
            foreach (string guid in itemGuids)
            {
                ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (item == null || item.category != ItemCategory.BuildingKit || item.buildingToPlace == null)
                    continue;

                if (item.buildingToPlace.returnItemOnDismantle != item)
                {
                    item.buildingToPlace.returnItemOnDismantle = item;
                    EditorUtility.SetDirty(item.buildingToPlace);
                    linkedCount++;
                }
            }

            // 2. Gán ItemDrop Prefab cho PlayerInventoryController trong Scene 02_Gameplay
            GameObject itemDropPrefab = FindItemDropPrefab();
            PlayerInventoryController playerInv = Object.FindFirstObjectByType<PlayerInventoryController>();
            if (playerInv != null && itemDropPrefab != null)
            {
                SerializedObject so = new SerializedObject(playerInv);
                so.FindProperty("_itemDropPrefab").objectReferenceValue = itemDropPrefab;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(playerInv);
                EditorSceneManager.MarkSceneDirty(playerInv.gameObject.scene);
            }
            else if (itemDropPrefab == null)
            {
                Debug.LogWarning("[DismantleFix] Không tìm thấy Prefab nào gắn ItemDropPickup!");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[DismantleFix] Hoàn tất! Đã nối {linkedCount} BuildingDataSO (gồm Campfire nếu đã có Kit_Campfire).");
        }

        private static GameObject FindItemDropPrefab()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab");
            foreach (string guid in guids)
            {
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (go != null && go.GetComponent<ItemDropPickup>() != null)
                    return go;
            }
            return null;
        }
    }
}
