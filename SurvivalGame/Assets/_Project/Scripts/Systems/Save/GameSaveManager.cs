using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Animals;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Pets;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Gameplay.Resources;
using SurvivalGame.Gameplay.Survival;
using SurvivalGame.Systems.Factories;
using SurvivalGame.Systems.Grid;
using SurvivalGame.Systems.SceneFlow;
using SurvivalGame.Systems.Time;
using SurvivalGame.Systems.Weather;

namespace SurvivalGame.Systems.Save
{
    [DefaultExecutionOrder(50)]
    public class GameSaveManager : MonoBehaviour
    {
        public static GameSaveManager Instance { get; private set; }

        [Header("Danh mục Tra cứu Flyweight (Bắt buộc)")]
        [SerializeField] private SaveCatalogSO _saveCatalog;

        [Header("Tham chiếu Hệ thống & Player (Tự tìm nếu để trống)")]
        [SerializeField] private TimeManager _timeManager;
        [SerializeField] private WeatherManager _weatherManager;
        [SerializeField] private GridSystem _gridSystem;
        [SerializeField] private TerritoryFloodFill _territoryFloodFill;
        [SerializeField] private LakeWaterManager _lakeWaterManager;
        [SerializeField] private BuildingFactory _buildingFactory;
        [SerializeField] private PlayerSurvivalController _playerSurvival;
        [SerializeField] private PlayerInventoryController _playerInventory;
        [SerializeField] private PlayerCraftingController _playerCrafting;
        [SerializeField] private PlayerCharacterController _playerCharacter;

        private bool _isGameOver;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ResolveReferences();
            _saveCatalog?.BuildLookup();
        }

        private void OnEnable()
        {
            GameEvents.OnDawnReached += HandleDawnAutoSave;
            GameEvents.OnPlayerDied += HandlePlayerDied;
        }

        private void OnDisable()
        {
            GameEvents.OnDawnReached -= HandleDawnAutoSave;
            GameEvents.OnPlayerDied -= HandlePlayerDied;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            if (SceneFlowManager.PendingLoadFromSave)
            {
                SceneFlowManager.ConsumePendingLoadFlag();
                LoadSavedMatchIntoScene();
            }
        }

        private void OnApplicationQuit()
        {
            if (!_isGameOver && _playerSurvival != null && _playerSurvival.CurrentHP > 0f)
                SaveMatch(alsoWriteDawnBackup: false);
        }

        private void HandleDawnAutoSave(int newDay)
        {
            if (_isGameOver) return;
            SaveMatch(alsoWriteDawnBackup: true);
            Debug.Log($"[Save] Auto-save + Backup thành công tại mốc 05:00 Ngày {newDay}!");
        }

        private void HandlePlayerDied()
        {
            _isGameOver = true;
        }

        public bool SaveMatch(bool alsoWriteDawnBackup)
        {
            ResolveReferences();

            GameSaveData data = new GameSaveData
            {
                globalSP = GlobalWalletStore.CurrentSP,
                unlockedPetIds = PetLoadoutSession.GetUnlockedPetIds(),
                selectedPetId = PetLoadoutSession.SelectedPetId,
                unlockedCharacterIds = CharacterLoadoutSession.GetUnlockedCharacterIds(),
                selectedCharacterId = CharacterLoadoutSession.SelectedCharacterId,
                hasActiveMatch = !_isGameOver && (_playerSurvival == null || _playerSurvival.CurrentHP > 0f),
                activeMatch = BuildMatchSnapshot()
            };

            bool ok = JsonSaveService.Save(data, alsoWriteDawnBackup);
            if (ok)
            {
                Debug.Log($"[Save] Đã lưu JSON ({data.activeMatch.buildings.Count} công trình, {data.activeMatch.resourceNodes.Count} mỏ, {data.activeMatch.animals.Count} thú, {data.activeMatch.lakes.Count} hồ vơi).");
            }
            return ok;
        }

