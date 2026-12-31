using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;

namespace SurvivalGame.Gameplay.Player
{
    /// <summary>
    /// Hiển thị trực quan Công cụ / Vũ khí đang cầm trên bàn tay phải (RightHand) của Player:
    /// - Tự động lắng nghe sự kiện đổi ô Hotbar (1..8) và biến động Túi đồ (vỡ độ bền, nhặt/cất đồ).
    /// - Đọc EquipmentDataSO.equippedVisualSprite (ưu tiên ảnh mũi hướng +Y, Pivot chuôi 0.5, 0.18) hoặc fallback sang icon.
    /// - Tạo đối tượng con riêng "HeldToolVisual" để không ghi đè SpriteRenderer bàn tay gốc (giữ nguyên màu da handTint).
    /// - Tự bù tỷ lệ localScale của RightHand và tạo góc vung chém mượt theo nhịp đấm của CombatSwing.
    /// </summary>
    public class HandItemRenderer : MonoBehaviour
    {
        private const string HeldChildName = "HeldToolVisual";
        private const float ReferencePunchDistance = 0.25f;

        [Header("Tham chiếu Tự động (Có thể để trống)")]
        [SerializeField] private PlayerInventoryController _playerInventory;
        [SerializeField] private Transform _handTransform;
        [SerializeField] private SpriteRenderer _handSpriteRenderer;
        [SerializeField] private SpriteRenderer _heldSpriteRenderer;

        [Header("Tinh chỉnh Hiển thị Vũ khí Cầm tay")]
        [SerializeField] private Vector2 _localGripOffset = new Vector2(0f, 0.02f);
        [SerializeField, Min(0.2f)] private float _weaponWorldScale = 0.88f;
        [SerializeField] private int _sortingOrderOffset = -1;
        [SerializeField] private float _restTiltAngleZ = -10f;
        [SerializeField] private float _swingChopAngleZ = 26f;

        private Transform _heldVisualTransform;
        private Vector3 _restHandLocalPos;
        private bool _hasRestPos;
        private EquipmentDataSO _currentTool;

        public EquipmentDataSO CurrentTool => _currentTool;

        private void Awake()
        {
            ResolveReferences();
            EnsureHeldVisualChild();
            CacheRestHandPosition();
        }

        private void OnEnable()
        {
            GameEvents.OnHotbarSelectionChanged += HandleHotbarSelectionChanged;
            GameEvents.OnInventoryChanged += RefreshHeldVisual;
            RefreshHeldVisual();
        }

        private void Start()
        {
            CacheRestHandPosition();
            RefreshHeldVisual();
        }

        private void OnDisable()
        {
            GameEvents.OnHotbarSelectionChanged -= HandleHotbarSelectionChanged;
            GameEvents.OnInventoryChanged -= RefreshHeldVisual;
        }

        private void LateUpdate()
        {
            if (_heldVisualTransform == null || _heldSpriteRenderer == null || !_heldSpriteRenderer.enabled)
                return;

            UpdateScaleAndSwingTilt();
        }

        private void HandleHotbarSelectionChanged(int selectedIndex)
        {
            RefreshHeldVisual();
        }

        public void RefreshHeldVisual()
        {
            ResolveReferences();
            EnsureHeldVisualChild();

            if (_heldSpriteRenderer == null)
                return;

            EquipmentDataSO nextTool = ResolveSelectedHandTool();
            _currentTool = nextTool;

            if (nextTool == null)
            {
                _heldSpriteRenderer.sprite = null;
                _heldSpriteRenderer.enabled = false;
                return;
            }

            Sprite visualSprite = nextTool.equippedVisualSprite != null
                ? nextTool.equippedVisualSprite
                : nextTool.icon;

            if (visualSprite == null)
            {
                _heldSpriteRenderer.sprite = null;
                _heldSpriteRenderer.enabled = false;
                return;
            }

            SyncSortingWithHand();
            _heldSpriteRenderer.sprite = visualSprite;
            _heldSpriteRenderer.color = Color.white;
            _heldSpriteRenderer.enabled = true;

            UpdateScaleAndSwingTilt();
        }

