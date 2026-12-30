using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;

namespace SurvivalGame.UI
{
    public class StoragePresenter : ModalPanelPresenter
    {
        [Header("Tham chiếu MVP")]
        [SerializeField] private StoragePanelView _view;
        [SerializeField] private BackpackPresenter _backpackPresenter;
        [SerializeField] private HotbarPresenter _hotbarPresenter;
        [SerializeField] private PlayerTargetSelector _targetSelector;
        [SerializeField] private PlayerInventoryController _playerInventory;

        private StorageBuilding _selectedStorage;
        private Collider2D _selectedCollider;
        private int _selectedLocalSlot = -1;

        protected override bool IsModalActive => _view != null && _view.IsOpen;

        private void Awake()
        {
            if (_backpackPresenter == null) _backpackPresenter = GetComponent<BackpackPresenter>();
            if (_hotbarPresenter == null) _hotbarPresenter = GetComponent<HotbarPresenter>();
            if (_playerInventory == null && _targetSelector != null)
                _playerInventory = _targetSelector.GetComponent<PlayerInventoryController>();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            InteractionUIEvents.OnStationPanelRequested += HandleStationRequested;

            if (_view != null)
            {
                _view.OnStorageSlotClicked += HandleStorageSlotClicked;
                _view.OnSlotDragDropped += HandleSlotDragDropped;
                _view.OnCloseClicked += ClosePanel;
            }
        }

        protected override void OnDisable()
        {
            InteractionUIEvents.OnStationPanelRequested -= HandleStationRequested;

            if (_view != null)
            {
                _view.OnStorageSlotClicked -= HandleStorageSlotClicked;
                _view.OnSlotDragDropped -= HandleSlotDragDropped;
                _view.OnCloseClicked -= ClosePanel;
            }

            UnregisterExternalHandlers();
            UnsubscribeCurrentStorage();
            base.OnDisable();
        }

        private void Update()
        {
            if (!IsModalActive || UnityEngine.Time.timeScale <= 0f) return;

            if (_selectedStorage == null || _selectedStorage.Model == null ||
                IsOutOfStationRange(_targetSelector, _selectedStorage, _selectedCollider))
            {
                ClosePanel();
                return;
            }

            PollEscapeOrOutsideRightClickToClose();
        }

        private void HandleStationRequested(string stationKey, object stationData, GameObject interactor)
        {
            if (stationKey != StorageBuilding.StationKey) return;
            if (!(stationData is StorageBuilding storage) || _view == null) return;

            if (_view.IsOpen && _selectedStorage == storage)
            {
                ClosePanel();
                return;
            }

            BeginModalSession();

            if (_playerInventory == null && interactor != null)
                _playerInventory = interactor.GetComponent<PlayerInventoryController>();

            UnsubscribeCurrentStorage();
            _selectedStorage = storage;
            _selectedCollider = storage.GetComponent<Collider2D>();
            _selectedLocalSlot = -1;

            if (_selectedStorage.Model != null)
                _selectedStorage.Model.OnStorageChanged += RefreshView;

            _view.Show();
            _backpackPresenter?.ShowSharedBagForStation("Rương đồ (Storage)");
            RegisterExternalHandlers();
            RefreshView();
        }

        private void HandleStorageSlotClicked(int localIndex)
        {
            if (_selectedStorage == null || _selectedStorage.Model == null || _playerInventory == null) return;

            StorageModel model = _selectedStorage.Model;
            InventorySlot clicked = model.GetSlot(localIndex);
            if (clicked == null || clicked.IsEmpty)
            {
                _selectedLocalSlot = -1;
                RefreshView();
                return;
            }

            // Click lần 2 vào đúng ô đang chọn -> chuyển nhanh về Túi đồ cá nhân
            if (_selectedLocalSlot == localIndex)
            {
                if (model.TryQuickTakeToInventory(_playerInventory.Model, localIndex))
                {
                    _selectedLocalSlot = -1;
                    AudioEvents.RaiseSfx(SfxType.UiClick, 0.8f);
                    RefreshView();
                    return;
                }
            }

            _selectedLocalSlot = localIndex;
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.6f);
            RefreshView();
        }

