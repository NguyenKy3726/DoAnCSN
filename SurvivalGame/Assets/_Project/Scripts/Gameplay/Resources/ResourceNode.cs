using System.Collections;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;

namespace SurvivalGame.Gameplay.Resources
{
    public class ResourceNode : MonoBehaviour, IDamageable
    {
        [Header("Dữ liệu Flyweight")]
        [SerializeField] private ResourceNodeDataSO _nodeData;
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private GameObject _itemDropPrefab;

        [Header("Hiệu ứng rung khi trúng đòn")]
        [SerializeField] private Transform _visualTransform;
        [SerializeField] private float _shakeDuration = 0.1f;
        [SerializeField] private float _shakeMagnitude = 0.08f;

        private Vector3 _originalVisualPos;
        private Coroutine _shakeRoutine;

        public float CurrentHP { get; private set; }
        public float MaxHP => _nodeData != null ? _nodeData.maxHP : 100f;

        private void Awake()
        {
            if (_visualTransform == null) _visualTransform = transform;
            _originalVisualPos = _visualTransform.localPosition;
            CurrentHP = MaxHP;
            GameEvents.OnRainEnded += HandleRainEnded;
        }
        private void OnDestroy()
        {
            GameEvents.OnRainEnded -= HandleRainEnded;
        }

        private void HandleRainEnded()
        {
            if (_nodeData == null || !_nodeData.respawnAfterRain) return;
            CurrentHP = MaxHP;
            gameObject.SetActive(true);
        }
        public void TakeDamage(DamageInfo info)
        {
            if (info.IsPlayerAttack && CurrentHP > 0f)
            {
                GameEvents.RaisePlayerMinedResource(this);
            }
            if (CurrentHP <= 0f || _nodeData == null) return;

            // Đúng công cụ -> nhận full lực; Sai công cụ -> hạ về lực tay không (20)
            float baseStrength = _worldConfig != null ? _worldConfig.playerBaseStrength : 20f;
            float finalDamage = (info.ToolUsed == _nodeData.preferredTool) ? info.Amount : baseStrength;

            CurrentHP = Mathf.Max(0f, CurrentHP - finalDamage);
            Debug.Log($"[Resource] {_nodeData.displayName} chịu {finalDamage} DMG (HP: {CurrentHP}/{MaxHP})");

            TriggerShake();
            VfxEvents.Raise(VfxType.ResourceHit, transform.position, 1f);
            if (CurrentHP <= 0f)
            {
                HandleDepleted(info.Attacker != null ? info.Attacker.transform : null);
            }
        }

        private void TriggerShake()
        {
            if (_shakeRoutine != null) StopCoroutine(_shakeRoutine);
            _shakeRoutine = StartCoroutine(ShakeCoroutine());
        }

        private IEnumerator ShakeCoroutine()
        {
            float elapsed = 0f;
            while (elapsed < _shakeDuration)
            {
                Vector2 offset = Random.insideUnitCircle * _shakeMagnitude;
                _visualTransform.localPosition = _originalVisualPos + (Vector3)offset;
                elapsed += Time.deltaTime;
                yield return null;
            }
            _visualTransform.localPosition = _originalVisualPos;
        }

        private void HandleDepleted(Transform collector)
        {
            VfxEvents.Raise(VfxType.ResourceDepleted, transform.position, 1.2f);
            SpawnDrop(_nodeData.primaryDropItem, _nodeData.primaryDropAmount, collector);

            if (_nodeData.bonusDropItem != null && Random.value <= _nodeData.bonusDropChance)
            {
                SpawnDrop(_nodeData.bonusDropItem, 1, collector);
            }

            gameObject.SetActive(false);
        }

        private void SpawnDrop(ItemDataSO item, int amount, Transform collector)
        {
            if (item == null || amount <= 0 || _itemDropPrefab == null) return;

            Vector3 spawnPos = transform.position + (Vector3)(Random.insideUnitCircle * 0.45f);
            GameObject dropObj = ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance.Spawn(ItemDropPickup.PoolKey, _itemDropPrefab, spawnPos, Quaternion.identity)
                : Instantiate(_itemDropPrefab, spawnPos, Quaternion.identity);

            if (dropObj.TryGetComponent(out ItemDropPickup pickup))
            {
                pickup.Initialize(item, amount, collector);
            }
        }
    }
}