using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Công trình Cửa căn cứ (Door_T1+):
    /// Hiển thị dạng hình chữ nhật nhỏ nằm gọn bên trong ô lưới 1m²,
    /// tự xoay mở cho Player đi qua khi lại gần nhưng vẫn chặn cứng Zombie & giữ biên bo kín.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class DoorBuilding : BaseBuilding
    {
        [Header("Thành phần vật lý & hiển thị Cửa")]
        [SerializeField] private Collider2D _solidCollider;
        [SerializeField] private SpriteRenderer _visualRenderer;
        [SerializeField] private Color _closedColor = Color.white;
        [SerializeField] private Color _openColor = new Color(1f, 1f, 1f, 0.55f);

        private Transform _playerTransform;
        private Collider2D[] _playerColliders;
        private bool _isOpen;

        public bool IsOpen => _isOpen;
        private float OpenRadius => _data != null ? Mathf.Max(0.5f, _data.doorOpenRadius) : 1.6f;

        private void Awake()
        {
            if (_solidCollider == null) _solidCollider = GetComponent<Collider2D>();
            if (_visualRenderer == null) _visualRenderer = GetComponentInChildren<SpriteRenderer>();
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
            // Xoay cánh cửa chữ nhật 80 độ bên trong ô 1m² khi mở cho Player đi qua
            _visualRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, open ? 80f : 0f);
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