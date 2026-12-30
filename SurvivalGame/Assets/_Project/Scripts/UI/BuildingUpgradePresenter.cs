using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Systems.Defense;

namespace SurvivalGame.UI
{
    public class BuildingUpgradePresenter : ModalPanelPresenter
    {
        [Header("Tham chiếu MVP")]
        [SerializeField] private UpgradePanelView _view;
        [SerializeField] private PlayerTargetSelector _targetSelector;
        [SerializeField] private PlayerInventoryController _playerInventory;

        private BaseBuilding _selectedBuilding;
        private Collider2D _selectedBuildingCollider;

        protected override bool IsModalActive => _view != null && _view.IsOpen;

        private void Awake()
        {
            if (_playerInventory == null && _targetSelector != null)
                _playerInventory = _targetSelector.GetComponent<PlayerInventoryController>();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            InteractionUIEvents.OnUpgradePanelRequested += HandleOpenRequested;

            if (_view != null)
            {
                _view.OnUpgradeClicked += HandleUpgradeConfirm;
                _view.OnCloseClicked += ClosePanel;
            }
        }

        protected override void OnDisable()
        {
            InteractionUIEvents.OnUpgradePanelRequested -= HandleOpenRequested;

            if (_view != null)
            {
                _view.OnUpgradeClicked -= HandleUpgradeConfirm;
                _view.OnCloseClicked -= ClosePanel;
            }

            base.OnDisable();
        }

        private void Update()
        {
            if (!IsModalActive) return;

            if (IsOutOfStationRange(_targetSelector, _selectedBuilding, _selectedBuildingCollider, tolerance: 0f))
            {
                ClosePanel();
                return;
            }

            if (Time.frameCount == OpenedFrame) return;

            var mouse = Mouse.current;
            if (mouse == null) return;

            if (mouse.rightButton.wasPressedThisFrame)
            {
                ClosePanel();
                return;
            }

            if (mouse.leftButton.wasPressedThisFrame && !_view.IsScreenPointInsidePanel(mouse.position.ReadValue()))
            {
                ClosePanel();
            }
        }

        private void HandleOpenRequested(MonoBehaviour buildingBehaviour, GameObject interactor)
        {
            if (!(buildingBehaviour is BaseBuilding building) || _view == null) return;
            if (Time.frameCount == ClosedFrame) return;

            if (_view.IsOpen)
            {
                ClosePanel();
                return;
            }

            BeginModalSession();

            if (_playerInventory == null && interactor != null)
                _playerInventory = interactor.GetComponent<PlayerInventoryController>();

            _selectedBuilding = building;
            _selectedBuildingCollider = building.GetComponent<Collider2D>();

            RefreshView();
        }

        private void RefreshView()
        {
            if (_selectedBuilding == null || _selectedBuilding.Data == null)
            {
                ClosePanel();
                return;
            }

            BuildingDataSO cur = _selectedBuilding.Data;

            if (!_selectedBuilding.CanUpgrade || cur.nextUpgrade == null)
            {
                _view.Show(
                    title: $"{cur.displayName} (Bậc {cur.tier})",
                    statsInfo: BuildMaxTierStatsSummary(cur, _selectedBuilding),
                    materialsInfo: "Công trình đã đạt cấp tối đa.",
                    canExecuteUpgrade: false,
                    buttonText: "Cấp tối đa");
                return;
            }

            BuildingDataSO next = cur.nextUpgrade;
            bool hasEnoughCap = CheckDefenseCap(cur, next, out int capDelta);
            bool hasEnoughMaterials = CheckUpgradeMaterials(cur, out string materialReport);

            string stats = BuildUpgradeStatsComparison(cur, next, _selectedBuilding.WorldConfig, capDelta, hasEnoughCap);

            bool canUpgradeNow = hasEnoughCap && hasEnoughMaterials;
            string btnLabel = !hasEnoughCap ? "Thiếu điểm trần"
                            : !hasEnoughMaterials ? "Thiếu nguyên liệu"
                            : "Nâng cấp";

            _view.Show(
                title: $"{cur.displayName} -> {next.displayName}",
                statsInfo: stats,
                materialsInfo: materialReport,
                canExecuteUpgrade: canUpgradeNow,
                buttonText: btnLabel);
        }

