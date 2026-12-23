using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Enemies;
using SurvivalGame.Systems.Grid;
using SurvivalGame.Systems.Time;

namespace SurvivalGame.Systems.Wave
{
    /// <summary>
    /// Điều phối đợt tấn công đêm theo đúng công thức FS-23 (3 đợt: 22:00 / 00:30 / 03:00):
    /// N = 2 + 2*(X-1), W = min(3, X), phần dư dồn vào đợt cuối, đệm 60s thực trước 05:00.
    /// Tránh spawn trên Hồ nước, Đồi, Biển, vật cản & vùng bo kín BFS; tiêu diệt tức thì khi Bình minh.
    /// </summary>
    public class NightWaveSpawner : MonoBehaviour
    {
        [Header("Cấu hình Flyweight (Bắt buộc)")]
        [SerializeField] private WaveConfigSO _waveConfig;

        [Header("Tham chiếu Hệ thống")]
        [SerializeField] private TimeManager _timeManager;
        [SerializeField] private Transform _playerTransform;
        [SerializeField] private GridSystem _gridSystem;
        [SerializeField] private TerritoryFloodFill _territoryFloodFill;

        [Header("Chống Spawn trên Hồ & Vật cản")]
        [SerializeField] private Tilemap _waterTilemap;
        [SerializeField] private LayerMask _blockedSpawnMask;

        [Header("Theo dõi Runtime (Chỉ đọc)")]
        [SerializeField] private bool _debugIsNightWaveActive;
        [SerializeField] private int _debugCurrentSubWave;
        [SerializeField] private int _debugTotalSubWaves;
        [SerializeField] private int _debugUnlockedToSpawn;
        [SerializeField] private int _debugSpawnedCount;
        [SerializeField] private int _debugTotalToSpawn;
        [SerializeField] private int _debugAliveCount;

        public WaveStateModel Model { get; private set; }

        private readonly List<BaseZombie> _activeZombies = new List<BaseZombie>();
        private HashSet<Vector2Int> _cachedEnclosedCells = new HashSet<Vector2Int>();
        private int[] _subWaveCounts = new int[0];
        private float[] _subWaveOffsetsFromNightStart = new float[0];
        private int _nextSubWaveIndex;
        private float _nightStartHour = 22f;
        private float _nightDurationHours = 7f;
        private float _spawnTimer;
        private bool _isBurningBySunlight;

        private void Awake()
        {
            Model = new WaveStateModel();
        }

        private void Start()
        {
            PrewarmZombiePools();
        }

        private void OnEnable()
        {
            GameEvents.OnTimePhaseChanged += HandleTimePhaseChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnTimePhaseChanged -= HandleTimePhaseChanged;
        }

        private void Update()
        {
            if (_waveConfig == null) return;

            CheckAndTriggerScheduledSubWaves();

            if (Model.HasRemainingToSpawn && _activeZombies.Count < _waveConfig.maxActiveZombies)
            {
                _spawnTimer -= UnityEngine.Time.deltaTime;
                if (_spawnTimer <= 0f)
                {
                    _spawnTimer = _waveConfig.spawnIntervalSeconds;
                    TrySpawnOneZombie();
                }
            }

            if (_isBurningBySunlight && _activeZombies.Count > 0)
            {
                ApplySunlightBurn(UnityEngine.Time.deltaTime);
            }

            SyncDebugFields();
        }

        private void PrewarmZombiePools()
        {
            if (_waveConfig == null || ObjectPoolManager.Instance == null) return;

            foreach (ZombieSpawnEntry entry in _waveConfig.zombiePool)
            {
                if (entry.prefab != null && entry.prewarmCount > 0 && !string.IsNullOrEmpty(entry.poolKey))
                    ObjectPoolManager.Instance.Prewarm(entry.poolKey, entry.prefab, entry.prewarmCount);
            }
        }

