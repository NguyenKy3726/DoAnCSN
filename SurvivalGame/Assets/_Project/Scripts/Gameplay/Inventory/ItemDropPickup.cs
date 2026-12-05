using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;

namespace SurvivalGame.Gameplay.Inventory
{
    public class ItemDropPickup : MonoBehaviour
    {
        public const string PoolKey = "ItemDrop";

        [SerializeField] private SpriteRenderer _iconRenderer;
        [SerializeField] private float _pickupDelay = 0.35f;
        [SerializeField] private float _magnetRadius = 2.5f;
        [SerializeField] private float _flySpeed = 8f;

        private ItemDataSO _itemData;
        private int _amount;
        private float _spawnTimer;
        private Transform _playerTarget;

        public void Initialize(ItemDataSO itemData, int amount, Transform playerTarget)
        {
            _itemData = itemData;
            _amount = amount;
            _playerTarget = playerTarget;
            _spawnTimer = 0f;

            if (_iconRenderer != null && itemData != null && itemData.icon != null)
            {
                _iconRenderer.sprite = itemData.icon;
            }
        }

        private void Update()
        {
            _spawnTimer += Time.deltaTime;
            if (_spawnTimer < _pickupDelay || _playerTarget == null) return;

            float dist = Vector2.Distance(transform.position, _playerTarget.position);
            if (dist <= _magnetRadius)
            {
                transform.position = Vector2.MoveTowards(transform.position, _playerTarget.position, _flySpeed * Time.deltaTime);

                if (dist <= 0.35f)
                {
                    Collect();
                }
            }
        }

        private void Collect()
        {
            string itemName = _itemData != null ? _itemData.displayName : "Vật phẩm";
            // Bước 6 sẽ nối trực tiếp vào InventoryModel.AddItem(_itemData, _amount)
            Debug.Log($"[Pickup] +{_amount} {itemName}");

            if (ObjectPoolManager.Instance != null)
                ObjectPoolManager.Instance.Despawn(PoolKey, gameObject);
            else
                gameObject.SetActive(false);
        }
    }
}