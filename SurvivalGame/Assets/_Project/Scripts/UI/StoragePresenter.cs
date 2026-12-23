using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;

namespace SurvivalGame.UI
{
    public class StoragePresenter : MonoBehaviour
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
        private int _openedFrame = -1;
        private bool _countedAsModal;

        private void Awake()
        {
            if (_backpackPresenter == null) _backpackPresenter = GetComponent<BackpackPresenter>();
            if (_hotbarPresenter == null) _hotbarPresenter = GetComponent<HotbarPresenter>();
            if (_playerInventory == null && _targetSelector != null)
                _playerInventory = _targetSelector.GetComponent<PlayerInventoryController>();
        }

        private void OnEnable()
        {
            InteractionUIEvents.OnStationPanelRequested += HandleStationRequested;
            InteractionUIEvents.OnCloseOtherPanelsRequested += HandleCloseOtherPanels;

            if (_view != null)
            {
                _view.OnStorageSlotClicked += HandleStorageSlotClicked;
                _view.OnSlotDragDropped += HandleSlotDragDropped;
                _view.OnCloseClicked += ClosePanel;
            }
        }

        private void OnDisable()
        {
            InteractionUIEvents.OnStationPanelRequested -= HandleStationRequested;
            InteractionUIEvents.OnCloseOtherPanelsRequested -= HandleCloseOtherPanels;

            if (_view != null)
            {
                _view.OnStorageSlotClicked -= HandleStorageSlotClicked;
                _view.OnSlotDragDropped -= HandleSlotDragDropped;
                _view.OnCloseClicked -= ClosePanel;
            }

            UnregisterExternalHandlers();
            UnsubscribeCurrentStorage();
        }

        private void Update()
        {
            if (_view == null || !_view.IsOpen || UnityEngine.Time.timeScale <= 0f) return;

            if (_selectedStorage == null || _selectedStorage.Model == null || IsPlayerOutOfRange())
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
            if (stationKey != StorageBuilding.StationKey) return;
            if (!(stationData is StorageBuilding storage) || _view == null) return;

            if (_view.IsOpen && _selectedStorage == storage)
            {
                ClosePanel();
                return;
            }

            InteractionUIEvents.RaiseCloseOtherPanels(this);

            if (_playerInventory == null && interactor != null)
                _playerInventory = interactor.GetComponent<PlayerInventoryController>();

            UnsubscribeCurrentStorage();
            _selectedStorage = storage;
            _selectedCollider = storage.GetComponent<Collider2D>();
            _selectedLocalSlot = -1;

            if (_selectedStorage.Model != null)
                _selectedStorage.Model.OnStorageChanged += RefreshView;

            _openedFrame = Time.frameCount;
            if (!_countedAsModal)
            {
                _countedAsModal = true;
                InteractionUIEvents.NotifyModalOpened();
            }

            _view.Show();
            _backpackPresenter?.ShowSharedBagForStation("Rương đồ (Storage)");
            RegisterExternalHandlers();
            RefreshView();
        }

        private void HandleCloseOtherPanels(object requester)
        {
            if (requester == (object)this) return;
            if (_view != null && _view.IsOpen) ClosePanel();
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
                    string badge = FormatSlotBadge(slot);
                    _view.UpdateSlotItem(i, slot.item.icon, slot.item.displayName, badge, selected);
                }
            }
        }

        private static string FormatSlotBadge(InventorySlot slot)
        {
            if (slot.savedCampfireUnlit) return "Tắt";
            if (slot.savedBuildingHpRatio < 0.999f) return $"{Mathf.RoundToInt(slot.savedBuildingHpRatio * 100f)}%";
            if (slot.item is EquipmentDataSO eq && eq.maxDurability > 0) return slot.currentDurability.ToString();
            return slot.quantity > 1 ? slot.quantity.ToString() : string.Empty;
        }

        private bool IsPlayerOutOfRange()
        {
            if (_targetSelector == null || _selectedStorage == null || _selectedStorage.WorldConfig == null) return false;
            float maxRange = _selectedStorage.WorldConfig.interactionRange;
            Vector2 playerPos = _targetSelector.transform.position;
            float dist = _selectedCollider != null
                ? Vector2.Distance(playerPos, _selectedCollider.ClosestPoint(playerPos))
                : Vector2.Distance(playerPos, _selectedStorage.transform.position);
            return dist > maxRange + 0.15f;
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

        private void ClosePanel()
        {
            UnregisterExternalHandlers();
            UnsubscribeCurrentStorage();
            _selectedStorage = null;
            _selectedCollider = null;
            _selectedLocalSlot = -1;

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