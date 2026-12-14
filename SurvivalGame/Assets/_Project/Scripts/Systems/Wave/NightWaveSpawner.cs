using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Enemies;
using SurvivalGame.Systems.Grid;
using SurvivalGame.Systems.Time;

namespace SurvivalGame.Systems.Wave
{
    /// <summary>
    /// Điều phối đợt tấn công đêm: lắng nghe GameEvents.OnTimePhaseChanged,
    /// spawn Zombie qua ObjectPoolManager và dọn dẹp khi sang Bình minh/Ban ngày.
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

        [Header("Theo dõi Runtime (Chỉ đọc)")]
        [SerializeField] private bool _debugIsNightWaveActive;
        [SerializeField] private int _debugSpawnedCount;
        [SerializeField] private int _debugTotalToSpawn;
        [SerializeField] private int _debugAliveCount;

        public WaveStateModel Model { get; private set; }

        private readonly List<BaseZombie> _activeZombies = new List<BaseZombie>();
        private HashSet<Vector2Int> _cachedEnclosedCells = new HashSet<Vector2Int>();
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

            // 1. Đang trong đợt tấn công ban đêm -> spawn theo nhịp
            if (Model.HasRemainingToSpawn && _activeZombies.Count < _waveConfig.maxActiveZombies)
            {
                _spawnTimer -= UnityEngine.Time.deltaTime;
                if (_spawnTimer <= 0f)
                {
                    _spawnTimer = _waveConfig.spawnIntervalSeconds;
                    TrySpawnOneZombie();
                }
            }

            // 2. Xử lý cháy nắng khi sang Bình minh / Ban ngày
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
                {
                    ObjectPoolManager.Instance.Prewarm(entry.poolKey, entry.prefab, entry.prewarmCount);
                }
            }
        }

        private void HandleTimePhaseChanged(TimePhase phase)
        {
            if (_waveConfig == null) return;

            if (phase == TimePhase.Night)
            {
                StartNightWave();
            }
            else if (phase == TimePhase.Dawn || phase == TimePhase.Day)
            {
                EndNightWave();
            }
        }

        private void StartNightWave()
        {
            int currentDay = _timeManager != null ? _timeManager.CurrentDay : 1;
            int totalZombies = _waveConfig.GetTotalZombiesForDay(currentDay);

            _isBurningBySunlight = false;
            _spawnTimer = 0f;
            RefreshEnclosedTerritoryCache();

            Model.StartWave(currentDay, totalZombies);
            SyncDebugFields();

            Debug.Log($"[WaveSpawner] Bắt đầu Đêm Ngày {currentDay} — Tổng mục tiêu spawn: {totalZombies} Zombie!");
        }

        private void EndNightWave()
        {
            Model.StopWave();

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

                // Tránh spawn vào bên trong vùng lãnh thổ đã bo kín
                if (_gridSystem != null && _cachedEnclosedCells.Count > 0)
                {
                    Vector2Int cell = _gridSystem.WorldToCell(candidate);
                    if (_cachedEnclosedCells.Contains(cell))
                        continue;
                }

                result = new Vector3(candidate.x, candidate.y, 0f);
                return true;
            }

            // Fallback nếu toàn bộ điểm thử đều trúng vùng kín
            Vector2 fallbackDir = Random.insideUnitCircle.normalized;
            Vector2 fallbackPos = center + fallbackDir * _waveConfig.maxSpawnRadius;
            result = new Vector3(fallbackPos.x, fallbackPos.y, 0f);
            return true;
        }

        private void RefreshEnclosedTerritoryCache()
        {
            _cachedEnclosedCells.Clear();
            if (_territoryFloodFill == null || _gridSystem == null || _playerTransform == null) return;

            Vector2Int playerCell = _gridSystem.WorldToCell(_playerTransform.position);
            if (_territoryFloodFill.CheckEnclosure(playerCell, out HashSet<Vector2Int> enclosed))
            {
                _cachedEnclosedCells = enclosed;
            }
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

            // Duyệt ngược để an toàn khi Zombie chết và tự gỡ khỏi list
            for (int i = _activeZombies.Count - 1; i >= 0; i--)
            {
                BaseZombie z = _activeZombies[i];
                if (z == null || z.IsDead || !z.gameObject.activeInHierarchy)
                {
                    _activeZombies.RemoveAt(i);
                    continue;
                }

                z.TakeDamage(new DamageInfo
                {
                    Amount = burnDmg,
                    IsPlayerAttack = false
                });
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