using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Pets;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Gameplay.Resources;
using SurvivalGame.Systems.Grid;
using SurvivalGame.UI;

namespace SurvivalGame.EditorTools
{
	/// <summary>
	/// Công cụ Editor 1-click áp dụng toàn bộ 4 tinh chỉnh trước Bước 12.1:
	/// 1) Ẩn thanh Tab 5 Tier trên CraftingPanel, nới rộng danh sách công thức với kích thước chẵn.
	/// 2) Tạo đủ 4 Pet chuẩn (Thú Khai Thác, Thú May Mắn, Thú Thợ Máy, Thú Vệ Sĩ) và khóa đổi Pet giữa trận.
	/// 3) Tạo hình chữ nhật nhỏ (1.0m x 0.32m) cho Cửa Door_T1 nằm gọn trong ô 1m² và căn toàn bộ công trình/tài nguyên trong Scene vào đúng tâm ô lưới 1x1.
	/// 4) Cập nhật ToiletBuilding thời gian sử dụng 1.0s.
	/// </summary>
	public static class SceneRefinementBuilderEditor
	{
		private const string ArtBuildingsFolder = "Assets/_Project/Art/Buildings";
		private const string ArtPetsFolder = "Assets/_Project/Art/Pets";
		private const string SoBuildingsFolder = "Assets/_Project/ScriptableObjects/Buildings";
		private const string SoPetsFolder = "Assets/_Project/ScriptableObjects/Pets";
		private const string PrefabsBuildingsFolder = "Assets/_Project/Prefabs/Buildings";
		private const string PrefabsPetsFolder = "Assets/_Project/Prefabs/Pets";

		[MenuItem("SurvivalGame/Tinh chỉnh trước Bước 12.1/Áp dụng toàn bộ 4 tinh chỉnh & Căn lưới 1x1")]
		public static void ApplyAllRefinements()
		{
			EnsureFolder(ArtBuildingsFolder);
			EnsureFolder(ArtPetsFolder);
			EnsureFolder(SoBuildingsFolder);
			EnsureFolder(SoPetsFolder);
			EnsureFolder(PrefabsBuildingsFolder);
			EnsureFolder(PrefabsPetsFolder);

			WorldConfigSO worldConfig = FindFirstAsset<WorldConfigSO>();
			LayerMask enemyMask = LayerMask.GetMask("Enemy");

			// 1. Tinh chỉnh CraftingPanel (Ẩn TierTabsRow, kích thước chẵn)
			RefineCraftingPanelUI();

			// 2. Cập nhật Toilet_Data (1.0s)
			BuildingDataSO toiletData = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(SoBuildingsFolder + "/Building_Toilet.asset");
			if (toiletData != null)
			{
				toiletData.toiletUseDurationSeconds = 1f;
				EditorUtility.SetDirty(toiletData);
			}

			// 3. Tạo hình chữ nhật nhỏ (64x20 px -> 1.0m x 0.3125m) cho Door_T1 nằm gọn trong ô 1m²
			RefineDoorPrefabAsSmallRectangle(worldConfig);

			// 4. Tạo lại 4 Pet chuẩn thiết kế (Miner, Lucky, Mechanic, Combat) & khóa shop trong trận
			RebuildFourCanonicalPets(worldConfig, enemyMask);

			// 5. Snap toàn bộ Công trình & Mỏ tài nguyên trong Scene hiện tại vào đúng tâm ô lưới 1x1 (x.5, y.5)
			SnapAllSceneObjectsToGrid();

			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			Debug.Log("[Refinement Builder] Đã áp dụng thành công toàn bộ 4 tinh chỉnh và căn lưới 1x1 cho Scene!");
		}

