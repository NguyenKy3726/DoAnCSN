using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;

namespace SurvivalGame.UI
{
    public class WaterPurifierPresenter : ModalPanelPresenter
    {
        [Header("Tham chiếu MVP")]
        [SerializeField] private WaterPurifierPanelView _view;
        [SerializeField] private BackpackPresenter _backpackPresenter;
        [SerializeField] private PlayerTargetSelector _targetSelector;
        [SerializeField] private PlayerInventoryController _playerInventory;

        private WaterPurifierBuilding _selectedPurifier;
        private Collider2D _selectedCollider;
        private bool _bucketOptionSelected;

        protected override bool IsModalActive => _view != null && _view.IsOpen;

        private void Awake()
        {
            if (_backpackPresenter == null) _backpackPresenter = GetComponent<BackpackPresenter>();
            if (_playerInventory == null && _targetSelector != null)
                _playerInventory = _targetSelector.GetComponent<PlayerInventoryController>();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            InteractionUIEvents.OnStationPanelRequested += HandleStationRequested;
            GameEvents.OnInventoryChanged += HandleInventoryChanged;

            if (_view != null)
            {
                _view.OnDirtySlotDropped += HandleDirtySlotDropped;
                _view.OnDragHereClicked += HandleDragHereClicked;
                _view.OnOptionSelected += HandleOptionSelected;
                _view.OnOkClicked += HandleOkClicked;
                _view.OnCloseClicked += ClosePanel;
            }
        }

        protected override void OnDisable()
        {
            InteractionUIEvents.OnStationPanelRequested -= HandleStationRequested;
            GameEvents.OnInventoryChanged -= HandleInventoryChanged;

            if (_view != null)
            {
                _view.OnDirtySlotDropped -= HandleDirtySlotDropped;
                _view.OnDragHereClicked -= HandleDragHereClicked;
                _view.OnOptionSelected -= HandleOptionSelected;
                _view.OnOkClicked -= HandleOkClicked;
                _view.OnCloseClicked -= ClosePanel;
            }

            UnsubscribeCurrentPurifier();
            base.OnDisable();
        }

        private void Update()
        {
            if (!IsModalActive || UnityEngine.Time.timeScale <= 0f) return;

            if (_selectedPurifier == null || _selectedPurifier.Model == null ||
                IsOutOfStationRange(_targetSelector, _selectedPurifier, _selectedCollider))
            {
                ClosePanel();
                return;
            }

            PollEscapeOrOutsideRightClickToClose();
        }

        private void HandleStationRequested(string stationKey, object stationData, GameObject interactor)
        {
            if (stationKey != WaterPurifierBuilding.StationKey) return;
            if (!(stationData is WaterPurifierBuilding purifier) || _view == null) return;

            if (_view.IsOpen && _selectedPurifier == purifier)
            {
                ClosePanel();
                return;
            }

            BeginModalSession();

            if (_playerInventory == null && interactor != null)
                _playerInventory = interactor.GetComponent<PlayerInventoryController>();

            UnsubscribeCurrentPurifier();
            _selectedPurifier = purifier;
            _selectedCollider = purifier.GetComponent<Collider2D>();
            if (_selectedPurifier.Model != null)
                _selectedPurifier.Model.OnStateChanged += RefreshView;

            _view.Show();
            _backpackPresenter?.ShowSharedBagForStation("Purifier");
            RefreshView();
        }

        private void HandleInventoryChanged()
        {
            if (_view != null && _view.IsOpen) RefreshView();
        }

        private void HandleDirtySlotDropped(int globalSlotIndex)
        {
            if (_selectedPurifier == null || _selectedPurifier.Model == null || _playerInventory == null) return;

            if (_selectedPurifier.Model.TryPourFromSlot(_playerInventory.Model, globalSlotIndex))
            {
                AudioEvents.RaiseSfx(SfxType.UiClick, 0.9f);
                RefreshView();
            }
        }

        private void HandleDragHereClicked()
        {
            if (_selectedPurifier == null || _selectedPurifier.Model == null || _playerInventory == null) return;

            if (_selectedPurifier.Model.TryPourFirstDirtyFromInventory(_playerInventory.Model))
            {
                AudioEvents.RaiseSfx(SfxType.UiClick, 0.9f);
                RefreshView();
            }
        }

        private void HandleOptionSelected(bool useBucket)
        {
            _bucketOptionSelected = useBucket;
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.65f);
            RefreshView();
        }

        private void HandleOkClicked()
        {
            if (_selectedPurifier == null || _selectedPurifier.Model == null || _playerInventory == null) return;

            if (_selectedPurifier.Model.TryTakeWater(_playerInventory.Model, _bucketOptionSelected))
            {
                AudioEvents.RaiseSfx(SfxType.CraftSuccess, 0.85f);
                RefreshView();
            }
        }

        private void RefreshView()
        {
            if (_view == null || _selectedPurifier == null || _selectedPurifier.Model == null) return;

            WaterPurifierModel m = _selectedPurifier.Model;
            InventoryModel inv = _playerInventory != null ? _playerInventory.Model : null;

            bool canBottle = m.CanTakeWater(inv, useBucket: false);
            bool canBucket = m.CanTakeWater(inv, useBucket: true);
            bool canOk = _bucketOptionSelected ? canBucket : canBottle;

            string hint = BuildHintText(m, inv, _bucketOptionSelected);
            Sprite bottleIcon = m.BottleCleanItem != null ? m.BottleCleanItem.icon : (m.BottleEmptyItem != null ? m.BottleEmptyItem.icon : null);
            Sprite bucketIcon = m.BucketCleanItem != null ? m.BucketCleanItem.icon : (m.BucketEmptyItem != null ? m.BucketEmptyItem.icon : null);

            _view.RenderState(
                m.RawWaterUnits,
                m.CleanWaterUnits,
                m.BatchSize,
                bottleIcon,
                bucketIcon,
                _bucketOptionSelected,
                canBottle,
                canBucket,
                hint,
                canOk);
        }

        private static string BuildHintText(WaterPurifierModel m, InventoryModel inv, bool bucketSelected)
        {
            if (m.IsWaitingForDrain && m.CleanWaterUnits > 0)
                return $"Mẻ {m.BatchSize}/{m.BatchSize} đầy — rút về 0 để lọc tiếp";

            if (m.IsFiltering)
                return $"Đang lọc ({m.UnitsPerSecond:0.#} đv/s)...";

            if (m.CleanWaterUnits <= 0)
                return "Kéo Chai/Xô nước bẩn thả vào bình trái";

            int needUnits = bucketSelected ? m.BucketUnitCost : m.BottleUnitCost;
            string containerName = bucketSelected ? "Xô rỗng" : "Chai rỗng";
            int ownedEmpty = inv != null
                ? inv.GetItemCount(bucketSelected ? m.BucketEmptyItem : m.BottleEmptyItem)
                : 0;

            if (m.CleanWaterUnits < needUnits)
                return $"Cần {needUnits} đv nước sạch";

            return ownedEmpty > 0
                ? $"Sẵn sàng lấy ({containerName}: {ownedEmpty})"
                : $"Thiếu {containerName} trong túi";
        }

        private void UnsubscribeCurrentPurifier()
        {
            if (_selectedPurifier != null && _selectedPurifier.Model != null)
                _selectedPurifier.Model.OnStateChanged -= RefreshView;
        }

        public override void ClosePanel()
        {
            UnsubscribeCurrentPurifier();
            _selectedPurifier = null;
            _selectedCollider = null;

            if (_view != null) _view.Hide();
            _backpackPresenter?.HideSharedBagIfAttached();
            EndModalSession();
        }
    }
}