        private EquipmentDataSO ResolveSelectedHandTool()
        {
            if (_playerInventory == null || _playerInventory.Model == null)
                return null;

            InventorySlot slot = _playerInventory.Model.SelectedSlot;
            if (slot == null || slot.IsEmpty || slot.item == null)
                return null;

            if (slot.item is EquipmentDataSO equipment && equipment.slotType == EquipmentSlotType.HandTool)
                return equipment;

            return null;
        }

        private void ResolveReferences()
        {
            if (_handTransform == null)
                _handTransform = transform;

            if (_handSpriteRenderer == null && _handTransform != null)
                _handTransform.TryGetComponent(out _handSpriteRenderer);

            if (_playerInventory == null)
                _playerInventory = GetComponentInParent<PlayerInventoryController>();
        }

        private void CacheRestHandPosition()
        {
            if (_handTransform == null || _hasRestPos)
                return;

            _restHandLocalPos = _handTransform.localPosition;
            _hasRestPos = true;
        }

        private void EnsureHeldVisualChild()
        {
            if (_handTransform == null)
                return;

            if (_heldVisualTransform == null)
            {
                Transform existing = _handTransform.Find(HeldChildName);
                if (existing != null)
                {
                    _heldVisualTransform = existing;
                }
                else
                {
                    GameObject child = new GameObject(HeldChildName);
                    child.layer = _handTransform.gameObject.layer;
                    _heldVisualTransform = child.transform;
                    _heldVisualTransform.SetParent(_handTransform, false);
                }
            }

            if (_heldSpriteRenderer == null && _heldVisualTransform != null)
            {
                if (!_heldVisualTransform.TryGetComponent(out _heldSpriteRenderer))
                    _heldSpriteRenderer = _heldVisualTransform.gameObject.AddComponent<SpriteRenderer>();
            }

            SyncSortingWithHand();
        }

        private void SyncSortingWithHand()
        {
            if (_heldSpriteRenderer == null || _handSpriteRenderer == null)
                return;

            _heldSpriteRenderer.sortingLayerID = _handSpriteRenderer.sortingLayerID;
            _heldSpriteRenderer.sortingOrder = _handSpriteRenderer.sortingOrder + _sortingOrderOffset;

            if (_handSpriteRenderer.sharedMaterial != null)
                _heldSpriteRenderer.sharedMaterial = _handSpriteRenderer.sharedMaterial;
        }

        private void UpdateScaleAndSwingTilt()
        {
            if (_handTransform == null || _heldVisualTransform == null)
                return;

            Vector3 parentScale = _handTransform.localScale;
            float invX = _weaponWorldScale / Mathf.Max(0.01f, Mathf.Abs(parentScale.x));
            float invY = _weaponWorldScale / Mathf.Max(0.01f, Mathf.Abs(parentScale.y));

            _heldVisualTransform.localScale = new Vector3(invX, invY, 1f);
            _heldVisualTransform.localPosition = new Vector3(
                _localGripOffset.x / Mathf.Max(0.01f, Mathf.Abs(parentScale.x)),
                _localGripOffset.y / Mathf.Max(0.01f, Mathf.Abs(parentScale.y)),
                0f);

            float swingProgress = 0f;
            if (_hasRestPos)
            {
                float forwardDelta = _handTransform.localPosition.y - _restHandLocalPos.y;
                if (forwardDelta > 0.002f)
                    swingProgress = Mathf.Clamp01(forwardDelta / ReferencePunchDistance);
            }

            float angleZ = Mathf.Lerp(_restTiltAngleZ, _swingChopAngleZ, swingProgress);
            _heldVisualTransform.localRotation = Quaternion.Euler(0f, 0f, angleZ);
        }
    }
}

