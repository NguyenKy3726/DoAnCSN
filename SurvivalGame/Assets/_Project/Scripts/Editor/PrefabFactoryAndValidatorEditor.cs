#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SurvivalGame.Data;
using SurvivalGame.Gameplay;
using SurvivalGame.Gameplay.Animals;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Resources;

namespace SurvivalGame.Editor
{
    /// <summary>
    /// Bộ công cụ Editor cốt lõi phục vụ lâu dài cho dự án:
    /// 1. Tạo nhanh Prefab chuẩn hóa (Công trình 1x1 / Cửa 0.96x0.42 / Mỏ tài nguyên / Động vật) nối sẵn Data SO & SaveCatalog.
    /// 2. Đồng bộ 1-Click SaveCatalog_Default.asset + Dọn sạch Missing Script & kiểm tra tính toàn vẹn trên toàn bộ Prefab & 3 Scene.
    /// </summary>
    public class PrefabFactoryAndValidatorEditor : EditorWindow
    {
        public enum PrefabTemplateKind
        {
            Building1x1 = 0,
            ResourceNode = 1,
            WildAnimal = 2
        }

        private static readonly string[] CoreScenes =
        {
            "Assets/_Project/Scenes/00_Bootstrap.unity",
            "Assets/_Project/Scenes/01_MainMenu.unity",
            "Assets/_Project/Scenes/02_Gameplay.unity"
        };

        private PrefabTemplateKind _kind = PrefabTemplateKind.Building1x1;
        private string _prefabName = "NewEntityPrefab";
        private Sprite _sprite;
        private BuildingDataSO _buildingData;
        private ResourceNodeDataSO _resourceData;
        private AnimalDataSO _animalData;

        [MenuItem("SurvivalGame/Tools/1. Validate, Clean Scenes & Sync SaveCatalog (1-Click)", false, 10)]
        public static void ValidateCleanAndSyncAll()
        {
            if (Application.isPlaying)
            {
                Debug.LogWarning("[Validator] Hãy tắt Play Mode trước khi chạy quét & đồng bộ tài nguyên.");
                return;
            }

            string prevScene = SceneManager.GetActiveScene().path;

            int cleanedPrefabs = CleanAndAuditAllPrefabs(out int prefabTotal);
            int cleanedScenes = CleanLegacyNodesAndMissingScriptsInScenes();
            SyncSaveCatalog(out string catalogSummary);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (!string.IsNullOrEmpty(prevScene) && File.Exists(prevScene) &&
                SceneManager.GetActiveScene().path != prevScene)
            {
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
            }

            Debug.Log(
                $"[Validator] KIỂM TRA HOÀN TẤT (0 Missing Scripts)!\n" +
                $"• Prefab đã quét: {prefabTotal} (đã gỡ {cleanedPrefabs} khe script cũ nếu có)\n" +
                $"• 3 Scene chuẩn: Đã dọn {cleanedScenes} thành phần thừa/cũ\n" +
                $"• SaveCatalog_Default: {catalogSummary}");
        }

        [MenuItem("SurvivalGame/Tools/2. Prefab Creator Wizard (Tạo Prefab Chuẩn)", false, 11)]
        public static void OpenWizard()
        {
            PrefabFactoryAndValidatorEditor win = GetWindow<PrefabFactoryAndValidatorEditor>("Prefab Creator");
            win.minSize = new Vector2(440f, 300f);
            win.Show();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("CÔNG CỤ TẠO PREFAB CHUẨN HÓA (FLYWEIGHT)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Tự động tạo Prefab đúng chuẩn Layer, BoxCollider2D/CircleCollider2D tâm (x.5, y.5), WorldHealthBar2D và tự đăng ký vào SaveCatalog_Default.",
                MessageType.Info);

            EditorGUILayout.Space(6f);
            _kind = (PrefabTemplateKind)EditorGUILayout.EnumPopup("Loại Prefab", _kind);
            _prefabName = EditorGUILayout.TextField("Tên file Prefab", _prefabName);
            _sprite = (Sprite)EditorGUILayout.ObjectField("Sprite hiển thị", _sprite, typeof(Sprite), false);

            switch (_kind)
            {
                case PrefabTemplateKind.Building1x1:
                    _buildingData = (BuildingDataSO)EditorGUILayout.ObjectField("BuildingDataSO", _buildingData, typeof(BuildingDataSO), false);
                    break;
                case PrefabTemplateKind.ResourceNode:
                    _resourceData = (ResourceNodeDataSO)EditorGUILayout.ObjectField("ResourceNodeDataSO", _resourceData, typeof(ResourceNodeDataSO), false);
                    break;
                case PrefabTemplateKind.WildAnimal:
                    _animalData = (AnimalDataSO)EditorGUILayout.ObjectField("AnimalDataSO", _animalData, typeof(AnimalDataSO), false);
                    break;
            }

            EditorGUILayout.Space(12f);
            if (GUILayout.Button("TẠO PREFAB CHUẨN & ĐỒNG BỘ SAVECATALOG", GUILayout.Height(36f)))
            {
                CreateStandardizedPrefab();
            }
        }