        private static string BuildMaxTierStatsSummary(BuildingDataSO cur, BaseBuilding building)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append($"HP: {building.CurrentHP:F0}/{building.MaxHP:F0}");

            switch (cur.category)
            {
                case BuildingCategory.PowerTower:
                    int bonus = ResolvePowerBonus(cur, building.WorldConfig);
                    sb.Append($"  |  Mở trần: <color=#1B6B2F>+{bonus}⚡</color>");
                    break;

                case BuildingCategory.TeslaTower:
                case BuildingCategory.AttackTower:
                    sb.Append($"  |  Chiếm trần: {cur.defenseCapCost}⚡");
                    sb.Append($"\nDMG: {cur.attackDamage:F0}  |  Tầm: {cur.attackRange:0.#}m  |  Nhịp: {cur.attackInterval:0.##}s");
                    sb.Append($"\nGiật sét lan: {cur.maxChainTargets} mục tiêu (Bán kính lan: {cur.aoeRadius:0.##}m)");
                    break;

                case BuildingCategory.CannonTower:
                    sb.Append($"  |  Chiếm trần: {cur.defenseCapCost}⚡");
                    sb.Append($"\nDMG: {cur.attackDamage:F0}  |  Tầm: {cur.attackRange:0.#}m  |  Nhịp: {cur.attackInterval:0.##}s");
                    sb.Append($"\nBán kính nổ AoE: {cur.aoeRadius:0.##}m");
                    break;

                case BuildingCategory.AuraTower:
                    if (cur.auraType == AuraType.SpeedDown)
                        sb.Append($"\nHào quang (R={cur.attackRange:0.#}m): -{Mathf.RoundToInt(cur.auraEffectValue * 100f)}% tốc chạy & đánh Zombie");
                    else if (cur.auraType == AuraType.PowerDown)
                        sb.Append($"\nHào quang (R={cur.attackRange:0.#}m): -{Mathf.RoundToInt(cur.auraEffectValue * 100f)}% sát thương Zombie");
                    else if (cur.auraType == AuraType.Healing)
                        sb.Append($"\nHào quang (R={cur.attackRange:0.#}m): +{cur.auraPlayerHealPerPulse:0.#} HP/s Player & +{cur.auraBuildingFlatHealPerPulse:0.#} HP/s Công trình");
                    break;

                case BuildingCategory.Trap:
                    if (cur.reflectDamage > 0f)
                        sb.Append($"\nPhản sát thương cận chiến: {cur.reflectDamage:F0} DMG/đòn");
                    break;
            }

            return sb.ToString();
        }

        private static string BuildUpgradeStatsComparison(
            BuildingDataSO cur,
            BuildingDataSO next,
            WorldConfigSO worldConfig,
            int capDelta,
            bool hasEnoughCap)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append($"HP: {cur.maxHP:F0} -> <b>{next.maxHP:F0}</b>");

            if (cur.category == BuildingCategory.PowerTower)
            {
                int curBonus = ResolvePowerBonus(cur, worldConfig);
                int nextBonus = ResolvePowerBonus(next, worldConfig);
                sb.Append($"  |  Mở trần: <color=#1B6B2F>+{curBonus}⚡ -> +{nextBonus}⚡</color>");
            }
            else if (capDelta > 0)
            {
                string capStatus = hasEnoughCap ? "<color=#1B6B2F>Đủ</color>" : "<color=#A62626>THIẾU</color>";
                sb.Append($"  |  Trần: +{capDelta}⚡ ({capStatus})");
            }

