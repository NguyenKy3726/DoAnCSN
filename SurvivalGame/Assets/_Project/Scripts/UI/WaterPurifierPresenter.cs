using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;

namespace SurvivalGame.UI
{
    public class WaterPurifierPresenter : MonoBehaviour
    {
        [Header("Tham chiếu MVP")]
        [SerializeField] private WaterPurifierPanelView _view;
        [SerializeField] private BackpackPresenter _backpackPresenter;
        [SerializeField] private PlayerTargetSelector _targetSelector;
        [SerializeField] private PlayerInventoryController _playerInventory;

        private WaterPurifierBuilding _selectedPurifier;
        private Collider2D _selectedCollider;
        private bool _bucketOptionSelected;
        private int _openedFrame = -1;
        private bool _countedAsModal;

        private void Awake()
        {
            if (_backpackPresenter == null) _backpackPresenter = GetComponent<BackpackPresenter>();
            if (_playerInventory == null && _targetSelector != null)
                _playerInventory = _targetSelector.GetComponent<PlayerInventoryController>();
        }

        private void OnEnable()
        {
            InteractionUIEvents.OnStationPanelRequested += HandleStationRequested;
            InteractionUIEvents.OnCloseOtherPanelsRequested += HandleCloseOtherPanels;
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

        private void OnDisable()
        {
            InteractionUIEvents.OnStationPanelRequested -= HandleStationRequested;
            InteractionUIEvents.OnCloseOtherPanelsRequested -= HandleCloseOtherPanels;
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
        }

        private void Update()
        {
            if (_view == null || !_view.IsOpen || UnityEngine.Time.timeScale <= 0f) return;

            if (_selectedPurifier == null || _selectedPurifier.Model == null || IsPlayerOutOfRange())
            {
                ClosePanel();
                return;
            }

            if (Time.frameCount == _openedFrame) return;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                ClosePanel();
                return;
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.wasPressedThisFrame)
            {
                if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                    ClosePanel();
            }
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

            InteractionUIEvents.RaiseCloseOtherPanels(this);

            if (_playerInventory == null && interactor != null)
                _playerInventory = interactor.GetComponent<PlayerInventoryController>();

            UnsubscribeCurrentPurifier();
            _selectedPurifier = purifier;
            _selectedCollider = purifier.GetComponent<Collider2D>();
            if (_selectedPurifier.Model != null)
                _selectedPurifier.Model.OnStateChanged += RefreshView;

            _openedFrame = Time.frameCount;
            if (!_countedAsModal)
            {
                _countedAsModal = true;
                InteractionUIEvents.NotifyModalOpened();
            }

            _view.Show();
            _backpackPresenter?.ShowSharedBagForStation("Purifier");
            RefreshView();
        }

        private void HandleCloseOtherPanels(object requester)
        {
            if (requester == (object)this) return;
            if (_view != null && _view.IsOpen) ClosePanel();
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

        private bool IsPlayerOutOfRange()
        {
            if (_targetSelector == null || _selectedPurifier == null || _selectedPurifier.WorldConfig == null) return false;
            float maxRange = _selectedPurifier.WorldConfig.interactionRange;
            Vector2 playerPos = _targetSelector.transform.position;
            float dist = _selectedCollider != null
                ? Vector2.Distance(playerPos, _selectedCollider.ClosestPoint(playerPos))
                : Vector2.Distance(playerPos, _selectedPurifier.transform.position);
            return dist > maxRange + 0.15f;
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

            if (_view != null) _view.Hide();
            _backpackPresenter?.HideSharedBagIfAttached();

            if (_countedAsModal)
            {
                _countedAsModal = false;
                InteractionUIEvents.NotifyModalClosed(Time.frameCount);
            }
        }
    }
}