        private void CreateStandardizedPrefab()
        {
            if (string.IsNullOrWhiteSpace(_prefabName))
            {
                EditorUtility.DisplayDialog("Thiếu tên Prefab", "Vui lòng nhập tên file Prefab.", "OK");
                return;
            }

            WorldConfigSO worldConfig = EditorAssetHelper.FindFirstAsset<WorldConfigSO>();
            GameObject itemDropPrefab = EditorAssetHelper.FindPrefabByName("Assets/_Project/Prefabs", "ItemDrop");
            string safeName = _prefabName.Trim();
            string targetFolder;

            GameObject tempRoot = new GameObject(safeName);
            try
            {
                SpriteRenderer sr = tempRoot.AddComponent<SpriteRenderer>();
                sr.sprite = _sprite;
                sr.sortingOrder = 5;

                if (_kind == PrefabTemplateKind.Building1x1)
                {
                    targetFolder = "Assets/_Project/Prefabs/Buildings";
                    int buildingLayer = LayerMask.NameToLayer("Building");
                    if (buildingLayer >= 0) tempRoot.layer = buildingLayer;

                    bool isDoor = _buildingData != null && _buildingData.category == BuildingCategory.Door;
                    BoxCollider2D col = tempRoot.AddComponent<BoxCollider2D>();
                    col.size = isDoor
                        ? new Vector2(0.96f, 0.42f)
                        : new Vector2(0.92f, 0.92f);

                    BaseBuilding bComp = isDoor
                        ? tempRoot.AddComponent<DoorBuilding>()
                        : tempRoot.AddComponent<BaseBuilding>();

                    SerializedObject bSO = new SerializedObject(bComp);
                    bSO.FindProperty("_data").objectReferenceValue = _buildingData;
                    bSO.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
                    if (isDoor)
                    {
                        bSO.FindProperty("_solidCollider").objectReferenceValue = col;
                        bSO.FindProperty("_visualRenderer").objectReferenceValue = sr;
                    }
                    bSO.ApplyModifiedPropertiesWithoutUndo();

                    WorldHealthBar2D hpBar = tempRoot.AddComponent<WorldHealthBar2D>();
                    WireHealthBar(hpBar, worldConfig);
                }
                else if (_kind == PrefabTemplateKind.ResourceNode)
                {
                    targetFolder = "Assets/_Project/Prefabs/World";
                    int resourceLayer = LayerMask.NameToLayer("Resource");
                    if (resourceLayer >= 0) tempRoot.layer = resourceLayer;

                    CircleCollider2D col = tempRoot.AddComponent<CircleCollider2D>();
                    col.radius = 0.42f;

                    ResourceNode rComp = tempRoot.AddComponent<ResourceNode>();
                    SerializedObject rSO = new SerializedObject(rComp);
                    rSO.FindProperty("_nodeData").objectReferenceValue = _resourceData;
                    rSO.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
                    rSO.FindProperty("_itemDropPrefab").objectReferenceValue = itemDropPrefab;
                    rSO.ApplyModifiedPropertiesWithoutUndo();
                }
                else
                {
                    targetFolder = "Assets/_Project/Prefabs/Animals";
                    int animalLayer = LayerMask.NameToLayer("Animal");
                    if (animalLayer < 0) animalLayer = LayerMask.NameToLayer("Enemy");
                    if (animalLayer >= 0) tempRoot.layer = animalLayer;

                    Rigidbody2D rb = tempRoot.AddComponent<Rigidbody2D>();
                    rb.gravityScale = 0f;
                    rb.constraints = RigidbodyConstraints2D.FreezeRotation;

                    CircleCollider2D col = tempRoot.AddComponent<CircleCollider2D>();
                    col.radius = 0.36f;

                    BaseAnimal aComp = tempRoot.AddComponent<BaseAnimal>();
                    SerializedObject aSO = new SerializedObject(aComp);
                    aSO.FindProperty("_data").objectReferenceValue = _animalData;
                    aSO.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
                    aSO.FindProperty("_itemDropPrefab").objectReferenceValue = itemDropPrefab;
                    aSO.FindProperty("_spriteRenderer").objectReferenceValue = sr;
                    aSO.ApplyModifiedPropertiesWithoutUndo();

                    WorldHealthBar2D hpBar = tempRoot.AddComponent<WorldHealthBar2D>();
                    WireHealthBar(hpBar, worldConfig);
                }

                EditorAssetHelper.EnsureFolder(targetFolder);
                string prefabPath = $"{targetFolder}/{safeName}.prefab";
                GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(tempRoot, prefabPath);

                if (_buildingData != null && _kind == PrefabTemplateKind.Building1x1)
                {
                    _buildingData.prefab = savedPrefab;
                    if (_sprite != null && _buildingData.icon == null) _buildingData.icon = _sprite;
                    EditorUtility.SetDirty(_buildingData);
                }

                SyncSaveCatalog(out _);
                AssetDatabase.SaveAssets();
                Selection.activeObject = savedPrefab;
                Debug.Log($"[PrefabCreator] Đã tạo Prefab chuẩn tại: {prefabPath}");
            }
            finally
            {
                DestroyImmediate(tempRoot);
            }
        }