        private void HandleTimePhaseChanged(TimePhase phase)
        {
            if (_waveConfig == null) return;

            if (phase == TimePhase.Night)
                StartNightWave();
            else if (phase == TimePhase.Dawn || phase == TimePhase.Day)
                EndNightWave();
        }

        private void StartNightWave()
        {
            int currentDay = _timeManager != null ? _timeManager.CurrentDay : 1;
            int totalZombies = _waveConfig.GetTotalZombiesForDay(currentDay);

            _subWaveCounts = _waveConfig.GetSubWaveCountsForDay(currentDay);
            _nightStartHour = (_waveConfig.subWaveHours != null && _waveConfig.subWaveHours.Length > 0)
                ? _waveConfig.subWaveHours[0]
                : 22f;
            _nightDurationHours = Mathf.Repeat(5f - _nightStartHour, 24f);
            if (_nightDurationHours <= 0.1f) _nightDurationHours = 7f;

            _subWaveOffsetsFromNightStart = new float[_subWaveCounts.Length];
            for (int i = 0; i < _subWaveCounts.Length; i++)
            {
                float waveHour = (_waveConfig.subWaveHours != null && _waveConfig.subWaveHours.Length > 0)
                    ? _waveConfig.subWaveHours[Mathf.Min(i, _waveConfig.subWaveHours.Length - 1)]
                    : _nightStartHour;

                _subWaveOffsetsFromNightStart[i] = Mathf.Repeat(waveHour - _nightStartHour, 24f);
            }

            _isBurningBySunlight = false;
            _spawnTimer = 0f;
            _nextSubWaveIndex = 0;
            RefreshEnclosedTerritoryCache();

            // Mở khóa ngay các đợt đã tới giờ (VD: đúng 22:00 mở Đợt 1; nếu Load/nhảy tới 00:35 mở cả Đợt 1 & 2)
            float elapsed = _timeManager != null
                ? Mathf.Repeat(_timeManager.TimeInHours - _nightStartHour, 24f)
                : 0f;
            if (elapsed > _nightDurationHours) elapsed = 0f;

            int initialUnlocked = 0;
            while (_nextSubWaveIndex < _subWaveCounts.Length && elapsed >= _subWaveOffsetsFromNightStart[_nextSubWaveIndex])
            {
                initialUnlocked += _subWaveCounts[_nextSubWaveIndex];
                _nextSubWaveIndex++;
            }

            Model.StartWave(currentDay, totalZombies, initialUnlocked);
            SyncDebugFields();

            string breakdown = string.Join(", ", _subWaveCounts);
            Debug.Log($"[WaveSpawner] Đêm Ngày {currentDay} — Tổng N={totalZombies} ({_subWaveCounts.Length} đợt: [{breakdown}]) | Đã mở Đợt 1..{_nextSubWaveIndex}: {initialUnlocked} Zombie.");
        }

        private void CheckAndTriggerScheduledSubWaves()
        {
            if (!_waveConfig.useScheduledNightWaves || !Model.IsWaveActive || _timeManager == null)
                return;

            if (_nextSubWaveIndex >= _subWaveCounts.Length)
                return;

            float elapsed = Mathf.Repeat(_timeManager.TimeInHours - _nightStartHour, 24f);
            if (elapsed >= _nightDurationHours) return;

            while (_nextSubWaveIndex < _subWaveCounts.Length && elapsed >= _subWaveOffsetsFromNightStart[_nextSubWaveIndex])
            {
                int countToAdd = _subWaveCounts[_nextSubWaveIndex];
                _nextSubWaveIndex++;
                _spawnTimer = 0f;
                RefreshEnclosedTerritoryCache();

                Model.UnlockAdditionalSpawns(countToAdd);
                Debug.Log($"[WaveSpawner] Đêm Ngày {Model.CurrentNightDay} — Kích hoạt Đợt {_nextSubWaveIndex}/{_subWaveCounts.Length} (+{countToAdd} Zombie) lúc {_timeManager.TimeInHours:0.00}h!");
            }
        }