		private static void RefineCraftingPanelUI()
		{
			Canvas canvas = Object.FindFirstObjectByType<Canvas>();
			if (canvas == null) return;

			Transform panel = canvas.transform.Find("CraftingPanel");
			if (panel != null)
			{
				RectTransform panelRt = panel.GetComponent<RectTransform>();
				if (panelRt != null)
				{
					// Ràng buộc kích thước chẵn (580 x 400)
					panelRt.sizeDelta = new Vector2(580f, 400f);
				}

				Transform tabsRow = panel.Find("TierTabsRow");
				if (tabsRow != null)
					tabsRow.gameObject.SetActive(false);

				Transform scrollView = panel.Find("RecipeScrollView");
				if (scrollView != null)
				{
					RectTransform scrollRt = scrollView.GetComponent<RectTransform>();
					scrollRt.offsetMin = new Vector2(12f, 12f);
					scrollRt.offsetMax = new Vector2(-12f, -54f); // Nới lên sát HeaderRow (số chẵn)
				}
			}

			CraftingPanelView view = canvas.GetComponent<CraftingPanelView>();
			if (view != null)
			{
				view.SetTierTabsVisible(false);
				EditorUtility.SetDirty(view);
			}

			EditorUtility.SetDirty(canvas.gameObject);
			EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
		}

		private static void RefineDoorPrefabAsSmallRectangle(WorldConfigSO worldConfig)
		{
			string doorSoPath = SoBuildingsFolder + "/Building_Door_T1.asset";
			BuildingDataSO doorData = AssetDatabase.LoadAssetAtPath<BuildingDataSO>(doorSoPath);
			if (doorData == null) return;

			// Vẽ Sprite hình chữ nhật ngang (64x20 px -> 1.0m x 0.31m) gọn bên trong ô 1m²
			string doorSprPath = ArtBuildingsFolder + "/Spr_Door_Rect_T1.png";
			Sprite rectSprite = CreateRectangleDoorSprite(doorSprPath, new Color(0.68f, 0.44f, 0.18f), new Color(0.95f, 0.78f, 0.32f));
			doorData.icon = rectSprite;
			doorData.autoOpenForPlayer = true;
			doorData.doorOpenRadius = 1.6f;

			string doorPrefabPath = PrefabsBuildingsFolder + "/Door_T1.prefab";
			GameObject root = new GameObject("Door_T1");
			int buildingsLayer = LayerMask.NameToLayer("Buildings");
			if (buildingsLayer >= 0) root.layer = buildingsLayer;

			// Collider chiếm gọn ô lưới 1x1 (0.96 x 0.40) để chặn Zombie và tính biên bo kín
			BoxCollider2D col = root.AddComponent<BoxCollider2D>();
			col.isTrigger = false;
			col.size = new Vector2(0.96f, 0.42f);

			// Visual hình chữ nhật nhỏ nằm gọn giữa ô 1m²
			GameObject visualObj = new GameObject("DoorVisual");
			visualObj.transform.SetParent(root.transform, false);
			SpriteRenderer sr = visualObj.AddComponent<SpriteRenderer>();
			sr.sprite = rectSprite;
			int sortingId = SortingLayer.NameToID("Buildings");
			if (SortingLayer.IsValid(sortingId)) sr.sortingLayerName = "Buildings";
			sr.sortingOrder = 2;

			DoorBuilding doorComp = root.AddComponent<DoorBuilding>();
			SerializedObject so = new SerializedObject(doorComp);
			so.FindProperty("_data").objectReferenceValue = doorData;
			so.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
			so.FindProperty("_solidCollider").objectReferenceValue = col;
			so.FindProperty("_visualRenderer").objectReferenceValue = sr;
			so.ApplyModifiedPropertiesWithoutUndo();

			doorData.prefab = PrefabUtility.SaveAsPrefabAsset(root, doorPrefabPath);
			Object.DestroyImmediate(root);
			EditorUtility.SetDirty(doorData);
		}

