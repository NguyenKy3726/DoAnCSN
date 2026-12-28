using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Công trình Mầm cây (FS-11 / AC-090, AC-091):
    /// - Đặt trên đất trống theo lưới 1x1, Player & Zombie đi xuyên qua và KHÔNG tính biên bo kín.
    /// - Tự lớn thành Cây Gỗ sau số ngày quy định trong BuildingDataSO (mặc định 2 ngày qua mốc 05:00).
    /// - Chuột phải để bón 1 Phân bón (Item_Poo) giúp lớn thành Cây Gỗ ngay lập tức.
    /// - Gõ tay 2 lần (hoặc 1 nhát Búa) để thu hồi lại 1 Mầm cây về túi.
    /// </summary>
    public class SaplingBuilding : BaseBuilding
    {
        [Header("Trạng thái sinh trưởng Runtime (Chỉ đọc)")]
        [SerializeField] private int _daysGrown;

        private int _reclaimHits;
        private float _lastReclaimHitTime;
        private bool _hasGrown;

        public int DaysGrown => _daysGrown;
        private int RequiredGrowDays => _data != null ? Mathf.Max(1, _data.saplingGrowDays) : 2;
        private int RequiredReclaimHits => _data != null ? Mathf.Max(1, _data.saplingHitsToReclaim) : 2;

        private void OnEnable()
        {
            GameEvents.OnDawnReached += HandleDawnReached;
        }

        private void OnDisable()
        {
            GameEvents.OnDawnReached -= HandleDawnReached;
        }

        protected override void Update()
        {
            base.Update();

            float resetDelay = _worldConfig != null ? _worldConfig.dismantleResetSeconds : 5f;
            if (_reclaimHits > 0 && Time.time - _lastReclaimHitTime >= resetDelay)
            {
                _reclaimHits = 0;
            }
        }

        public void RestoreSaplingState(int daysGrown)
        {
            _daysGrown = Mathf.Clamp(daysGrown, 0, RequiredGrowDays);
            if (_daysGrown >= RequiredGrowDays)
            {
                GrowIntoTree();
            }
        }

        public override string GetPromptText()
        {
            string display = _data != null ? _data.displayName : "Mầm cây";
            string fertName = (_data != null && _data.saplingFertilizerItem != null)
                ? _data.saplingFertilizerItem.displayName
                : "Phân bón";

            return $"Chuột phải: Bón 1 {fertName} cho {display} ({_daysGrown}/{RequiredGrowDays} ngày)";
        }

        public override void Interact(GameObject interactor)
        {
            if (_hasGrown || _data == null || interactor == null) return;

            ItemDataSO fertilizer = _data.saplingFertilizerItem;
            if (fertilizer == null)
            {
                Debug.LogWarning("[Sapling] Building_Sapling chưa gán saplingFertilizerItem!");
                return;
            }

            PlayerInventoryController inv = interactor.GetComponent<PlayerInventoryController>()
                                         ?? interactor.GetComponentInParent<PlayerInventoryController>();
            if (inv == null || inv.Model == null) return;

            if (!inv.Model.RemoveItem(fertilizer, 1))
            {
                GameEvents.RaiseHudToast($"Cần 1 {fertilizer.displayName} (từ Nhà vệ sinh) để kích Mầm cây lớn ngay!", isWarning: true);
                Debug.Log($"[Sapling] Cần 1 {fertilizer.displayName} để kích lớn ngay (Hiện tại: {_daysGrown}/{RequiredGrowDays} ngày).");
                return;
            }

            GameEvents.RaiseHudToast("Đã bón Phân — Mầm cây lớn thành Cây Gỗ ngay!", isWarning: false);
            Debug.Log($"[Sapling] Đã bón 1 {fertilizer.displayName} -> Mầm cây lớn thành Cây Gỗ ngay lập tức!");
            GrowIntoTree();
        }

        public override void ApplyDismantleHit(float progressOrHits, bool isHammer)
        {
            if (_hasGrown) return;

            if (isHammer)
            {
                HandleDismantled();
                return;
            }

            _lastReclaimHitTime = Time.time;
            _reclaimHits++;
            AudioEvents.RaiseSfx(SfxType.ResourceHit, 0.7f);
            Debug.Log($"[Sapling] Thu hồi Mầm cây: {_reclaimHits}/{RequiredReclaimHits} nhát");

            if (_reclaimHits >= RequiredReclaimHits)
            {
                HandleDismantled();
            }
        }

        private void HandleDawnReached(int newDay)
        {
            if (_hasGrown) return;

            _daysGrown++;
            Debug.Log($"[Sapling] Bình minh Ngày {newDay} -> Mầm cây trưởng thành {_daysGrown}/{RequiredGrowDays} ngày.");

            if (_daysGrown >= RequiredGrowDays)
            {
                GrowIntoTree();
            }
        }

        private void GrowIntoTree()
        {
            if (_hasGrown) return;
            _hasGrown = true;

            Vector3 pos = transform.position;
            pos.z = 0f;

            // Giải phóng ô lưới khỏi danh sách công trình trước khi sinh Resource_Tree
            ReleaseGridCell();

            if (_data != null && _data.saplingGrownTreePrefab != null)
            {
                GameObject tree = Instantiate(_data.saplingGrownTreePrefab, pos, Quaternion.identity);
                tree.name = $"Resource_Tree_Grown_{CellPosition.x}_{CellPosition.y}";
            }
            else
            {
                Debug.LogWarning("[Sapling] Chưa gán saplingGrownTreePrefab trong Building_Sapling!");
            }

            VfxEvents.Raise(VfxType.ResourceDepleted, pos, 0.85f);
            AudioEvents.RaiseSfx(SfxType.BuildPlace, 0.9f);
            Destroy(gameObject);
        }
    }
}