        private void EndNightWave()
        {
            Model.StopWave();
            _nextSubWaveIndex = 0;

            if (_waveConfig.dawnCleanupMode == DawnCleanupMode.InstantSunlightKill)
            {
                KillAllActiveZombiesBySunlight();
                SyncDebugFields();
                return;
            }

            if (_activeZombies.Count == 0)
            {
                _isBurningBySunlight = false;
                SyncDebugFields();
                return;
            }

            if (_waveConfig.dawnCleanupMode == DawnCleanupMode.DespawnImmediately)
            {
                Debug.Log($"[WaveSpawner] Trời sáng — Thu hồi ngay {_activeZombies.Count} Zombie còn lại về Pool.");
                DespawnAllActiveZombies();
            }
            else
            {
                _isBurningBySunlight = true;
                Debug.Log($"[WaveSpawner] Trời sáng — Bắt đầu đốt nắng {_activeZombies.Count} Zombie còn lại!");
            }

            SyncDebugFields();
        }

        private void KillAllActiveZombiesBySunlight()
        {
            int killedCount = 0;

            for (int i = _activeZombies.Count - 1; i >= 0; i--)
            {
                BaseZombie z = _activeZombies[i];
                if (z == null || z.IsDead || !z.gameObject.activeInHierarchy)
                {
                    _activeZombies.RemoveAt(i);
                    continue;
                }

                z.KillBySunlightImmediately();
                killedCount++;
            }

            BaseZombie[] strayZombies = FindObjectsByType<BaseZombie>(FindObjectsSortMode.None);
            for (int i = 0; i < strayZombies.Length; i++)
            {
                BaseZombie z = strayZombies[i];
                if (z == null || z.IsDead || !z.gameObject.activeInHierarchy) continue;

                z.KillBySunlightImmediately();
                killedCount++;
            }

            _isBurningBySunlight = false;
            if (killedCount > 0)
            {
                Debug.Log($"[WaveSpawner] Trời sáng — Ánh sáng mặt trời đã tiêu diệt ngay lập tức {killedCount} Zombie (0 SP, 0 rơi đồ)!");
            }
        }

        private void TrySpawnOneZombie()
        {
            if (_playerTransform == null || ObjectPoolManager.Instance == null) return;

            ZombieSpawnEntry entry = PickRandomZombieEntry();
            if (entry == null || entry.prefab == null) return;

            if (!TryGetValidSpawnPosition(out Vector3 spawnPos)) return;

            GameObject obj = ObjectPoolManager.Instance.Spawn(entry.poolKey, entry.prefab, spawnPos, Quaternion.identity);
            if (obj == null) return;

            if (obj.TryGetComponent(out BaseZombie zombie))
            {
                zombie.OnZombieDied -= HandleZombieDied;
                zombie.OnZombieDied += HandleZombieDied;
                zombie.ResetState(entry.stats, entry.poolKey, _playerTransform);

                _activeZombies.Add(zombie);
                Model.RegisterSpawned();
            }
        }

        private ZombieSpawnEntry PickRandomZombieEntry()
        {
            int currentDay = Model.CurrentNightDay;
            int totalWeight = 0;

            foreach (ZombieSpawnEntry entry in _waveConfig.zombiePool)
            {
                if (entry.prefab != null && currentDay >= entry.minDayToAppear)
                    totalWeight += entry.spawnWeight;
            }

            if (totalWeight <= 0) return null;

            int roll = Random.Range(0, totalWeight);
            int cumulative = 0;

            foreach (ZombieSpawnEntry entry in _waveConfig.zombiePool)
            {
                if (entry.prefab == null || currentDay < entry.minDayToAppear) continue;

                cumulative += entry.spawnWeight;
                if (roll < cumulative)
                    return entry;
            }

            return null;
        }

