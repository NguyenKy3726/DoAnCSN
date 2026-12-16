using UnityEngine;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Gameplay.Survival;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng Presenter của bảng phụ Máy lọc nước.
    /// Lắng nghe InteractionUIEvents ("WaterPurifier"), cập nhật thanh tiến trình và xử lý nạp/nhận/uống nước.
    /// </summary>
    public class WaterPurifierPresenter : MonoBehaviour
    {
        [Header("Tham chiếu MVP")]
        [SerializeField] private WaterPurifierPanelView _view;
        [SerializeField] private PlayerTargetSelector _targetSelector;
        [SerializeField] private PlayerInventoryController _playerInventory;
        [SerializeField] private PlayerSurvivalController _playerSurvival;

        [Header("Vật phẩm test nhanh (Tự nối bởi Editor Tool)")]
        [SerializeField] private ItemDataSO _debugDirtyWaterItem;

        private WaterPurifierBuilding _selectedPurifier;
        private Collider2D _selectedCollider;
        private int _openedFrame = -1;
        private int _closedFrame = -1;

        private void Awake()
        {
            if (_playerInventory == null && _targetSelector != null)
                _playerInventory = _targetSelector.GetComponent<PlayerInventoryController>();

            if (_playerSurvival == null && _targetSelector != null)
                _playerSurvival = _targetSelector.GetComponent<PlayerSurvivalController>();
        }

        private void OnEnable()
        {
            InteractionUIEvents.OnStationPanelRequested += HandleStationRequested;
            GameEvents.OnInventoryChanged += HandleInventoryChanged;

            if (_view != null)
            {
                _view.OnEnqueueClicked += HandleEnqueue;
                _view.OnCollectClicked += HandleCollect;
                _view.OnDrinkClicked += HandleDrink;
                _view.OnCloseClicked += ClosePanel;
            }
        }

        private void OnDisable()
        {
            InteractionUIEvents.OnStationPanelRequested -= HandleStationRequested;
            GameEvents.OnInventoryChanged -= HandleInventoryChanged;

            if (_view != null)
            {
                _view.OnEnqueueClicked -= HandleEnqueue;
                _view.OnCollectClicked -= HandleCollect;
                _view.OnDrinkClicked -= HandleDrink;
                _view.OnCloseClicked -= ClosePanel;
            }

            UnsubscribeCurrentPurifier();
        }

        private void Update()
        {
            if (_view == null || !_view.IsOpen) return;

            if (_selectedPurifier == null || _selectedPurifier.Model == null)
            {
                ClosePanel();
                return;
            }

            if (IsPlayerOutOfRange())
            {
                ClosePanel();
                return;
            }

            // Cập nhật mượt thanh tiến trình khi máy đang lọc
            WaterPurifierModel m = _selectedPurifier.Model;
            if (m.IsProcessing)
            {
                _view.UpdateProgressOnly(m.NormalizedProgress, BuildStatusText(m));
            }

            if (Time.frameCount == _openedFrame) return;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                ClosePanel();
                return;
            }

            var mouse = Mouse.current;
            if (mouse == null) return;

            if (mouse.rightButton.wasPressedThisFrame)
            {
                ClosePanel();
                return;
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (!_view.IsScreenPointInsidePanel(mouse.position.ReadValue()))
                    ClosePanel();
            }
        }

        private void HandleStationRequested(string stationKey, object stationData, GameObject interactor)
        {
            if (stationKey != WaterPurifierBuilding.StationKey) return;
            if (!(stationData is WaterPurifierBuilding purifier) || _view == null) return;
            if (Time.frameCount == _closedFrame) return;

            if (_view.IsOpen)
            {
                ClosePanel();
                return;
            }

            if (_playerInventory == null && interactor != null)
                _playerInventory = interactor.GetComponent<PlayerInventoryController>();

            if (_playerSurvival == null && interactor != null)
                _playerSurvival = interactor.GetComponent<PlayerSurvivalController>();

            UnsubscribeCurrentPurifier();

            _selectedPurifier = purifier;
            _selectedCollider = purifier.GetComponent<Collider2D>();
            if (_selectedPurifier.Model != null)
                _selectedPurifier.Model.OnStateChanged += RefreshView;

            _openedFrame = Time.frameCount;
            _view.Show();
            RefreshView();
        }

        private void HandleInventoryChanged()
        {
            if (_view != null && _view.IsOpen)
                RefreshView();
        }

        private void HandleEnqueue()
        {
            if (_selectedPurifier == null || _selectedPurifier.Model == null) return;
            InventoryModel inv = _playerInventory != null ? _playerInventory.Model : null;

            if (_selectedPurifier.Model.TryEnqueue(inv))
                RefreshView();
        }

        private void HandleCollect()
        {
            if (_selectedPurifier == null || _selectedPurifier.Model == null) return;
            InventoryModel inv = _playerInventory != null ? _playerInventory.Model : null;

            int collected = _selectedPurifier.Model.TryCollectAll(inv);
            if (collected > 0)
            {
                Debug.Log($"[WaterPurifier] Đã lấy {collected} Nước sạch vào túi đồ.");
                RefreshView();
            }
        }

        private void HandleDrink()
        {
            if (_selectedPurifier == null || _selectedPurifier.Model == null) return;
            SurvivalStatsModel stats = _playerSurvival != null ? _playerSurvival.Model : null;

            if (_selectedPurifier.Model.TryDrinkDirect(stats))
            {
                Debug.Log($"[WaterPurifier] Đã uống trực tiếp 1 bình Nước sạch (+{_selectedPurifier.Model.DirectThirstRestore:F0} Khát).");
                RefreshView();
            }
        }

        private void RefreshView()
        {
            if (_view == null || _selectedPurifier == null || _selectedPurifier.Model == null) return;

            WaterPurifierModel m = _selectedPurifier.Model;
            InventoryModel inv = _playerInventory != null ? _playerInventory.Model : null;

            string title = _selectedPurifier.Data != null ? _selectedPurifier.Data.displayName : "Máy lọc nước";
            string inputName = m.InputItem != null ? m.InputItem.displayName : "Nước thô";
            string outputName = m.OutputItem != null ? m.OutputItem.displayName : "Nước sạch";
            int ownedInput = (inv != null && m.InputItem != null) ? inv.GetItemCount(m.InputItem) : 0;

            string inputColor = (m.InputItem == null || ownedInput > 0) ? "#6BFF8B" : "#FF6B6B";
            string inputInfo = m.InputItem != null
                ? $"Đầu vào: <color={inputColor}>{inputName} trong túi: {ownedInput}</color> | Đang chờ lọc: {m.PendingInputCount}"
                : $"Đang chờ lọc: {m.PendingInputCount}/{m.MaxQueue}";

            string outputInfo = $"Thành phẩm sẵn sàng: <color=#6BD4FF>{outputName} x{m.CompletedOutputCount}</color> (Sức chứa: {m.TotalUsedSlots}/{m.MaxQueue})";

            bool canEnqueue = m.CanEnqueue(inv);
            string enqueueLabel = m.TotalUsedSlots >= m.MaxQueue ? "Máy đã đầy"
                                : !canEnqueue ? $"Thiếu {inputName}"
                                : $"Nạp 1 {inputName}";

            bool canCollect = m.CanCollect();
            bool canDrink = m.CanDrinkDirect();

            _view.RenderState(
                title: title,
                status: BuildStatusText(m),
                normalizedProgress: m.NormalizedProgress,
                inputInfo: inputInfo,
                outputInfo: outputInfo,
                canEnqueue: canEnqueue,
                enqueueLabel: enqueueLabel,
                canCollect: canCollect,
                collectLabel: canCollect ? $"Lấy tất cả ({m.CompletedOutputCount})" : "Chưa có nước",
                canDrink: canDrink,
                drinkLabel: $"Uống ngay (+{m.DirectThirstRestore:F0} Khát)");
        }

        private static string BuildStatusText(WaterPurifierModel m)
        {
            if (m.IsProcessing)
                return $"Đang lọc... {Mathf.RoundToInt(m.NormalizedProgress * 100f)}%";

            if (m.CompletedOutputCount >= m.MaxQueue)
                return "Kho nước sạch đã đầy — hãy lấy ra!";

            if (m.CompletedOutputCount > 0)
                return "Đã lọc xong — có thể uống hoặc lấy vào túi.";

            return "Đang rảnh — nạp Nước bẩn để bắt đầu lọc.";
        }

        private bool IsPlayerOutOfRange()
        {
            if (_targetSelector == null || _selectedPurifier == null || _selectedPurifier.WorldConfig == null)
                return false;

            float maxRange = _selectedPurifier.WorldConfig.interactionRange;
            Vector2 playerPos = _targetSelector.transform.position;

            float dist = _selectedCollider != null
                ? Vector2.Distance(playerPos, _selectedCollider.ClosestPoint(playerPos))
                : Vector2.Distance(playerPos, _selectedPurifier.transform.position);

            return dist > maxRange;
        }

        private void UnsubscribeCurrentPurifier()
        {
            if (_selectedPurifier != null && _selectedPurifier.Model != null)
                _selectedPurifier.Model.OnStateChanged -= RefreshView;
        }

        private void ClosePanel()
        {
            UnsubscribeCurrentPurifier();
            _selectedPurifier = null;
            _selectedCollider = null;
            _closedFrame = Time.frameCount;

            if (_view != null) _view.Hide();
        }

#if UNITY_EDITOR
        [ContextMenu("Test: Thêm +3 Nước bẩn vào Túi")]
        private void DebugAddDirtyWater()
        {
            if (_playerInventory == null)
                _playerInventory = FindFirstObjectByType<PlayerInventoryController>();

            if (_playerInventory == null || _playerInventory.Model == null || _debugDirtyWaterItem == null)
            {
                Debug.LogWarning("[WaterPurifierPresenter] Chưa gán PlayerInventory hoặc Item_DirtyWater!");
                return;
            }

            _playerInventory.Model.AddItem(_debugDirtyWaterItem, 3);
            Debug.Log("[Test] Đã thêm +3 Nước bẩn vào túi đồ!");
        }
#endif
    }
}