        private static void WireHealthBar(WorldHealthBar2D hpBar, WorldConfigSO worldConfig)
        {
            if (hpBar == null || worldConfig == null) return;
            SerializedObject hbSO = new SerializedObject(hpBar);
            SerializedProperty wcProp = hbSO.FindProperty("_worldConfig");
            if (wcProp != null) wcProp.objectReferenceValue = worldConfig;
            hbSO.ApplyModifiedPropertiesWithoutUndo();
        }

        private static int CleanAndAuditAllPrefabs(out int totalPrefabs)
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" });
            totalPrefabs = guids.Length;
            int totalRemoved = 0;

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    int removed = EditorAssetHelper.RemoveAllMissingScriptsInHierarchy(root);
                    if (removed > 0)
                    {
                        totalRemoved += removed;
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            return totalRemoved;
        }

        private static int CleanLegacyNodesAndMissingScriptsInScenes()
        {
            int totalCleaned = 0;

            for (int s = 0; s < CoreScenes.Length; s++)
            {
                string scenePath = CoreScenes[s];
                if (!File.Exists(scenePath)) continue;

                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                bool modified = false;

                GameObject[] roots = scene.GetRootGameObjects();
                for (int r = 0; r < roots.Length; r++)
                {
                    GameObject root = roots[r];
                    if (root == null) continue;

                    // Xóa hẳn bảng PetShopPanel dọc cũ còn sót trong 01_MainMenu (đã thay bằng LobbyCollectionPanel 3 Tab)
                    Transform legacyPetPanel = root.transform.Find("PetShopPanel");
                    if (legacyPetPanel != null)
                    {
                        DestroyImmediate(legacyPetPanel.gameObject);
                        totalCleaned++;
                        modified = true;
                    }

                    int removedMissing = EditorAssetHelper.RemoveAllMissingScriptsInHierarchy(root);
                    if (removedMissing > 0)
                    {
                        totalCleaned += removedMissing;
                        modified = true;
                    }
                }

                if (modified)
                    EditorSceneManager.SaveScene(scene, scenePath);
            }

            return totalCleaned;
        }

        public static void SyncSaveCatalog(out string summary)
        {
            SaveCatalogSO catalog = EditorAssetHelper.FindFirstAsset<SaveCatalogSO>();
            if (catalog == null)
            {
                summary = "Không tìm thấy SaveCatalogSO";
                return;
            }

            catalog.items = EditorAssetHelper.FindAllAssets<ItemDataSO>();
            catalog.buildings = EditorAssetHelper.FindAllAssets<BuildingDataSO>();
            catalog.pets = EditorAssetHelper.FindAllAssets<PetDataSO>();
            catalog.characters = EditorAssetHelper.FindAllAssets<CharacterDataSO>();

            List<ResourcePrefabEntry> resEntries = new List<ResourcePrefabEntry>();
            string[] resGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/World" });
            for (int i = 0; i < resGuids.Length; i++)
            {
                GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(resGuids[i]));
                if (pf != null && pf.TryGetComponent(out ResourceNode node) &&
                    node.NodeData != null && !string.IsNullOrEmpty(node.NodeData.nodeId))
                {
                    resEntries.Add(new ResourcePrefabEntry { nodeId = node.NodeData.nodeId, prefab = pf });
                }
            }
            catalog.resourcePrefabs = resEntries;

            List<AnimalPrefabEntry> animalEntries = new List<AnimalPrefabEntry>();
            string[] aniGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Animals" });
            for (int i = 0; i < aniGuids.Length; i++)
            {
                GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(aniGuids[i]));
                if (pf != null && pf.TryGetComponent(out BaseAnimal animal) &&
                    animal.Data != null && !string.IsNullOrEmpty(animal.Data.animalId))
                {
                    animalEntries.Add(new AnimalPrefabEntry { animalId = animal.Data.animalId, prefab = pf });
                }
            }
            catalog.animalPrefabs = animalEntries;

            EditorUtility.SetDirty(catalog);
            summary = $"{catalog.items.Count} Items, {catalog.buildings.Count} Buildings, {catalog.characters.Count} Characters, {catalog.pets.Count} Pets, {resEntries.Count} Resources, {animalEntries.Count} Animals";
        }
    }
}
#endif

