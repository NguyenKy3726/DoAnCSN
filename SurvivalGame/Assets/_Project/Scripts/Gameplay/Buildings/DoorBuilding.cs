using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Công trình Cửa căn cứ (Door_T1+):
    /// Khi BuildingDataSO.autoOpenForPlayer = true, tự động bỏ va chạm riêng với Player trong tầm doorOpenRadius,
    /// trong khi vẫn CHẶN CỨNG Zombie và giữ nguyên ô biên bo kín lãnh thổ trên GridSystem.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class DoorBuilding : BaseBuilding
    {
        [Header("Thành phần vật lý & hiển thị Cửa")]
        [SerializeField] private Collider2D _solidCollider;
        [SerializeField] private SpriteRenderer _visualRenderer;
        [SerializeField] private Color _closedColor = Color.white;
        [SerializeField] private Color _openColor = new Color(1f, 1f, 1f, 0.35f);

        private Transform _playerTransform;
        private Collider2D[] _playerColliders;
        private bool _isOpen;
        private Vector3 _closedScale = Vector3.one;

        public bool IsOpen => _isOpen;
        private float OpenRadius => _data != null ? Mathf.Max(0.5f, _data.doorOpenRadius) : 1.6f;

        private void Awake()
        {
            if (_solidCollider == null) _solidCollider = GetComponent<Collider2D>();
            if (_visualRenderer == null) _visualRenderer = GetComponentInChildren<SpriteRenderer>();
            if (_visualRenderer != null) _closedScale = _visualRenderer.transform.localScale;
        }

        public override void Initialize(
            BuildingDataSO data,
            Vector2Int cellPos,
            GridSystem gridSystem,
            WorldConfigSO worldConfig,
            float hpRatio = 1f)
        {
            base.Initialize(data, cellPos, gridSystem, worldConfig, hpRatio);
            CachePlayerReferences();
            ApplyDoorVisual(false);
        }

        protected override void Start()
        {
            base.Start();
            CachePlayerReferences();
            ApplyDoorVisual(false);
        }

        protected override void Update()
        {
            base.Update();

            if (_data == null || !_data.autoOpenForPlayer) return;

            if (_playerTransform == null)
                CachePlayerReferences();

            if (_playerTransform == null) return;

            float dist = Vector2.Distance(transform.position, _playerTransform.position);
            bool shouldOpen = dist <= OpenRadius;

            if (shouldOpen != _isOpen)
            {
                SetDoorOpen(shouldOpen);
            }
        }

        private void OnDisable()
        {
            RestorePlayerCollision();
        }

        private void OnDestroy()
        {
            RestorePlayerCollision();
        }

        private void CachePlayerReferences()
        {
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player == null) return;

            _playerTransform = player.transform;
            _playerColliders = player.GetComponentsInChildren<Collider2D>();
        }

        private void SetDoorOpen(bool open)
        {
            _isOpen = open;

            // Chỉ bỏ va chạm với riêng Player -> Zombie vẫn bị chặn cứng và phải dừng lại cắn cửa
            if (_solidCollider != null && _playerColliders != null)
            {
                for (int i = 0; i < _playerColliders.Length; i++)
                {
                    if (_playerColliders[i] != null && !_playerColliders[i].isTrigger)
                    {
                        Physics2D.IgnoreCollision(_solidCollider, _playerColliders[i], _isOpen);
                    }
                }
            }

            ApplyDoorVisual(_isOpen);
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.55f);
        }

        private void ApplyDoorVisual(bool open)
        {
            if (_visualRenderer == null) return;

            _visualRenderer.color = open ? _openColor : _closedColor;
            Vector3 scale = _closedScale;
            scale.x = open ? _closedScale.x * 0.35f : _closedScale.x;
            _visualRenderer.transform.localScale = scale;
        }

        private void RestorePlayerCollision()
        {
            if (!_isOpen || _solidCollider == null || _playerColliders == null) return;

            for (int i = 0; i < _playerColliders.Length; i++)
            {
                if (_playerColliders[i] != null)
                {
                    Physics2D.IgnoreCollision(_solidCollider, _playerColliders[i], false);
                }
            }

            _isOpen = false;
        }
    }
}