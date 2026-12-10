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
    /// <summary>
    /// Tầng Presenter của bảng phụ Nâng cấp:
    /// Kiểm tra điều kiện (cấp độ, trần phòng thủ, nguyên liệu thật từ InventoryModel) và đẩy dữ liệu sang UpgradePanelView.
    /// Đóng bảng khi nhấn Chuột phải lần nữa, Chuột trái ngoài Panel, nút Đóng, công trình bị phá hoặc đi bộ xa quá tầm.
    /// </summary>
    public class BuildingUpgradePresenter : MonoBehaviour
    {
        [Header("Tham chiếu MVP")]
        [SerializeField] private UpgradePanelView _view;
        [SerializeField] private PlayerTargetSelector _targetSelector;
        [SerializeField] private PlayerInventoryController _playerInventory; // Tự động lấy từ Player nếu để trống

        private BaseBuilding _selectedBuilding;
        private Collider2D _selectedBuildingCollider;

        private int _openedFrame = -1;
        private int _closedFrame = -1;

        private void Awake()
        {
            if (_playerInventory == null && _targetSelector != null)
                _playerInventory = _targetSelector.GetComponent<PlayerInventoryController>();
        }

        private void OnEnable()
        {
            InteractionUIEvents.OnUpgradePanelRequested += HandleOpenRequested;

            if (_view != null)
            {
                _view.OnUpgradeClicked += HandleUpgradeConfirm;
                _view.OnCloseClicked += ClosePanel;
            }
        }

        private void OnDisable()
        {
            InteractionUIEvents.OnUpgradePanelRequested -= HandleOpenRequested;

            if (_view != null)
            {
                _view.OnUpgradeClicked -= HandleUpgradeConfirm;
                _view.OnCloseClicked -= ClosePanel;
            }
        }

        private void Update()
        {
            if (_view == null || !_view.IsOpen) return;

            if (_selectedBuilding == null)
            {
                ClosePanel();
                return;
            }

            if (IsPlayerOutOfPhysicalRange())
            {
                ClosePanel();
                return;
            }

            if (Time.frameCount == _openedFrame) return;

            var mouse = Mouse.current;
            if (mouse == null) return;

            if (mouse.rightButton.wasPressedThisFrame)
            {
                ClosePanel();
                return;
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                Vector2 mouseScreenPos = mouse.position.ReadValue();
                if (!_view.IsScreenPointInsidePanel(mouseScreenPos))
                {
                    ClosePanel();
                }
            }
        }

        private void HandleOpenRequested(BaseBuilding building, GameObject interactor)
        {
            if (building == null || _view == null) return;
            if (Time.frameCount == _closedFrame) return;

            if (_view.IsOpen)
            {
                ClosePanel();
                return;
            }

            // Đảm bảo lấy được Inventory từ nhân vật đang tương tác nếu chưa gán sẵn
            if (_playerInventory == null && interactor != null)
                _playerInventory = interactor.GetComponent<PlayerInventoryController>();

            _selectedBuilding = building;
            _selectedBuildingCollider = building.GetComponent<Collider2D>();
            _openedFrame = Time.frameCount;
            RefreshView();
        }

        private bool IsPlayerOutOfPhysicalRange()
        {
            if (_targetSelector == null || _selectedBuilding == null || _selectedBuilding.WorldConfig == null)
                return false;

            float maxRange = _selectedBuilding.WorldConfig.interactionRange;
            Vector2 playerPos = _targetSelector.transform.position;

            float dist = _selectedBuildingCollider != null
                ? Vector2.Distance(playerPos, _selectedBuildingCollider.ClosestPoint(playerPos))
                : Vector2.Distance(playerPos, _selectedBuilding.transform.position);

            return dist > maxRange;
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
                    title: $"{cur.displayName} (T{cur.tier})",
                    statsInfo: $"HP: {_selectedBuilding.CurrentHP:F0}/{_selectedBuilding.MaxHP:F0}",
                    materialsInfo: "Công trình đã đạt cấp tối đa.",
                    canExecuteUpgrade: false,
                    buttonText: "Cấp tối đa");
                return;
            }

            BuildingDataSO next = cur.nextUpgrade;

            bool hasEnoughCap = CheckDefenseCap(cur, next, out int capDelta);
            bool hasEnoughMaterials = CheckUpgradeMaterials(cur, out string materialReport);

            string stats = $"HP: {cur.maxHP:F0} -> {next.maxHP:F0}";
            if (capDelta > 0)
            {
                string capStatus = hasEnoughCap ? "<color=#6BFF8B>Đủ</color>" : "<color=#FF6B6B>THIẾU</color>";
                stats += $"\nĐiểm trần cần thêm: +{capDelta} ({capStatus})";
            }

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
            if (capDelta <= 0 || DefenseCapManager.Instance == null)
                return true;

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

                string colorHex = enough ? "#6BFF8B" : "#FF6B6B";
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
                if (ing.item != null && ing.amount > 0)
                {
                    inv.RemoveItem(ing.item, ing.amount);
                }
            }
        }

        private void ClosePanel()
        {
            _selectedBuilding = null;
            _selectedBuildingCollider = null;
            _closedFrame = Time.frameCount;

            if (_view != null) _view.Hide();
        }
    }
}