		private static void RebuildFourCanonicalPets(WorldConfigSO worldConfig, LayerMask enemyMask)
		{
			GameObject itemDropPrefab = FindItemDropPrefab();
			List<ItemDataSO> luckyItems = CollectBasicLuckyDropItems();

			Sprite sprMiner = CreateChibiPetSprite(ArtPetsFolder + "/Spr_Pet_Miner.png", new Color(0.92f, 0.72f, 0.22f), new Color(0.42f, 0.28f, 0.1f));
			Sprite sprLucky = CreateChibiPetSprite(ArtPetsFolder + "/Spr_Pet_Lucky.png", new Color(0.24f, 0.8f, 0.48f), new Color(0.1f, 0.4f, 0.22f));
			Sprite sprMechanic = CreateChibiPetSprite(ArtPetsFolder + "/Spr_Pet_Mechanic.png", new Color(0.28f, 0.68f, 0.95f), new Color(0.12f, 0.32f, 0.52f));
			Sprite sprCombat = CreateChibiPetSprite(ArtPetsFolder + "/Spr_Pet_Combat.png", new Color(0.88f, 0.26f, 0.26f), new Color(0.42f, 0.1f, 0.1f));

			PetDataSO petMiner = UpsertPetAssetAndPrefab(
				"Pet_Miner", "Thú Khai Thác", PetType.Miner, sprMiner,
				cost: 1000, moveSpeed: 3.2f, scanRadius: 6f, actionRange: 1.1f, cooldown: 0.5f, power: 20f,
				desc: "Bắt chước đào cùng điểm tài nguyên chủ đang đập (20 DMG/0.5s) cho tới khi vỡ.",
				worldConfig, enemyMask, null, null);

			PetDataSO petLucky = UpsertPetAssetAndPrefab(
				"Pet_Lucky", "Thú May Mắn", PetType.Lucky, sprLucky,
				cost: 1000, moveSpeed: 3.2f, scanRadius: 6f, actionRange: 1.1f, cooldown: 90f, power: 1f,
				desc: "Bám theo chủ và định kỳ 90s làm rơi 1 gói vật phẩm ngẫu nhiên xuống đất.",
				worldConfig, enemyMask, itemDropPrefab, luckyItems);

			PetDataSO petMechanic = UpsertPetAssetAndPrefab(
				"Pet_Mechanic", "Thú Thợ Máy", PetType.Mechanic, sprMechanic,
				cost: 1000, moveSpeed: 3.2f, scanRadius: 6f, actionRange: 1.15f, cooldown: 1.5f, power: 0.05f,
				desc: "Tự sửa công trình hư hại trong 6m (+5% MaxHP / 1.5s, 0 nguyên liệu).",
				worldConfig, enemyMask, null, null);

			PetDataSO petCombat = UpsertPetAssetAndPrefab(
				"Pet_Combat", "Thú Vệ Sĩ", PetType.Combat, sprCombat,
				cost: 1000, moveSpeed: 3.4f, scanRadius: 6f, actionRange: 0.95f, cooldown: 1.0f, power: 25f,
				desc: "Hộ tống và tấn công Zombie trong tầm bảo vệ 6m (25 DMG / 1.0s).",
				worldConfig, enemyMask, null, null);

			List<PetDataSO> canonicalPets = new List<PetDataSO> { petMiner, petLucky, petMechanic, petCombat };

			PlayerPetController playerPets = Object.FindFirstObjectByType<PlayerPetController>();
			if (playerPets != null)
			{
				SerializedObject so = new SerializedObject(playerPets);
				SerializedProperty prop = so.FindProperty("_allPets");
				prop.arraySize = canonicalPets.Count;
				for (int i = 0; i < canonicalPets.Count; i++)
					prop.GetArrayElementAtIndex(i).objectReferenceValue = canonicalPets[i];
				so.ApplyModifiedPropertiesWithoutUndo();
				EditorUtility.SetDirty(playerPets);
			}

			// Khóa phím P đổi Pet giữa trận (chỉ cho đổi/mua ở Sảnh chờ)
			PetRosterPresenter rosterPresenter = Object.FindFirstObjectByType<PetRosterPresenter>();
			if (rosterPresenter != null)
			{
				SerializedObject pSo = new SerializedObject(rosterPresenter);
				SerializedProperty hotkeyProp = pSo.FindProperty("_allowInMatchHotkey");
				if (hotkeyProp != null) hotkeyProp.boolValue = false;
				pSo.ApplyModifiedPropertiesWithoutUndo();
				EditorUtility.SetDirty(rosterPresenter);
			}
		}

