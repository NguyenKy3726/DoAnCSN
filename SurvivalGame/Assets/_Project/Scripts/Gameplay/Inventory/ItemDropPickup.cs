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

        private static float _nextFullBagToastTime;

        private ItemDataSO _itemData;
        private int _amount;
        private int _savedDurability = -1;
        private float _savedBuildingHpRatio = 1f;
        private bool _savedCampfireUnlit;
        private float _spawnTimer;
        private Transform _playerTarget;
        private bool _isForceMagnetized;

        public void Initialize(
            ItemDataSO itemData,
            int amount,
            Transform playerTarget,
            int savedDurability = -1,
            float savedBuildingHpRatio = 1f,
            bool savedCampfireUnlit = false)
        {
            _itemData = itemData;
            _amount = amount;
            _playerTarget = playerTarget;
            _savedDurability = savedDurability;
            _savedBuildingHpRatio = Mathf.Clamp(savedBuildingHpRatio, 0.01f, 1f);
            _savedCampfireUnlit = savedCampfireUnlit;
            _spawnTimer = 0f;
            _isForceMagnetized = false;

            if (_iconRenderer != null && itemData != null && itemData.icon != null)
                _iconRenderer.sprite = itemData.icon;
        }

        private void Update()
        {
            _spawnTimer += Time.deltaTime;
            if (!_isForceMagnetized && _spawnTimer < _pickupDelay) return;
            if (_playerTarget == null) return;

            float dist = Vector2.Distance(transform.position, _playerTarget.position);
            if (_isForceMagnetized || dist <= _magnetRadius)
            {
                float speed = _isForceMagnetized ? _flySpeed * 1.6f : _flySpeed;
                transform.position = Vector2.MoveTowards(transform.position, _playerTarget.position, speed * Time.deltaTime);

                if (dist <= 0.35f)
                    Collect();
            }
        }

        public void AttractTo(Transform target)
        {
            if (target == null) return;
            _playerTarget = target;
            _isForceMagnetized = true;
        }

        private void Collect()
        {
            int pickedAmount = _amount;
            string itemName = _itemData != null ? _itemData.displayName : "Vật phẩm";
            Vector3 feedbackPos = _playerTarget != null ? _playerTarget.position : transform.position;

            if (_playerTarget != null && _playerTarget.TryGetComponent(out PlayerInventoryController inventory))
            {
                int leftover = inventory.Model.AddItem(
                    _itemData,
                    _amount,
                    _savedDurability,
                    _savedBuildingHpRatio,
                    _savedCampfireUnlit);

                pickedAmount = _amount - leftover;
                if (pickedAmount <= 0)
                {
                    if (Time.time >= _nextFullBagToastTime)
                    {
                        _nextFullBagToastTime = Time.time + 1.8f;
                        GameEvents.RaiseHudToast("Hòm đồ đã đầy!", isWarning: true);
                    }
                    return;
                }

                if (leftover > 0)
                {
                    _amount = leftover;
                    GameEvents.RaiseItemPickedUp(itemName, pickedAmount, feedbackPos);
                    if (Time.time >= _nextFullBagToastTime)
                    {
                        _nextFullBagToastTime = Time.time + 1.8f;
                        GameEvents.RaiseHudToast("Hòm đồ đã đầy!", isWarning: true);
                    }
                    Debug.Log($"[Pickup] Đã nhặt một phần: +{pickedAmount} {itemName} (còn dư {leftover} trên đất)");
                    return;
                }
            }

            GameEvents.RaiseItemPickedUp(itemName, pickedAmount, feedbackPos);
            Debug.Log($"[Pickup] Đã nạp vào túi: +{pickedAmount} {itemName}");

            if (ObjectPoolManager.Instance != null)
                ObjectPoolManager.Instance.Despawn(PoolKey, gameObject);
            else
                gameObject.SetActive(false);
        }
    }
}