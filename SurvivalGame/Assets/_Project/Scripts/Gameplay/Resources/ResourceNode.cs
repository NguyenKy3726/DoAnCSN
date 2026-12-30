using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;

namespace SurvivalGame.Gameplay.Resources
{
    public class ResourceNode : MonoBehaviour, IDamageable
    {
        private static readonly HashSet<ResourceNode> _allNodes = new HashSet<ResourceNode>();
        public static IReadOnlyCollection<ResourceNode> AllNodes => _allNodes;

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

        public ResourceNodeDataSO NodeData => _nodeData;
        public float CurrentHP { get; private set; }
        public float MaxHP => _nodeData != null ? _nodeData.maxHP : 100f;
        public bool IsDepleted => CurrentHP <= 0f || !gameObject.activeSelf;

        private void Awake()
        {
            if (_visualTransform == null) _visualTransform = transform;
            _originalVisualPos = _visualTransform.localPosition;
            CurrentHP = MaxHP;

            _allNodes.Add(this);
        }

        private void OnDestroy()
        {
            _allNodes.Remove(this);
        }

        /// <summary>
        /// Mọc lại mỏ tài nguyên tại tọa độ mới (đã căn tâm ô lưới 1x1) sau cơn mưa.
        /// Cập nhật lại _originalVisualPos để hiệu ứng rung không kéo vật thể về vị trí cũ.
        /// </summary>
        public void RespawnAt(Vector3 newWorldPosition)
        {
            if (_shakeRoutine != null)
            {
                StopCoroutine(_shakeRoutine);
                _shakeRoutine = null;
            }

            newWorldPosition.z = 0f;
            transform.position = newWorldPosition;

            if (_visualTransform == null) _visualTransform = transform;
            _originalVisualPos = _visualTransform.localPosition;

            CurrentHP = MaxHP;
            gameObject.SetActive(true);
        }

        /// <summary>
        /// Hồi đầy HP cho mỏ tài nguyên vẫn đang đứng (bị đánh dở trước khi mưa).
        /// </summary>
        public void RestoreFullHpInPlace()
        {
            if (IsDepleted) return;
            CurrentHP = MaxHP;
        }

        public float GetHpRatio()
        {
            return MaxHP > 0f ? Mathf.Clamp01(CurrentHP / MaxHP) : 1f;
        }

        /// <summary>
        /// Khôi phục chính xác vị trí và trạng thái còn/cạn của mỏ tài nguyên từ file lưu JSON.
        /// </summary>
        public void RestoreSavedState(Vector3 savedWorldPosition, bool depleted, float hpRatio)
        {
            if (_shakeRoutine != null)
            {
                StopCoroutine(_shakeRoutine);
                _shakeRoutine = null;
            }

            savedWorldPosition.z = 0f;
            transform.position = savedWorldPosition;

            if (_visualTransform == null) _visualTransform = transform;
            _originalVisualPos = _visualTransform.localPosition;

            _allNodes.Add(this);

            if (depleted)
            {
                CurrentHP = 0f;
                if (gameObject.activeSelf)
                    gameObject.SetActive(false);
            }
            else
            {
                CurrentHP = Mathf.Clamp(MaxHP * Mathf.Clamp(hpRatio, 0.01f, 1f), 1f, MaxHP);
                if (!gameObject.activeSelf)
                    gameObject.SetActive(true);
            }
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
            float rawDamage = (info.ToolUsed == _nodeData.preferredTool) ? info.Amount : baseStrength;

            float miningMult = 1f;
            if (info.IsPlayerAttack && info.Attacker != null && info.Attacker.TryGetComponent(out PlayerCharacterController charCtrl))
            {
                miningMult = charCtrl.ResourceMiningDamageMultiplier;
            }

            float finalDamage = rawDamage * miningMult;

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
            _shakeRoutine = null;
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