		private static PetDataSO UpsertPetAssetAndPrefab(
			string id, string displayName, PetType type, Sprite sprite,
			int cost, float moveSpeed, float scanRadius, float actionRange,
			float cooldown, float power, string desc,
			WorldConfigSO worldConfig, LayerMask enemyMask,
			GameObject dropPrefab, List<ItemDataSO> dropPool)
		{
			string soPath = $"{SoPetsFolder}/{id}.asset";
			PetDataSO data = AssetDatabase.LoadAssetAtPath<PetDataSO>(soPath);
			if (data == null)
			{
				data = ScriptableObject.CreateInstance<PetDataSO>();
				AssetDatabase.CreateAsset(data, soPath);
			}

			data.petId = id.ToLowerInvariant();
			data.displayName = displayName;
			data.petType = type;
			data.icon = sprite;
			data.description = desc;
			data.unlockSpCost = cost;
			data.moveSpeed = moveSpeed;
			data.catchUpSpeed = 4.5f;
			data.followMinDistance = 1.5f;
			data.followMaxDistance = 3.0f;
			data.maxLeashDistance = 10f;
			data.scanRadius = scanRadius;
			data.actionRange = actionRange;
			data.skillCooldown = cooldown;
			data.skillPower = power;
			data.providesNightWarmth = false;
			data.luckyDropItemPrefab = dropPrefab;
			data.luckyDropPool = dropPool != null ? new List<ItemDataSO>(dropPool) : new List<ItemDataSO>();

			string prefabPath = $"{PrefabsPetsFolder}/{id}.prefab";
			GameObject root = new GameObject(id);
			root.transform.localScale = new Vector3(0.65f, 0.65f, 1f);

			SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
			sr.sprite = sprite;
			int entitiesLayer = SortingLayer.NameToID("Entities");
			if (SortingLayer.IsValid(entitiesLayer))
				sr.sortingLayerName = "Entities";
			sr.sortingOrder = 5;

			BasePet petComp = root.AddComponent<BasePet>();
			SerializedObject petSO = new SerializedObject(petComp);
			petSO.FindProperty("_data").objectReferenceValue = data;
			petSO.FindProperty("_worldConfig").objectReferenceValue = worldConfig;
			petSO.FindProperty("_enemyLayerMask").intValue = enemyMask.value;
			petSO.ApplyModifiedPropertiesWithoutUndo();

			data.prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
			Object.DestroyImmediate(root);

			EditorUtility.SetDirty(data);
			return data;
		}

		private static void SnapAllSceneObjectsToGrid()
		{
			GridSystem grid = Object.FindFirstObjectByType<GridSystem>();
			float cellSize = grid != null ? grid.CellSize : 1f;

			BaseBuilding[] buildings = Object.FindObjectsByType<BaseBuilding>(FindObjectsSortMode.None);
			foreach (BaseBuilding b in buildings)
			{
				if (b == null) continue;
				Undo.RecordObject(b.transform, "Snap Building To Grid");
				b.transform.position = SnapToCellCenter(b.transform.position, cellSize);
				EditorUtility.SetDirty(b.transform);
			}

			ResourceNode[] nodes = Object.FindObjectsByType<ResourceNode>(FindObjectsSortMode.None);
			foreach (ResourceNode n in nodes)
			{
				if (n == null) continue;
				Undo.RecordObject(n.transform, "Snap Resource To Grid");
				n.transform.position = SnapToCellCenter(n.transform.position, cellSize);
				EditorUtility.SetDirty(n.transform);
			}

			EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
		}

