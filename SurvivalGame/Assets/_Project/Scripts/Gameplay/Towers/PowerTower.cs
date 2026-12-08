using UnityEngine;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Systems.Defense;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Gameplay.Towers
{
    /// <summary>
    /// Tháp Năng lượng (Power Tower — Phase 1 đến 7).
    /// Đọc toàn bộ thông số từ BuildingDataSO & WorldConfigSO (không hardcode).
    /// </summary>
    public class PowerTower : BaseBuilding
    {
        private bool _isRegistered; // Đảm bảo không cộng trùng 2 lần vào DefenseCapManager

        /// <summary>
        /// Đọc điểm cộng trần từ BuildingDataSO.defenseCapBonus;
        /// nếu quên điền defenseCapBonus thì tự tính theo công thức tier * powerTowerBonusCap từ WorldConfigSO.
        /// </summary>
        public int BonusCap
        {
            get
            {
                if (_data == null) return 0;
                if (_data.defenseCapBonus > 0) return _data.defenseCapBonus;

                int bonusPerPhase = _worldConfig != null ? _worldConfig.powerTowerBonusCap : 120;
                return _data.tier * bonusPerPhase;
            }
        }

        public override void Initialize(
            BuildingDataSO data,
            Vector2Int cellPos,
            GridSystem gridSystem,
            WorldConfigSO worldConfig,
            float hpRatio = 1f)
        {
            base.Initialize(data, cellPos, gridSystem, worldConfig, hpRatio);
            RegisterToDefenseCap();
        }

        protected override void Start()
        {
            base.Start();
            RegisterToDefenseCap();
        }

        public override BaseBuilding UpgradeInPlace()
        {
            UnregisterFromDefenseCap(); // Gỡ điểm Phase cũ trước khi sinh Phase mới
            return base.UpgradeInPlace();
        }

        private void OnDestroy()
        {
            UnregisterFromDefenseCap(); // Tự trả lại điểm trần khi bị phá hoặc tháo dỡ
        }

        private void RegisterToDefenseCap()
        {
            if (_isRegistered || DefenseCapManager.Instance == null || BonusCap <= 0) return;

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