using UnityEngine;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Systems.Defense;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Gameplay.Towers
{
    /// <summary>
    /// Tháp Năng lượng (Power Tower — Phase 1 đến 7).
    /// Kế thừa BaseBuilding để dùng chung toàn bộ cơ chế HP, sửa chữa, tháo dỡ và nâng cấp tại chỗ.
    /// </summary>
    public class PowerTower : BaseBuilding
    {
        [Header("Cấu hình Power Tower (GameData: +120 đ/Phase)")]
        [SerializeField] private int _phase = 1;            // Bậc hiện tại (Phase 1 -> 7)
        [SerializeField] private int _capPerPhase = 120;    // Mỗi Phase cộng 120 điểm trần

        private bool _isRegistered; // Cờ đánh dấu đã đăng ký vào DefenseCapManager hay chưa

        public int BonusCap => _phase * _capPerPhase; // VD: Phase 1 = 120, Phase 2 = 240...

        public override void Initialize(
            BuildingDataSO data,
            Vector2Int cellPos,
            GridSystem gridSystem,
            float maxHpOverride = 225f,
            float hpRatio = 1f)
        {
            base.Initialize(data, cellPos, gridSystem, maxHpOverride, hpRatio);
            RegisterToDefenseCap();
        }

        private void Start()
        {
            // Phòng trường hợp bạn kéo thả PowerTower trực tiếp vào Scene để test mà không qua Factory
            RegisterToDefenseCap();
        }

        /// <summary>
        /// Khi nâng cấp Power Tower từ Phase cũ lên Phase mới: gỡ điểm Phase cũ trước để điểm cập nhật ngay trong cùng frame.
        /// </summary>
        public override BaseBuilding UpgradeInPlace()
        {
            UnregisterFromDefenseCap();
            return base.UpgradeInPlace();
        }

        private void OnDestroy()
        {
            // Bất kỳ lý do nào khiến Power Tower biến mất (bị Zombie phá hoặc tháo dỡ) đều tự động trừ lại điểm trần
            UnregisterFromDefenseCap();
        }

        private void RegisterToDefenseCap()
        {
            if (_isRegistered || DefenseCapManager.Instance == null) return;

            DefenseCapManager.Instance.Model.RegisterBonusSource(GetInstanceID(), BonusCap);
            _isRegistered = true;
        }

        private void UnregisterFromDefenseCap()
        {
            if (!_isRegistered || DefenseCapManager.Instance == null) return;

            DefenseCapManager.Instance.Model.UnregisterBonusSource(GetInstanceID());
            _isRegistered = false;
        }
    }
}