        private bool TryGetValidSpawnPosition(out Vector3 result)
        {
            Vector2 center = _playerTransform.position;

            for (int i = 0; i < _waveConfig.maxSpawnPositionAttempts; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float radius = Random.Range(_waveConfig.minSpawnRadius, _waveConfig.maxSpawnRadius);
                Vector2 candidate = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                Vector3 candidatePos = new Vector3(candidate.x, candidate.y, 0f);

                if (_gridSystem != null && _gridSystem.IsBlockedTerrainAtWorldPos(candidatePos))
                    continue;

                if (_waterTilemap != null)
                {
                    Vector3Int waterCell = _waterTilemap.WorldToCell(candidatePos);
                    if (_waterTilemap.HasTile(waterCell))
                        continue;
                }

                if (_blockedSpawnMask.value != 0)
                {
                    Collider2D overlap = Physics2D.OverlapCircle(
                        candidate,
                        _waveConfig.spawnClearanceRadius,
                        _blockedSpawnMask);

                    if (overlap != null)
                        continue;
                }

                if (_gridSystem != null && _cachedEnclosedCells.Count > 0)
                {
                    Vector2Int cell = _gridSystem.WorldToCell(candidate);
                    if (_cachedEnclosedCells.Contains(cell))
                        continue;
                }

                result = candidatePos;
                return true;
            }

            result = Vector3.zero;
            return false;
        }

        private void RefreshEnclosedTerritoryCache()
        {
            _cachedEnclosedCells.Clear();
            if (_territoryFloodFill == null || _gridSystem == null || _playerTransform == null) return;

            Vector2Int playerCell = _gridSystem.WorldToCell(_playerTransform.position);
            if (_territoryFloodFill.CheckEnclosure(playerCell, out HashSet<Vector2Int> enclosed))
                _cachedEnclosedCells = enclosed;
        }

        private void HandleZombieDied(BaseZombie zombie)
        {
            if (zombie == null) return;
            zombie.OnZombieDied -= HandleZombieDied;
            _activeZombies.Remove(zombie);
            Model.RegisterZombieRemoved();

            if (_activeZombies.Count == 0)
                _isBurningBySunlight = false;
        }

        private void ApplySunlightBurn(float deltaTime)
        {
            float burnDmg = _waveConfig.sunlightBurnDamagePerSecond * deltaTime;

            for (int i = _activeZombies.Count - 1; i >= 0; i--)
            {
                BaseZombie z = _activeZombies[i];
                if (z == null || z.IsDead || !z.gameObject.activeInHierarchy)
                {
                    _activeZombies.RemoveAt(i);
                    continue;
                }

                z.TakeSunlightDamage(burnDmg);
            }
        }

        private void DespawnAllActiveZombies()
        {
            for (int i = _activeZombies.Count - 1; i >= 0; i--)
            {
                BaseZombie z = _activeZombies[i];
                if (z == null) continue;

                z.OnZombieDied -= HandleZombieDied;
                z.ReturnToPool();
                Model.RegisterZombieRemoved();
            }

            _activeZombies.Clear();
            _isBurningBySunlight = false;
        }

        private void SyncDebugFields()
        {
            if (Model == null) return;
            _debugIsNightWaveActive = Model.IsWaveActive;
            _debugCurrentSubWave = _nextSubWaveIndex;
            _debugTotalSubWaves = _subWaveCounts != null ? _subWaveCounts.Length : 0;
            _debugUnlockedToSpawn = Model.UnlockedToSpawn;
            _debugSpawnedCount = Model.SpawnedCount;
            _debugTotalToSpawn = Model.TotalToSpawn;
            _debugAliveCount = Model.AliveCount;
        }

#if UNITY_EDITOR
        [ContextMenu("Test: Kích hoạt Đợt tấn công Đêm ngay")]
        private void DebugForceStartNightWave() => StartNightWave();

        [ContextMenu("Test: Kết thúc Đêm (Bình minh) ngay")]
        private void DebugForceEndNightWave() => EndNightWave();
#endif
    }
}