		private static Vector3 SnapToCellCenter(Vector3 pos, float cellSize)
		{
			int cx = Mathf.FloorToInt(pos.x / cellSize);
			int cy = Mathf.FloorToInt(pos.y / cellSize);
			return new Vector3((cx + 0.5f) * cellSize, (cy + 0.5f) * cellSize, 0f);
		}

		private static List<ItemDataSO> CollectBasicLuckyDropItems()
		{
			List<ItemDataSO> list = new List<ItemDataSO>();
			string[] guids = AssetDatabase.FindAssets("t:ItemDataSO");
			foreach (string guid in guids)
			{
				ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(AssetDatabase.GUIDToAssetPath(guid));
				if (item != null && (item.category == ItemCategory.Resource || item.category == ItemCategory.Consumable))
					list.Add(item);
			}
			return list;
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

		private static Sprite CreateRectangleDoorSprite(string path, Color fillColor, Color borderColor)
		{
			const int width = 64;
			const int height = 20; // Tỷ lệ 1.0m x 0.3125m (số nguyên chẵn, nằm gọn giữa ô 1m²)
			const int border = 3;

			Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
			for (int y = 0; y < height; y++)
			{
				for (int x = 0; x < width; x++)
				{
					bool isEdge = x < border || x >= width - border || y < border || y >= height - border;
					tex.SetPixel(x, y, isEdge ? borderColor : fillColor);
				}
			}
			tex.Apply();

			File.WriteAllBytes(path, tex.EncodeToPNG());
			Object.DestroyImmediate(tex);

			AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
			TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
			if (importer != null)
			{
				importer.textureType = TextureImporterType.Sprite;
				importer.spriteImportMode = SpriteImportMode.Single;
				importer.spritePixelsPerUnit = 64f;
				importer.filterMode = FilterMode.Point;
				importer.SaveAndReimport();
			}

			return AssetDatabase.LoadAssetAtPath<Sprite>(path);
		}

		private static Sprite CreateChibiPetSprite(string path, Color bodyColor, Color earColor)
		{
			const int size = 64;
			Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
			Vector2 bodyCenter = new Vector2(32f, 28f);
			Vector2 leftEar = new Vector2(18f, 48f);
			Vector2 rightEar = new Vector2(46f, 48f);

			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					Vector2 p = new Vector2(x, y);
					float dBody = Vector2.Distance(p, bodyCenter);
					float dEarL = Vector2.Distance(p, leftEar);
					float dEarR = Vector2.Distance(p, rightEar);

					if (dBody <= 19f)
					{
						bool isEye = (Vector2.Distance(p, new Vector2(26f, 31f)) <= 2.3f)
								  || (Vector2.Distance(p, new Vector2(38f, 31f)) <= 2.3f);
						tex.SetPixel(x, y, isEye ? Color.black : (dBody > 16.5f ? earColor : bodyColor));
					}
					else if (dEarL <= 8f || dEarR <= 8f)
					{
						tex.SetPixel(x, y, earColor);
					}
					else
					{
						tex.SetPixel(x, y, Color.clear);
					}
				}
			}
			tex.Apply();

			File.WriteAllBytes(path, tex.EncodeToPNG());
			Object.DestroyImmediate(tex);

			AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
			TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
			if (importer != null)
			{
				importer.textureType = TextureImporterType.Sprite;
				importer.spriteImportMode = SpriteImportMode.Single;
				importer.spritePixelsPerUnit = 64f;
				importer.filterMode = FilterMode.Bilinear;
				importer.SaveAndReimport();
			}

			return AssetDatabase.LoadAssetAtPath<Sprite>(path);
		}

		private static T FindFirstAsset<T>() where T : Object
		{
			string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
			if (guids.Length == 0) return null;
			return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0]));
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