        public void ClearActiveMatchAndSaveMeta()
        {
            _isGameOver = true;
            GameSaveData metaOnly = new GameSaveData
            {
                globalSP = GlobalWalletStore.CurrentSP,
                unlockedPetIds = PetLoadoutSession.GetUnlockedPetIds(),
                selectedPetId = PetLoadoutSession.SelectedPetId,
                unlockedCharacterIds = CharacterLoadoutSession.GetUnlockedCharacterIds(),
                selectedCharacterId = CharacterLoadoutSession.SelectedCharacterId,
                hasActiveMatch = false
            };

            JsonSaveService.Save(metaOnly, alsoWriteDawnBackup: true);
            Debug.Log($"[Save] Đã chốt Game Over -> Xóa tiến trình ván cũ & bảo toàn {metaOnly.globalSP} SP!");
        }

        private MatchSaveData BuildMatchSnapshot()
        {
            MatchSaveData m = new MatchSaveData
            {
                matchCharacterId = _playerCharacter != null
                    ? _playerCharacter.ActiveCharacterId
                    : CharacterLoadoutSession.EffectiveMatchCharacterId,
                matchPetId = PetLoadoutSession.EffectiveMatchPetId,
                hasMatchPetSelection = true
            };

            if (_timeManager != null)
            {
                m.currentDay = _timeManager.CurrentDay;
                m.timeInHours = _timeManager.TimeInHours;
            }

            if (_weatherManager != null)
            {
                m.weatherState = _weatherManager.CurrentWeather;
                m.daysUntilNextRain = _weatherManager.DaysUntilNextRain;
                m.remainingRainSeconds = _weatherManager.RemainingRainTime;
            }

            if (_playerSurvival != null && _playerSurvival.Model != null)
            {
                Vector3 pos = _playerSurvival.transform.position;
                m.playerX = pos.x;
                m.playerY = pos.y;
                m.currentHP = _playerSurvival.Model.CurrentHP;
                m.currentHunger = _playerSurvival.Model.CurrentHunger;
                m.currentThirst = _playerSurvival.Model.CurrentThirst;
                m.currentTemperature = _playerSurvival.Model.CurrentTemperature;
                m.currentHygiene = _playerSurvival.Model.CurrentHygiene;
            }

            if (_playerInventory != null && _playerInventory.Model != null)
            {
                InventoryModel inv = _playerInventory.Model;
                m.selectedHotbarIndex = inv.SelectedHotbarIndex;

                for (int i = 0; i < inv.Capacity; i++)
                {
                    InventorySlot slot = inv.GetSlot(i);
                    if (slot == null || slot.IsEmpty || string.IsNullOrEmpty(slot.item.itemId)) continue;

                    m.inventorySlots.Add(BuildSlotSaveData(i, slot));
                }

                if (!inv.ArmorSlot.IsEmpty && !string.IsNullOrEmpty(inv.ArmorSlot.item.itemId))
                    m.equippedArmor = BuildSlotSaveData(InventoryModel.ArmorSlotIndex, inv.ArmorSlot);

                if (!inv.ShoesSlot.IsEmpty && !string.IsNullOrEmpty(inv.ShoesSlot.item.itemId))
                    m.equippedShoes = BuildSlotSaveData(InventoryModel.ShoesSlotIndex, inv.ShoesSlot);
            }

            BaseBuilding[] allBuildings = FindObjectsByType<BaseBuilding>(FindObjectsSortMode.None);
            HashSet<Vector2Int> savedCells = new HashSet<Vector2Int>();

            for (int i = 0; i < allBuildings.Length; i++)
            {
                BaseBuilding b = allBuildings[i];
                if (b == null || b.Data == null || string.IsNullOrEmpty(b.Data.buildingId)) continue;

                Vector2Int cell = _gridSystem != null ? _gridSystem.WorldToCell(b.transform.position) : b.CellPosition;
                if (!savedCells.Add(cell)) continue;

                BuildingSaveData bd = new BuildingSaveData
                {
                    buildingId = b.Data.buildingId,
                    cellX = cell.x,
                    cellY = cell.y,
                    hpRatio = b.GetHpRatio()
                };

                if (b is CampfireBuilding campfire)
                {
                    bd.isCampfireLit = campfire.IsLit;
                    bd.campfireRemainingDays = campfire.RemainingBurnDays;
                }
                else if (b is WaterPurifierBuilding purifier && purifier.Model != null)
                {
                    bd.purifierPendingInput = purifier.Model.RawWaterUnits;
                    bd.purifierCompletedOutput = purifier.Model.CleanWaterUnits;
                    bd.purifierTimer = purifier.Model.CurrentTimer;
                    bd.purifierWaitingForDrain = purifier.Model.IsWaitingForDrain;
                }
                else if (b is SaplingBuilding sapling)
                {
                    bd.saplingDaysGrown = sapling.DaysGrown;
                }
                else if (b is TentBuilding tent)
                {
                    bd.isPrimaryTent = tent.IsPrimaryHomeTent;
                    bd.isTentBeaconActive = tent.IsBeaconActive;
                }
                else if (b is StorageBuilding storage && storage.Model != null)
                {
                    for (int s = 0; s < storage.Model.Capacity; s++)
                    {
                        InventorySlot slot = storage.Model.GetSlot(s);
                        if (slot == null || slot.IsEmpty || string.IsNullOrEmpty(slot.item.itemId)) continue;
                        bd.storageSlots.Add(BuildSlotSaveData(s, slot));
                    }
                }

                m.buildings.Add(bd);
            }

            if (_lakeWaterManager != null && _lakeWaterManager.Model != null)
            {
                IReadOnlyList<LakeBody> allLakes = _lakeWaterManager.Model.AllLakes;
                for (int i = 0; i < allLakes.Count; i++)
                {
                    LakeBody lake = allLakes[i];
                    if (lake != null && lake.CurrentUnits < lake.MaxUnits)
                    {
                        m.lakes.Add(new LakeSaveData
                        {
                            lakeId = lake.LakeId,
                            currentUnits = lake.CurrentUnits
                        });
                    }
                }
            }

            // Lưu trạng thái toàn bộ Mỏ tài nguyên (gồm cây trồng từ Sapling) & 70 Động vật trên Đảo 12x
            m.hasWorldEntitiesSnapshot = true;

            ResourceNode[] allNodes = FindObjectsByType<ResourceNode>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allNodes.Length; i++)
            {
                ResourceNode node = allNodes[i];
                if (node == null || node.NodeData == null || string.IsNullOrEmpty(node.NodeData.nodeId))
                    continue;

                Vector2Int cell = _gridSystem != null
                    ? _gridSystem.WorldToCell(node.transform.position)
                    : new Vector2Int(Mathf.FloorToInt(node.transform.position.x), Mathf.FloorToInt(node.transform.position.y));

                bool depleted = node.IsDepleted;
                m.resourceNodes.Add(new ResourceNodeSaveData
                {
                    nodeId = node.NodeData.nodeId,
                    cellX = cell.x,
                    cellY = cell.y,
                    isDepleted = depleted,
                    hpRatio = depleted ? 0f : node.GetHpRatio()
                });
            }

