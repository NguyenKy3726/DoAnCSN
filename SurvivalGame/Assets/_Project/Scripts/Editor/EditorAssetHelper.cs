#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SurvivalGame.Editor
{
    /// <summary>
    /// Thư viện hàm tiện ích dùng chung duy nhất cho toàn bộ công cụ Unity Editor của dự án.
    /// Chấm dứt hoàn toàn việc lặp lại EnsureFolder, FindFirstAsset, FindAllAssets, GetOrAddComponent và truy vấn Scene.
    /// </summary>
    public static class EditorAssetHelper
    {
        public static void EnsureFolder(string assetFolderPath)
        {
            if (string.IsNullOrEmpty(assetFolderPath)) return;
            if (!Directory.Exists(assetFolderPath))
            {
                Directory.CreateDirectory(assetFolderPath);
                AssetDatabase.Refresh();
            }
        }

        public static T FindFirstAsset<T>() where T : Object
        {
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            for (int i = 0; i < guids.Length; i++)
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (asset != null) return asset;
            }
            return null;
        }

        public static List<T> FindAllAssets<T>() where T : Object
        {
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
            List<T> results = new List<T>(guids.Length);
            for (int i = 0; i < guids.Length; i++)
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (asset != null) results.Add(asset);
            }
            return results;
        }

        public static T GetOrAddComponent<T>(GameObject target) where T : Component
        {
            if (!target.TryGetComponent(out T comp))
                comp = target.AddComponent<T>();
            return comp;
        }

        public static GameObject FindPrefabByName(string folder, string exactName)
        {
            string[] guids = AssetDatabase.FindAssets($"{exactName} t:Prefab", new[] { folder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (Path.GetFileNameWithoutExtension(path) == exactName)
                    return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return null;
        }

        public static int RemoveAllMissingScriptsInHierarchy(GameObject root)
        {
            if (root == null) return 0;
            int removed = 0;
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null)
                    removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(all[i].gameObject);
            }
            return removed;
        }

        public static T FindInScene<T>(Scene scene) where T : Component
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null) continue;
                T found = roots[i].GetComponentInChildren<T>(true);
                if (found != null) return found;
            }
            return null;
        }

        public static Transform FindTransformInScene(Scene scene, string exactName)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                if (roots[r] == null) continue;
                Transform[] all = roots[r].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].name == exactName)
                        return all[i];
                }
            }
            return null;
        }

        public static int RemoveObjectsByNamesInScene(Scene scene, params string[] exactNames)
        {
            if (exactNames == null || exactNames.Length == 0) return 0;
            int removed = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                if (roots[r] == null) continue;
                Transform[] all = roots[r].GetComponentsInChildren<Transform>(true);
                for (int i = all.Length - 1; i >= 0; i--)
                {
                    if (all[i] == null) continue;
                    for (int n = 0; n < exactNames.Length; n++)
                    {
                        if (all[i].name == exactNames[n])
                        {
                            Object.DestroyImmediate(all[i].gameObject);
                            removed++;
                            break;
                        }
                    }
                }
            }
            return removed;
        }

        public static void WriteObjectList<T>(SerializedProperty listProp, List<T> items) where T : Object
        {
            if (listProp == null) return;
            listProp.ClearArray();
            if (items == null) return;

            int writeIdx = 0;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == null) continue;
                listProp.InsertArrayElementAtIndex(writeIdx);
                listProp.GetArrayElementAtIndex(writeIdx).objectReferenceValue = items[i];
                writeIdx++;
            }
        }
    }
}
#endif
