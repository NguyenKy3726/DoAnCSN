using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;

namespace SurvivalGame.Systems.Vfx
{
    /// <summary>
    /// Điều phối toàn bộ hiệu ứng hình ảnh thông qua VfxEvents và ObjectPoolManager.
    /// </summary>
    public class VfxManager : MonoBehaviour
    {
        [Header("Cấu hình Flyweight (Bắt buộc)")]
        [SerializeField] private VfxConfigSO _vfxConfig;

        private readonly Dictionary<VfxType, VfxEntry> _lookup = new Dictionary<VfxType, VfxEntry>();

        private void Awake()
        {
            BuildLookup();
        }

        private void Start()
        {
            PrewarmAll();
        }

        private void OnEnable()
        {
            VfxEvents.OnVfxRequested += HandleVfxRequested;
        }

        private void OnDisable()
        {
            VfxEvents.OnVfxRequested -= HandleVfxRequested;
        }

        private void BuildLookup()
        {
            _lookup.Clear();
            if (_vfxConfig == null) return;

            foreach (VfxEntry entry in _vfxConfig.entries)
            {
                if (entry == null || entry.prefab == null) continue;
                _lookup[entry.type] = entry;
            }
        }

        private void PrewarmAll()
        {
            if (ObjectPoolManager.Instance == null || _vfxConfig == null) return;

            foreach (VfxEntry entry in _vfxConfig.entries)
            {
                if (entry == null || entry.prefab == null || entry.prewarmCount <= 0) continue;
                if (string.IsNullOrEmpty(entry.poolKey)) continue;

                ObjectPoolManager.Instance.Prewarm(entry.poolKey, entry.prefab, entry.prewarmCount);
            }
        }

        private void HandleVfxRequested(VfxType type, Vector3 worldPos, float scaleMultiplier)
        {
            if (ObjectPoolManager.Instance == null) return;
            if (!_lookup.TryGetValue(type, out VfxEntry entry) || entry.prefab == null) return;

            worldPos.z = 0f;
            GameObject obj = ObjectPoolManager.Instance.Spawn(entry.poolKey, entry.prefab, worldPos, Quaternion.identity);
            if (obj == null) return;

            if (obj.TryGetComponent(out PooledVfx pooledVfx))
            {
                pooledVfx.Play(entry.poolKey, scaleMultiplier, entry.fallbackLifetime);
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Test: Bắn thử 6 VFX xung quanh gốc (0,0)")]
        private void DebugPlayAllVfx()
        {
            Transform anchor = GameObject.Find("Player")?.transform;
            Vector3 center = anchor != null ? anchor.position : Vector3.zero;
            center.z = 0f;

            VfxEvents.Raise(VfxType.CannonExplosion, center + new Vector3(-2f, 1.5f, 0f), 1.2f);
            VfxEvents.Raise(VfxType.ElectricSpark, center + new Vector3(0f, 1.5f, 0f), 1f);
            VfxEvents.Raise(VfxType.ResourceHit, center + new Vector3(2f, 1.5f, 0f), 1f);
            VfxEvents.Raise(VfxType.ResourceDepleted, center + new Vector3(-2f, -1.5f, 0f), 1.2f);
            VfxEvents.Raise(VfxType.ZombieHit, center + new Vector3(0f, -1.5f, 0f), 1f);
            VfxEvents.Raise(VfxType.ZombieDeath, center + new Vector3(2f, -1.5f, 0f), 1.2f);
        }
#endif
    }
}