            BaseAnimal[] allAnimals = FindObjectsByType<BaseAnimal>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allAnimals.Length; i++)
            {
                BaseAnimal animal = allAnimals[i];
                if (animal == null || animal.Data == null || string.IsNullOrEmpty(animal.Data.animalId))
                    continue;

                bool dead = animal.IsDeadOrInactive;
                Vector3 aPos = animal.transform.position;
                m.animals.Add(new AnimalSaveData
                {
                    animalId = animal.Data.animalId,
                    posX = aPos.x,
                    posY = aPos.y,
                    isDead = dead,
                    hpRatio = dead ? 0f : animal.GetHpRatio()
                });
            }

            return m;
        }

        public bool LoadSavedMatchIntoScene()
        {
            ResolveReferences();

            SaveLoadStatus status = JsonSaveService.TryLoad(out GameSaveData data);
            if ((status != SaveLoadStatus.LoadedPrimary && status != SaveLoadStatus.RestoredFromBackup)
                || data == null || !data.hasActiveMatch || data.activeMatch == null)
            {
                Debug.LogWarning("[Load] Không có dữ liệu ván chơi hợp lệ để khôi phục.");
                return false;
            }

            MatchSaveData m = data.activeMatch;

            _timeManager?.RestoreState(m.currentDay, m.timeInHours);
            _weatherManager?.RestoreState(m.weatherState, m.daysUntilNextRain, m.remainingRainSeconds);

            if (_playerInventory != null && _playerInventory.Model != null && _saveCatalog != null)
            {
                InventoryModel inv = _playerInventory.Model;
                inv.ClearAll(broadcast: false);

                for (int i = 0; i < m.inventorySlots.Count; i++)
                {
                    SlotSaveData s = m.inventorySlots[i];
                    ItemDataSO item = _saveCatalog.FindItem(s.itemId);
                    if (item != null)
                    {
                        float hpRatio = s.savedBuildingHpRatio > 0.001f ? s.savedBuildingHpRatio : 1f;
                        inv.SetSlotDirect(s.slotIndex, item, s.quantity, s.currentDurability, hpRatio, s.savedCampfireUnlit);
                    }
                }

                if (m.equippedArmor != null && !string.IsNullOrEmpty(m.equippedArmor.itemId))
                {
                    ItemDataSO armorItem = _saveCatalog.FindItem(m.equippedArmor.itemId);
                    if (armorItem != null)
                        inv.SetSlotDirect(InventoryModel.ArmorSlotIndex, armorItem, 1, m.equippedArmor.currentDurability);
                }

                if (m.equippedShoes != null && !string.IsNullOrEmpty(m.equippedShoes.itemId))
                {
                    ItemDataSO shoesItem = _saveCatalog.FindItem(m.equippedShoes.itemId);
                    if (shoesItem != null)
                        inv.SetSlotDirect(InventoryModel.ShoesSlotIndex, shoesItem, 1, m.equippedShoes.currentDurability);
                }

                inv.RestoreSelectedHotbar(m.selectedHotbarIndex);
            }

            if (!string.IsNullOrEmpty(m.matchCharacterId))
            {
                CharacterLoadoutSession.SetMatchOverride(m.matchCharacterId);
                _playerCharacter?.ApplyCharacterById(m.matchCharacterId);
            }

            if (m.hasMatchPetSelection)
            {
                PetLoadoutSession.SetMatchOverride(m.matchPetId);
            }

            if (_playerSurvival != null)
            {
                Vector3 pos = new Vector3(m.playerX, m.playerY, 0f);
                _playerSurvival.transform.position = pos;
                if (_playerSurvival.TryGetComponent(out Rigidbody2D rb))
                {
                    rb.position = new Vector2(m.playerX, m.playerY);
                    rb.linearVelocity = Vector2.zero;
                }

                _playerSurvival.RestoreSurvivalStats(
                    m.currentHP, m.currentHunger, m.currentThirst, m.currentTemperature, m.currentHygiene);
            }

            RestoreAllBuildings(m.buildings);
            RestoreWorldResourcesAndAnimals(m);

            if (_lakeWaterManager != null)
            {
                _lakeWaterManager.RefillAllLakes();
                if (m.lakes != null)
                {
                    for (int i = 0; i < m.lakes.Count; i++)
                        _lakeWaterManager.RestoreLakeUnits(m.lakes[i].lakeId, m.lakes[i].currentUnits);
                }
            }

            Debug.Log($"[Load] Khôi phục thành công Ngày {m.currentDay} ({m.buildings.Count} công trình, {m.lakes?.Count ?? 0} hồ vơi)!");
            return true;
        }

        private void RestoreAllBuildings(List<BuildingSaveData> savedBuildings)
        {
            if (_gridSystem == null || _buildingFactory == null || _saveCatalog == null) return;

            BaseBuilding[] existing = FindObjectsByType<BaseBuilding>(FindObjectsSortMode.None);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] == null) continue;
                existing[i].gameObject.SetActive(false);
                Destroy(existing[i].gameObject);
            }

            _gridSystem.ClearAllOccupiedCells();
            Physics2D.SyncTransforms();

            if (savedBuildings == null) return;

            TentBuilding savedPrimaryTent = null;

            for (int i = 0; i < savedBuildings.Count; i++)
            {
                BuildingSaveData bd = savedBuildings[i];
                BuildingDataSO bData = _saveCatalog.FindBuilding(bd.buildingId);
                if (bData == null) continue;

                Vector2Int cell = new Vector2Int(bd.cellX, bd.cellY);
                BaseBuilding spawned = _buildingFactory.CreateBuilding(
                    bData,
                    cell,
                    hpRatio: bd.hpRatio,
                    pushOverlappingPlayer: false,
                    checkPhysicsObstacles: false);

                if (spawned is CampfireBuilding campfire)
                {
                    campfire.RestoreCampfireState(bd.isCampfireLit, bd.campfireRemainingDays);
                }
                else if (spawned is WaterPurifierBuilding purifier && purifier.Model != null)
                {
                    purifier.Model.RestoreState(
                        bd.purifierPendingInput,
                        bd.purifierCompletedOutput,
                        bd.purifierTimer,
                        bd.purifierWaitingForDrain);
                }
                else if (spawned is SaplingBuilding sapling)
                {
                    sapling.RestoreSaplingState(bd.saplingDaysGrown);
                }
                else if (spawned is TentBuilding tent)
                {
                    tent.RestoreTentState(bd.isPrimaryTent, bd.isTentBeaconActive);
                    if (bd.isPrimaryTent) savedPrimaryTent = tent;
                }
                else if (spawned is StorageBuilding storage && storage.Model != null && bd.storageSlots != null)
                {
                    storage.Model.ClearAll(broadcast: false);
                    for (int s = 0; s < bd.storageSlots.Count; s++)
                    {
                        SlotSaveData slotData = bd.storageSlots[s];
                        ItemDataSO item = _saveCatalog.FindItem(slotData.itemId);
                        if (item != null)
                        {
                            float hpRatio = slotData.savedBuildingHpRatio > 0.001f ? slotData.savedBuildingHpRatio : 1f;
                            storage.Model.SetSlotDirect(
                                slotData.slotIndex,
                                item,
                                slotData.quantity,
                                slotData.currentDurability,
                                hpRatio,
                                slotData.savedCampfireUnlit);
                        }
                    }
                    storage.Model.NotifyChanged();
                }
            }

            if (savedPrimaryTent != null)
                savedPrimaryTent.SetAsPrimaryHomeTent();
        }

        private void RestoreWorldResourcesAndAnimals(MatchSaveData m)
        {
            if (m == null) return;

            ResourceNode[] sceneNodes = FindObjectsByType<ResourceNode>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            BaseAnimal[] sceneAnimals = FindObjectsByType<BaseAnimal>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            // Tương thích ngược với các file lưu cũ (trước Bước 12.5c chưa có snapshot tài nguyên/thú):
            // Tự động ẩn mọi cây/đá gốc nằm trùng ô công trình hoặc nằm trong sân căn cứ đã bo kín BFS
            if (!m.hasWorldEntitiesSnapshot)
            {
                CleanupLegacyEnclosedResourcesAndAnimals(sceneNodes, sceneAnimals);
                return;
            }

            // 1. Khôi phục toàn bộ Mỏ tài nguyên (tái sử dụng Pool có sẵn trên Scene + sinh bù cây mới mọc từ Sapling nếu có)
            GameObject resRootObj = GameObject.Find("WorldResources");
            Transform resParent = resRootObj != null ? resRootObj.transform : null;

            Dictionary<string, Queue<ResourceNode>> nodePools = new Dictionary<string, Queue<ResourceNode>>();
            for (int i = 0; i < sceneNodes.Length; i++)
            {
                ResourceNode n = sceneNodes[i];
                if (n == null || n.NodeData == null || string.IsNullOrEmpty(n.NodeData.nodeId)) continue;

                if (!nodePools.TryGetValue(n.NodeData.nodeId, out Queue<ResourceNode> q))
                {
                    q = new Queue<ResourceNode>();
                    nodePools[n.NodeData.nodeId] = q;
                }
                q.Enqueue(n);
            }

            if (m.resourceNodes != null)
            {
                for (int i = 0; i < m.resourceNodes.Count; i++)
                {
                    ResourceNodeSaveData rs = m.resourceNodes[i];
                    if (rs == null || string.IsNullOrEmpty(rs.nodeId)) continue;

                    Vector2Int cell = new Vector2Int(rs.cellX, rs.cellY);
                    Vector3 worldPos = _gridSystem != null
                        ? _gridSystem.CellToWorldCenter(cell)
                        : new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);

                    // Không bao giờ cho phép mỏ tài nguyên sống đè lên cùng 1 ô với công trình đã xây
                    bool overlapsBuilding = _gridSystem != null && _gridSystem.TryGetCellData(cell, out _);
                    bool finalDepleted = rs.isDepleted || overlapsBuilding;

                    ResourceNode targetNode = null;
                    if (nodePools.TryGetValue(rs.nodeId, out Queue<ResourceNode> q) && q.Count > 0)
                    {
                        targetNode = q.Dequeue();
                    }
                    else if (_saveCatalog != null)
                    {
                        GameObject prefab = _saveCatalog.FindResourcePrefab(rs.nodeId);
                        if (prefab != null)
                        {
                            GameObject spawned = Instantiate(prefab, worldPos, Quaternion.identity, resParent);
                            spawned.name = $"{prefab.name}_Saved_{cell.x}_{cell.y}";
                            spawned.TryGetComponent(out targetNode);
                        }
                    }

                    if (targetNode != null)
                    {
                        float ratio = rs.hpRatio > 0.001f ? rs.hpRatio : 1f;
                        targetNode.RestoreSavedState(worldPos, finalDepleted, ratio);
                    }
                }
            }

            // Ẩn các mỏ dư thừa không có trong bản lưu
            foreach (Queue<ResourceNode> leftoverQueue in nodePools.Values)
            {
                while (leftoverQueue.Count > 0)
                {
                    ResourceNode extra = leftoverQueue.Dequeue();
                    if (extra != null)
                        extra.RestoreSavedState(extra.transform.position, depleted: true, hpRatio: 0f);
                }
            }

            // 2. Khôi phục toàn bộ 70 Động vật hoang dã (vị trí, máu hiện tại hoặc trạng thái đã bị săn chờ mưa sau)
            GameObject aniRootObj = GameObject.Find("WorldAnimals");
            Transform aniParent = aniRootObj != null ? aniRootObj.transform : null;

            Dictionary<string, Queue<BaseAnimal>> animalPools = new Dictionary<string, Queue<BaseAnimal>>();
            for (int i = 0; i < sceneAnimals.Length; i++)
            {
                BaseAnimal a = sceneAnimals[i];
                if (a == null || a.Data == null || string.IsNullOrEmpty(a.Data.animalId)) continue;

                if (!animalPools.TryGetValue(a.Data.animalId, out Queue<BaseAnimal> q))
                {
                    q = new Queue<BaseAnimal>();
                    animalPools[a.Data.animalId] = q;
                }
                q.Enqueue(a);
            }

            if (m.animals != null)
            {
                for (int i = 0; i < m.animals.Count; i++)
                {
                    AnimalSaveData ans = m.animals[i];
                    if (ans == null || string.IsNullOrEmpty(ans.animalId)) continue;

                    BaseAnimal targetAnimal = null;
                    if (animalPools.TryGetValue(ans.animalId, out Queue<BaseAnimal> q) && q.Count > 0)
                    {
                        targetAnimal = q.Dequeue();
                    }
                    else if (_saveCatalog != null)
                    {
                        GameObject prefab = _saveCatalog.FindAnimalPrefab(ans.animalId);
                        if (prefab != null)
                        {
                            GameObject spawned = Instantiate(prefab, new Vector3(ans.posX, ans.posY, 0f), Quaternion.identity, aniParent);
                            spawned.TryGetComponent(out targetAnimal);
                        }
                    }

                    if (targetAnimal != null)
                    {
                        if (ans.isDead)
                            targetAnimal.SetDeadForSaveLoad();
                        else
                            targetAnimal.RespawnAt(new Vector3(ans.posX, ans.posY, 0f), ans.hpRatio > 0.001f ? ans.hpRatio : 1f);
                    }
                }
            }

            foreach (Queue<BaseAnimal> leftoverQueue in animalPools.Values)
            {
                while (leftoverQueue.Count > 0)
                {
                    BaseAnimal extra = leftoverQueue.Dequeue();
                    if (extra != null)
                        extra.SetDeadForSaveLoad();
                }
            }

            Physics2D.SyncTransforms();
        }

        private void CleanupLegacyEnclosedResourcesAndAnimals(ResourceNode[] sceneNodes, BaseAnimal[] sceneAnimals)
        {
            if (_gridSystem == null) return;

            HashSet<Vector2Int> enclosedCells = new HashSet<Vector2Int>();
            if (_territoryFloodFill != null)
            {
                Vector2Int playerCell = _playerSurvival != null
                    ? _gridSystem.WorldToCell(_playerSurvival.transform.position)
                    : Vector2Int.zero;
                _territoryFloodFill.CollectAllEnclosedCells(playerCell, enclosedCells);
            }

            for (int i = 0; i < sceneNodes.Length; i++)
            {
                ResourceNode n = sceneNodes[i];
                if (n == null || n.IsDepleted) continue;

                Vector2Int cell = _gridSystem.WorldToCell(n.transform.position);
                if (_gridSystem.TryGetCellData(cell, out _) || enclosedCells.Contains(cell))
                    n.RestoreSavedState(n.transform.position, depleted: true, hpRatio: 0f);
            }

            for (int i = 0; i < sceneAnimals.Length; i++)
            {
                BaseAnimal a = sceneAnimals[i];
                if (a == null || a.IsDeadOrInactive) continue;

                Vector2Int cell = _gridSystem.WorldToCell(a.transform.position);
                if (enclosedCells.Contains(cell))
                    a.SetDeadForSaveLoad();
            }

            Physics2D.SyncTransforms();
        }

        private static SlotSaveData BuildSlotSaveData(int index, InventorySlot slot)
        {
            return new SlotSaveData
            {
                slotIndex = index,
                itemId = slot.item.itemId,
                quantity = slot.quantity,
                currentDurability = slot.currentDurability,
                savedBuildingHpRatio = slot.savedBuildingHpRatio,
                savedCampfireUnlit = slot.savedCampfireUnlit
            };
        }

        private void ResolveReferences()
        {
            if (_timeManager == null) _timeManager = FindFirstObjectByType<TimeManager>();
            if (_weatherManager == null) _weatherManager = FindFirstObjectByType<WeatherManager>();
            if (_gridSystem == null) _gridSystem = FindFirstObjectByType<GridSystem>();
            if (_territoryFloodFill == null) _territoryFloodFill = FindFirstObjectByType<TerritoryFloodFill>();
            if (_lakeWaterManager == null) _lakeWaterManager = FindFirstObjectByType<LakeWaterManager>();
            if (_buildingFactory == null) _buildingFactory = FindFirstObjectByType<BuildingFactory>();
            if (_playerSurvival == null) _playerSurvival = FindFirstObjectByType<PlayerSurvivalController>();
            if (_playerInventory == null) _playerInventory = FindFirstObjectByType<PlayerInventoryController>();
            if (_playerCrafting == null) _playerCrafting = FindFirstObjectByType<PlayerCraftingController>();
            if (_playerCharacter == null) _playerCharacter = FindFirstObjectByType<PlayerCharacterController>();
        }

#if UNITY_EDITOR
        [ContextMenu("Test: Lưu tay ngay lập tức (JSON)")]
        private void DebugManualSave() => SaveMatch(alsoWriteDawnBackup: true);

        [ContextMenu("Test: In đường dẫn thư mục chứa file JSON")]
        private void DebugPrintSavePath() => Debug.Log($"[SavePath] {Application.persistentDataPath}");
#endif
    }
}