            if (cur.category == BuildingCategory.TeslaTower || cur.category == BuildingCategory.AttackTower)
            {
                sb.Append($"\nDMG: {cur.attackDamage:F0} -> <b>{next.attackDamage:F0}</b>  |  Tầm: {cur.attackRange:0.#} -> <b>{next.attackRange:0.#}m</b>  |  Nhịp: {cur.attackInterval:0.##} -> <b>{next.attackInterval:0.##}s</b>");
                sb.Append($"\nGiật lan: {cur.maxChainTargets} -> <b>{next.maxChainTargets}</b> mục tiêu (R: {cur.aoeRadius:0.##} -> <b>{next.aoeRadius:0.##}m</b>)");
            }
            else if (cur.category == BuildingCategory.CannonTower)
            {
                sb.Append($"\nDMG: {cur.attackDamage:F0} -> <b>{next.attackDamage:F0}</b>  |  Tầm: {cur.attackRange:0.#} -> <b>{next.attackRange:0.#}m</b>  |  Nhịp: {cur.attackInterval:0.##} -> <b>{next.attackInterval:0.##}s</b>");
                sb.Append($"\nBán kính nổ AoE: {cur.aoeRadius:0.##} -> <b>{next.aoeRadius:0.##}m</b>");
            }

            return sb.ToString();
        }

        private static int ResolvePowerBonus(BuildingDataSO data, WorldConfigSO worldConfig)
        {
            if (data == null) return 0;
            if (data.defenseCapBonus > 0) return data.defenseCapBonus;
            int perPhase = worldConfig != null ? worldConfig.powerTowerBonusCap : 120;
            return data.tier * perPhase;
        }

        private void HandleUpgradeConfirm()
        {
            if (_selectedBuilding == null || !_selectedBuilding.CanUpgrade) return;

            BuildingDataSO cur = _selectedBuilding.Data;
            BuildingDataSO next = cur.nextUpgrade;

            if (!CheckDefenseCap(cur, next, out _)) return;
            if (!CheckUpgradeMaterials(cur, out _)) return;

            BaseBuilding upgraded = _selectedBuilding.UpgradeInPlace();
            if (upgraded != null)
            {
                ConsumeUpgradeMaterials(cur);
                _selectedBuilding = upgraded;
                _selectedBuildingCollider = upgraded.GetComponent<Collider2D>();
                RefreshView();
            }
        }

        private bool CheckDefenseCap(BuildingDataSO currentData, BuildingDataSO nextData, out int capDelta)
        {
            capDelta = nextData.defenseCapCost - currentData.defenseCapCost;
            if (capDelta <= 0 || DefenseCapManager.Instance == null) return true;
            return DefenseCapManager.Instance.Model.CanAffordUpgrade(currentData.defenseCapCost, nextData.defenseCapCost);
        }

        private bool CheckUpgradeMaterials(BuildingDataSO currentData, out string summary)
        {
            var ingredients = currentData.upgradeIngredients;
            if (ingredients == null || ingredients.Count == 0)
            {
                summary = "Nguyên liệu: Miễn phí";
                return true;
            }

            InventoryModel inv = _playerInventory != null ? _playerInventory.Model : null;
            bool allEnough = true;
            StringBuilder sb = new StringBuilder();

            for (int i = 0; i < ingredients.Count; i++)
            {
                RecipeIngredient ing = ingredients[i];
                if (ing.item == null || ing.amount <= 0) continue;

                int owned = inv != null ? inv.GetItemCount(ing.item) : 0;
                bool enough = owned >= ing.amount;
                if (!enough) allEnough = false;

                string colorHex = enough ? "#1B6B2F" : "#A62626";
                string status = enough ? "" : " (Thiếu)";
                if (sb.Length > 0) sb.AppendLine();
                sb.Append($"<color={colorHex}>• {ing.item.displayName}: {owned}/{ing.amount}{status}</color>");
            }

            summary = sb.Length > 0 ? sb.ToString() : "Nguyên liệu: Miễn phí";
            return allEnough;
        }

        private void ConsumeUpgradeMaterials(BuildingDataSO currentData)
        {
            var ingredients = currentData.upgradeIngredients;
            InventoryModel inv = _playerInventory != null ? _playerInventory.Model : null;
            if (ingredients == null || inv == null) return;

            for (int i = 0; i < ingredients.Count; i++)
            {
                RecipeIngredient ing = ingredients[i];
                if (ing.item != null && ing.amount > 0) inv.RemoveItem(ing.item, ing.amount);
            }
        }

        public override void ClosePanel()
        {
            _selectedBuilding = null;
            _selectedBuildingCollider = null;

            if (_view != null) _view.Hide();
            EndModalSession();
        }
    }
}