        private void HandleSlotDragDropped(int fromGlobal, int toGlobal)
        {
            HandleCrossContainerDrop(fromGlobal, toGlobal);
        }

        private bool HandleCrossContainerDrop(int fromGlobal, int toGlobal)
        {
            if (_selectedStorage == null || _selectedStorage.Model == null || _playerInventory == null || _playerInventory.Model == null)
                return false;

            if (!StorageModel.IsStorageGlobalIndex(fromGlobal) && !StorageModel.IsStorageGlobalIndex(toGlobal))
                return false;

            if (_selectedStorage.Model.TryTransferBetweenInventory(_playerInventory.Model, fromGlobal, toGlobal))
            {
                _selectedLocalSlot = StorageModel.IsStorageGlobalIndex(toGlobal)
                    ? StorageModel.GlobalToLocalIndex(toGlobal)
                    : -1;
                AudioEvents.RaiseSfx(SfxType.UiClick, 0.75f);
                RefreshView();
                return true;
            }

            return false;
        }

        private bool HandleExternalTrashDrop(int globalSlotIndex)
        {
            if (!StorageModel.IsStorageGlobalIndex(globalSlotIndex)) return false;
            if (_selectedStorage == null || _selectedStorage.Model == null) return false;

            int localIdx = StorageModel.GlobalToLocalIndex(globalSlotIndex);
            if (_selectedStorage.Model.DeleteSlot(localIdx))
            {
                if (_selectedLocalSlot == localIdx) _selectedLocalSlot = -1;
                AudioEvents.RaiseSfx(SfxType.UiClick, 0.8f);
                RefreshView();
                return true;
            }

            return false;
        }

        private bool HandleQuickStoreFromBag(int invGlobalIndex)
        {
            if (_selectedStorage == null || _selectedStorage.Model == null || _playerInventory == null || _playerInventory.Model == null)
                return false;

            if (_selectedStorage.Model.TryQuickStoreFromInventory(_playerInventory.Model, invGlobalIndex))
            {
                AudioEvents.RaiseSfx(SfxType.UiClick, 0.8f);
                RefreshView();
                return true;
            }

            return false;
        }

        private void RefreshView()
        {
            if (_view == null || _selectedStorage == null || _selectedStorage.Model == null) return;

            StorageModel model = _selectedStorage.Model;
            _view.SetHeader(
                $"RƯƠNG ĐỒ ({model.GetUsedSlotCount()}/{model.Capacity})",
                "Kéo-thả 2 chiều với Ba lô / Hotbar hoặc nhấn đúp để cất/lấy nhanh");

            int slotCount = Mathf.Min(_view.SlotCount, model.Capacity);
            for (int i = 0; i < slotCount; i++)
            {
                InventorySlot slot = model.GetSlot(i);
                bool selected = (_selectedLocalSlot == i);

                if (slot == null || slot.IsEmpty)
                {
                    _view.UpdateSlotEmpty(i, selected);
                }
                else
                {
                    _view.UpdateSlotItem(i, slot.item.icon, slot.item.displayName, SlotViewDataMapper.FormatSlotBadge(slot), selected);
                }
            }
        }

        private void RegisterExternalHandlers()
        {
            _backpackPresenter?.SetExternalHandlers(HandleCrossContainerDrop, HandleExternalTrashDrop, HandleQuickStoreFromBag);
            _hotbarPresenter?.SetExternalDropHandler(HandleCrossContainerDrop);
        }

        private void UnregisterExternalHandlers()
        {
            _backpackPresenter?.ClearExternalHandlers();
            _hotbarPresenter?.ClearExternalDropHandler();
        }

        private void UnsubscribeCurrentStorage()
        {
            if (_selectedStorage != null && _selectedStorage.Model != null)
                _selectedStorage.Model.OnStorageChanged -= RefreshView;
        }

        public override void ClosePanel()
        {
            UnregisterExternalHandlers();
            UnsubscribeCurrentStorage();
            _selectedStorage = null;
            _selectedCollider = null;
            _selectedLocalSlot = -1;

            if (_view != null) _view.Hide();
            _backpackPresenter?.HideSharedBagIfAttached();
            EndModalSession();
        }
    }
}