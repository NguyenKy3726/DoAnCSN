using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Pets;
using SurvivalGame.Gameplay.Survival;
using SurvivalGame.Systems.Factories;
using SurvivalGame.Systems.Grid;
using SurvivalGame.Systems.SceneFlow;
using SurvivalGame.Systems.Time;
using SurvivalGame.Systems.Weather;

namespace SurvivalGame.Systems.Save
{
    /// <summary>
    /// Điều phối Save / Load JSON trong Scene 02_Gameplay:
    /// - Auto-save kèm bản backup mỗi mốc 05:00 (GameEvents.OnDawnReached).
    /// - Lưu tay từ Menu Pause & tự lưu khi còn sống thoát ứng dụng.
    /// - Khôi phục toàn bộ Ngày/Giờ, Thời tiết, Player, Túi 32 ô, Ví SP, Pet và Công trình trên GridSystem.
    /// </summary>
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
        [SerializeField] private BuildingFactory _buildingFactory;
        [SerializeField] private PlayerSurvivalController _playerSurvival;
        [SerializeField] private PlayerInventoryController _playerInventory;
        [SerializeField] private PlayerCraftingController _playerCrafting;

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
            // Còn sống khi thoát game -> lưu tiến trình ván hiện tại (AC-073)
            if (!_isGameOver && _playerSurvival != null && _playerSurvival.CurrentHP > 0f)
            {
                SaveMatch(alsoWriteDawnBackup: false);
            }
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

        // ==================== LƯU TRẠNG THÁI VÁN ĐẤU ====================

        public bool SaveMatch(bool alsoWriteDawnBackup)
        {
            ResolveReferences();

            GameSaveData data = new GameSaveData
            {
                globalSP = GlobalWalletStore.CurrentSP,
                unlockedPetIds = PetLoadoutSession.GetUnlockedPetIds(),
                selectedPetId = PetLoadoutSession.SelectedPetId,
                hasActiveMatch = !_isGameOver && (_playerSurvival == null || _playerSurvival.CurrentHP > 0f),
                activeMatch = BuildMatchSnapshot()
            };

            bool ok = JsonSaveService.Save(data, alsoWriteDawnBackup);
            if (ok)
            {
                Debug.Log($"[Save] Đã lưu JSON ({data.activeMatch.buildings.Count} công trình, {data.activeMatch.inventorySlots.Count} ô túi) tại: {JsonSaveService.PrimarySavePath}");
            }
            return ok;
        }

        /// <summary>
        /// Gọi khi Game Over: xóa tiến trình ván đã thua nhưng lưu vĩnh viễn số dư SP mới & Pet đã mở khóa.
        /// </summary>
        public void ClearActiveMatchAndSaveMeta()
        {
            _isGameOver = true;
            GameSaveData metaOnly = new GameSaveData
            {
                globalSP = GlobalWalletStore.CurrentSP,
                unlockedPetIds = PetLoadoutSession.GetUnlockedPetIds(),
                selectedPetId = PetLoadoutSession.SelectedPetId,
                hasActiveMatch = false
            };

            JsonSaveService.Save(metaOnly, alsoWriteDawnBackup: true);
            Debug.Log($"[Save] Đã chốt Game Over -> Xóa tiến trình ván cũ & bảo toàn {metaOnly.globalSP} SP!");
        }

        private MatchSaveData BuildMatchSnapshot()
        {
            MatchSaveData m = new MatchSaveData();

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

                    m.inventorySlots.Add(new SlotSaveData
                    {
                        slotIndex = i,
                        itemId = slot.item.itemId,
                        quantity = slot.quantity,
                        currentDurability = slot.currentDurability
                    });
                }
            }

            // Lưu toàn bộ công trình đang tồn tại trong Scene (cả công trình xây bằng Factory lẫn đặt sẵn)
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
                }
                else if (b is WaterPurifierBuilding purifier && purifier.Model != null)
                {
                    bd.purifierPendingInput = purifier.Model.PendingInputCount;
                    bd.purifierCompletedOutput = purifier.Model.CompletedOutputCount;
                    bd.purifierTimer = purifier.Model.CurrentTimer;
                }

                m.buildings.Add(bd);
            }

            return m;
        }

        // ==================== KHÔI PHỤC TRẠNG THÁI VÁN ĐẤU ====================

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

            // 1. Khôi phục Ngày/Giờ & Thời tiết
            _timeManager?.RestoreState(m.currentDay, m.timeInHours);
            _weatherManager?.RestoreState(m.weatherState, m.daysUntilNextRain, m.remainingRainSeconds);

            // 2. Khôi phục vị trí & 5 chỉ số Player
            if (_playerSurvival != null)
            {
                Vector3 pos = new Vector3(m.playerX, m.playerY, 0f);
                _playerSurvival.transform.position = pos;
                Rigidbody2D rb = _playerSurvival.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    rb.position = new Vector2(m.playerX, m.playerY);
                    rb.linearVelocity = Vector2.zero;
                }

                _playerSurvival.RestoreSurvivalStats(
                    m.currentHP, m.currentHunger, m.currentThirst, m.currentTemperature, m.currentHygiene);
            }

            // 3. Khôi phục Túi 32 ô & ô Hotbar đang chọn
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
                        inv.SetSlotDirect(s.slotIndex, item, s.quantity, s.currentDurability);
                    }
                }

                inv.RestoreSelectedHotbar(m.selectedHotbarIndex);
            }

            // 4. Dọn sạch công trình mặc định trong Scene rồi dựng lại nguyên vẹn căn cứ đã lưu
            RestoreAllBuildings(m.buildings);

            Debug.Log($"[Load] Khôi phục thành công Ngày {m.currentDay} ({m.buildings.Count} công trình, {m.inventorySlots.Count} ô túi)!");
            return true;
        }

        private void RestoreAllBuildings(List<BuildingSaveData> savedBuildings)
        {
            if (_gridSystem == null || _buildingFactory == null || _saveCatalog == null) return;

            // Tắt ngay lập tức & hủy toàn bộ công trình đang có trong Scene để tránh trùng va chạm trong cùng frame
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
                    campfire.SetLit(bd.isCampfireLit);
                }
                else if (spawned is WaterPurifierBuilding purifier && purifier.Model != null)
                {
                    purifier.Model.RestoreState(bd.purifierPendingInput, bd.purifierCompletedOutput, bd.purifierTimer);
                }
            }
        }

        private void ResolveReferences()
        {
            if (_timeManager == null) _timeManager = FindFirstObjectByType<TimeManager>();
            if (_weatherManager == null) _weatherManager = FindFirstObjectByType<WeatherManager>();
            if (_gridSystem == null) _gridSystem = FindFirstObjectByType<GridSystem>();
            if (_buildingFactory == null) _buildingFactory = FindFirstObjectByType<BuildingFactory>();
            if (_playerSurvival == null) _playerSurvival = FindFirstObjectByType<PlayerSurvivalController>();
            if (_playerInventory == null) _playerInventory = FindFirstObjectByType<PlayerInventoryController>();
            if (_playerCrafting == null) _playerCrafting = FindFirstObjectByType<PlayerCraftingController>();
        }

#if UNITY_EDITOR
        [ContextMenu("Test: Lưu tay ngay lập tức (JSON)")]
        private void DebugManualSave() => SaveMatch(alsoWriteDawnBackup: true);

        [ContextMenu("Test: In đường dẫn thư mục chứa file JSON")]
        private void DebugPrintSavePath() => Debug.Log($"[SavePath] {Application.persistentDataPath}");
#endif
    }
}