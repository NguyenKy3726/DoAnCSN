using UnityEngine;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Systems.Defense;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng Presenter của bảng phụ Nâng cấp:
    /// Không đóng khi chỉ quay chuột hướng khác.
    /// Đóng khi: nhấn Chuột phải thêm 1 lần nữa, nhấn Chuột trái ngoài Panel, bấm nút Đóng,
    /// công trình bị phá hủy, hoặc nhân vật đi bộ ra xa quá tầm interactionRange trong WorldConfigSO.
    /// </summary>
    public class BuildingUpgradePresenter : MonoBehaviour
    {
        [Header("Tham chiếu MVP")]
        [SerializeField] private UpgradePanelView _view;
        [SerializeField] private PlayerTargetSelector _targetSelector;

        private BaseBuilding _selectedBuilding;
        private Collider2D _selectedBuildingCollider;

        // Cờ theo frame chống lỗi vừa mở đã tắt (hoặc vừa tắt đã mở lại) khi bấm Chuột phải
        private int _openedFrame = -1;
        private int _closedFrame = -1;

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

            // 1. Tự đóng nếu công trình đang xem bị phá hủy
            if (_selectedBuilding == null)
            {
                ClosePanel();
                return;
            }

            // 2. Tự đóng nếu nhân vật thật sự ĐI BỘ ra xa khỏi tầm interactionRange (không ảnh hưởng khi chỉ quay chuột)
            if (IsPlayerOutOfPhysicalRange())
            {
                ClosePanel();
                return;
            }

            // Bỏ qua kiểm tra chuột ở chính frame vừa mới mở bảng
            if (Time.frameCount == _openedFrame) return;

            var mouse = Mouse.current;
            if (mouse == null) return;

            // 3. Nhấn Chuột phải thêm 1 lần nữa -> Đóng bảng
            if (mouse.rightButton.wasPressedThisFrame)
            {
                ClosePanel();
                return;
            }

            // 4. Nhấn Chuột trái ở ngoài khung Panel -> Đóng bảng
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

            // Nếu bảng vừa được đóng bằng Chuột phải ở ngay frame này -> không mở lại
            if (Time.frameCount == _closedFrame) return;

            // Nếu bảng đang mở sẵn và người chơi Chuột phải lần nữa -> đóng bảng (toggle)
            if (_view.IsOpen)
            {
                ClosePanel();
                return;
            }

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

            bool hasEnoughCap = true;
            int capDelta = next.defenseCapCost - cur.defenseCapCost;
            if (capDelta > 0 && DefenseCapManager.Instance != null)
            {
                hasEnoughCap = DefenseCapManager.Instance.Model.CanAffordUpgrade(cur.defenseCapCost, next.defenseCapCost);
            }

            bool hasEnoughMaterials = CheckUpgradeMaterials(cur, next, out string materialReport);

            string stats = $"HP: {cur.maxHP:F0} -> {next.maxHP:F0}";
            if (capDelta > 0)
            {
                string capStatus = hasEnoughCap ? "Đủ" : "THIẾU";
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
            if (!CheckUpgradeMaterials(cur, next, out _)) return;

            BaseBuilding upgraded = _selectedBuilding.UpgradeInPlace();
            if (upgraded != null)
            {
                ConsumeUpgradeMaterials(cur, next);
                _selectedBuilding = upgraded;
                _selectedBuildingCollider = upgraded.GetComponent<Collider2D>();
                RefreshView();
            }
        }

        private void ClosePanel()
        {
            _selectedBuilding = null;
            _selectedBuildingCollider = null;
            _closedFrame = Time.frameCount;

            if (_view != null) _view.Hide();
        }

        private bool CheckUpgradeMaterials(BuildingDataSO currentData, BuildingDataSO nextData, out string summary)
        {
            summary = "Nguyên liệu yêu cầu: Đủ (Chờ nối Inventory)";
            return true;
        }

        private void ConsumeUpgradeMaterials(BuildingDataSO currentData, BuildingDataSO nextData)
        {
        }
    }
}