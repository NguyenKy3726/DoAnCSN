using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Systems.Grid;
using SurvivalGame.Systems.Save;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Công trình Cửa (Door T1 -> T6) kế thừa BaseBuilding:
    /// - Không tự mở khi lại gần; mặc định Đóng (chặn cả Người chơi và Zombie).
    /// - Nhấp Chuột trái trong tầm 1m để Đóng/Mở thủ công: cánh cửa xoay bản lề 90° và bật/tắt isTrigger
    ///   cho phép đi xuyên qua (hệt như Campfire), đồng thời vẫn tính là biên bo kín lãnh địa BFS.
    /// - Chuột phải mở bảng Nâng cấp (Door T1 -> T6) và giữ nguyên trạng thái Đóng/Mở qua nâng cấp & Save/Load.
    /// </summary>
    public class DoorBuilding : BaseBuilding, IPlayerPassableObstacle, ISaveableBuilding
    {
        private static readonly Vector3 OpenHingeOffset = new Vector3(-0.30f, 0.30f, 0f);

        [Header("Thành phần Cửa (Collider & Visual xoay 90°)")]
        [SerializeField] private Collider2D _solidCollider;
        [SerializeField] private SpriteRenderer _visualRenderer;
        [SerializeField] private Color _closedColor = Color.white;
        [SerializeField] private Color _openColor = new Color(1f, 1f, 1f, 0.72f);

        [Header("Trạng thái Runtime (Chỉ đọc)")]
        [SerializeField] private bool _isOpen;

        public bool IsOpen => _isOpen;
        public override bool IsCurrentlyPassThrough => base.IsCurrentlyPassThrough || _isOpen;
        public bool AllowsPlayerPassThrough => IsCurrentlyPassThrough;

        public override void Initialize(
            BuildingDataSO data,
            Vector2Int cellPos,
            GridSystem gridSystem,
            WorldConfigSO worldConfig,
            float hpRatio = 1f)
        {
            base.Initialize(data, cellPos, gridSystem, worldConfig, hpRatio);
            CacheComponents();
            SetOpen(false, playSfx: false);
        }

        protected override void Start()
        {
            base.Start();
            CacheComponents();
            ApplyVisualAndPhysics(_isOpen);
        }

        public void ToggleDoor(Transform actorTransform = null)
        {
            SetOpen(!_isOpen, playSfx: true, actorTransform: actorTransform);
        }

        public void SetOpen(bool open, bool playSfx = true, Transform actorTransform = null)
        {
            CacheComponents();

            // Nếu đóng cửa khi nhân vật đang đứng đè giữa khe cửa -> đẩy nhẹ sang ô an toàn để không kẹt Collider cứng
            if (!open && actorTransform != null && IsOverlappingDoorway(actorTransform))
            {
                NudgeActorOutOfDoorway(actorTransform);
            }

            _isOpen = open;
            ApplyVisualAndPhysics(_isOpen);

            if (playSfx)
                AudioEvents.RaiseSfx(SfxType.UiClick, 0.7f);
        }

        public override string GetPromptText()
        {
            if (_data == null) return string.Empty;

            string doorAction = _isOpen ? "Đóng Cửa" : "Mở Cửa";
            if (CanUpgrade)
                return $"Chuột trái: {doorAction}  |  Chuột phải: Nâng cấp {_data.displayName} -> {_data.nextUpgrade.displayName}";

            return $"{_data.displayName}  |  Chuột trái: {doorAction}";
        }

        public override BaseBuilding UpgradeInPlace()
        {
            bool wasOpen = _isOpen;
            BaseBuilding upgraded = base.UpgradeInPlace();
            if (wasOpen && upgraded is DoorBuilding upgradedDoor)
            {
                upgradedDoor.SetOpen(true, playSfx: false);
            }
            return upgraded;
        }

        public void CaptureSaveState(BuildingSaveData data)
        {
            if (data != null)
                data.isDoorOpen = _isOpen;
        }

        public void RestoreSaveState(BuildingSaveData data, SaveCatalogSO catalog)
        {
            if (data != null)
                SetOpen(data.isDoorOpen, playSfx: false);
        }

        private void CacheComponents()
        {
            if (_solidCollider == null)
                TryGetComponent(out _solidCollider);

            if (_visualRenderer == null)
            {
                Transform childVis = transform.Find("DoorVisual");
                if (childVis != null)
                    childVis.TryGetComponent(out _visualRenderer);

                if (_visualRenderer == null)
                    _visualRenderer = GetComponentInChildren<SpriteRenderer>();
            }
        }

        private void ApplyVisualAndPhysics(bool open)
        {
            if (_solidCollider != null)
                _solidCollider.isTrigger = open;

            if (_visualRenderer != null)
            {
                _visualRenderer.color = open ? _openColor : _closedColor;
                Transform visTr = _visualRenderer.transform;

                if (visTr != transform)
                {
                    visTr.localPosition = open ? OpenHingeOffset : Vector3.zero;
                    visTr.localRotation = Quaternion.Euler(0f, 0f, open ? 90f : 0f);
                }
                else
                {
                    visTr.localRotation = Quaternion.Euler(0f, 0f, open ? 90f : 0f);
                }
            }
        }

        private bool IsOverlappingDoorway(Transform actor)
        {
            Vector2 d = (Vector2)actor.position - (Vector2)transform.position;
            return Mathf.Abs(d.x) < 0.68f && Mathf.Abs(d.y) < 0.48f;
        }

        private void NudgeActorOutOfDoorway(Transform actor)
        {
            if (_gridSystem != null && _gridSystem.TryFindSafePushPosition(CellPosition, actor, _worldConfig, out Vector2 safePos))
            {
                RelocateTransform2D(actor, safePos);
                return;
            }

            float dirY = actor.position.y >= transform.position.y ? 1f : -1f;
            Vector2 fallback = new Vector2(actor.position.x, transform.position.y + dirY * 0.58f);
            RelocateTransform2D(actor, fallback);
        }

        private static void RelocateTransform2D(Transform actor, Vector2 targetPos)
        {
            actor.position = new Vector3(targetPos.x, targetPos.y, 0f);
            if (actor.TryGetComponent(out Rigidbody2D rb))
            {
                rb.position = targetPos;
                rb.linearVelocity = Vector2.zero;
            }
            Physics2D.SyncTransforms();
        }
    }
}

