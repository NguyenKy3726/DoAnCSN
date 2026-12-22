using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Inventory;
using SurvivalGame.Gameplay.Player;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng Presenter của 4 Trạm chế tạo (Worktable T1 / Factory T2 / Laboratory T3 / Anvil T4):
    /// Điều phối lưới 2x6 phân trang, tự bật Ba lô 24 ô bên dưới qua BackpackPresenter,
    /// và hỗ trợ sửa 100% độ bền 5 nhóm trang bị tại Đe rèn (Anvil T4).
    /// </summary>
    public class CraftingPresenter : MonoBehaviour
    {
        private struct StationActionItem
        {
            public bool IsRepair;
            public int RepairSlotIndex;
            public RecipeDataSO Recipe;
        }

        [Header("Tham chiếu MVP")]
        [SerializeField] private CraftingPanelView _view;
        [SerializeField] private BackpackPresenter _backpackPresenter;
        [SerializeField] private PlayerCraftingController _playerCrafting;
        [SerializeField] private PlayerInventoryController _playerInventory;
        [SerializeField] private PlayerTargetSelector _targetSelector;

        [Header("Màu Ruy-băng nhận diện từng Trạm (T1-T4)")]
        [SerializeField] private Color _worktableRibbonColor = new Color(0.96f, 0.44f, 0.44f, 1f);
        [SerializeField] private Color _factoryRibbonColor = new Color(0.52f, 0.72f, 0.96f, 1f);
        [SerializeField] private Color _labRibbonColor = new Color(0.56f, 0.44f, 0.92f, 1f);
        [SerializeField] private Color _anvilRibbonColor = new Color(0.46f, 0.50f, 0.56f, 1f);

        private readonly List<StationActionItem> _allActions = new List<StationActionItem>();
        private readonly List<StationGridSlotData> _pageBuffer = new List<StationGridSlotData>(CraftingPanelView.SlotsPerPage);

        private BaseBuilding _activeStationBuilding;
        private Collider2D _activeStationCollider;
        private int _activeStationTier;
        private int _currentPage;
        private int _selectedGlobalIndex = -1;
        private int _openedFrame = -1;
        private bool _countedAsModal;
        private bool _walletSubscribed;

        private void OnEnable()
        {
            GameEvents.OnInventoryChanged += HandleDataChanged;
            GameEvents.OnEquipmentChanged += HandleDataChanged;
            InteractionUIEvents.OnStationPanelRequested += HandleStationPanelRequested;
            InteractionUIEvents.OnCloseOtherPanelsRequested += HandleCloseOtherPanels;

            if (_view != null)
            {
                _view.OnCloseClicked += ClosePanel;
                _view.OnGridSlotClicked += HandleGridSlotClicked;
                _view.OnPrevPageClicked += HandlePrevPage;
                _view.OnNextPageClicked += HandleNextPage;
                _view.OnOkClicked += HandleOkClicked;
            }
        }

        private void Start()
        {
            if (_backpackPresenter == null) _backpackPresenter = GetComponent<BackpackPresenter>();
            if (_playerCrafting == null) _playerCrafting = FindFirstObjectByType<PlayerCraftingController>();
            if (_playerInventory == null && _playerCrafting != null) _playerInventory = _playerCrafting.GetComponent<PlayerInventoryController>();
            if (_targetSelector == null && _playerCrafting != null) _targetSelector = _playerCrafting.GetComponent<PlayerTargetSelector>();
            SubscribeWallet();
        }

        private void OnDisable()
        {
            GameEvents.OnInventoryChanged -= HandleDataChanged;
            GameEvents.OnEquipmentChanged -= HandleDataChanged;
            InteractionUIEvents.OnStationPanelRequested -= HandleStationPanelRequested;
            InteractionUIEvents.OnCloseOtherPanelsRequested -= HandleCloseOtherPanels;

            if (_view != null)
            {
                _view.OnCloseClicked -= ClosePanel;
                _view.OnGridSlotClicked -= HandleGridSlotClicked;
                _view.OnPrevPageClicked -= HandlePrevPage;
                _view.OnNextPageClicked -= HandleNextPage;
                _view.OnOkClicked -= HandleOkClicked;
            }
        }

        private void OnDestroy()
        {
            if (_walletSubscribed && _playerCrafting != null && _playerCrafting.Wallet != null)
            {
                _playerCrafting.Wallet.OnSPChanged -= HandleSpChanged;
                _walletSubscribed = false;
            }
        }

        private void Update()
        {
            if (_view == null || !_view.IsOpen || UnityEngine.Time.timeScale <= 0f) return;

            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                ClosePanel();
                return;
            }

            if (_activeStationBuilding != null && IsPlayerOutOfStationRange())
            {
                ClosePanel();
                return;
            }

            if (Time.frameCount == _openedFrame) return;

            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.wasPressedThisFrame)
            {
                if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                {
                    ClosePanel();
                }
            }
        }

        public void OpenForStationTier(int stationTier, BaseBuilding stationBuilding = null)
        {
            if (_view == null) return;

            InteractionUIEvents.RaiseCloseOtherPanels(this);
            SubscribeWallet();

            _activeStationBuilding = stationBuilding;
            _activeStationCollider = stationBuilding != null ? stationBuilding.GetComponent<Collider2D>() : null;
            _activeStationTier = Mathf.Clamp(stationTier, 1, 4);
            _currentPage = 0;
            _selectedGlobalIndex = -1;
            _openedFrame = Time.frameCount;

            if (!_countedAsModal)
            {
                _countedAsModal = true;
                InteractionUIEvents.NotifyModalOpened();
            }

            _view.SetStationTheme(GetStationRibbonColor(_activeStationTier));
            _view.Show();
            _backpackPresenter?.ShowSharedBagForStation(GetShortStationName(_activeStationTier));
            RefreshView();
        }

        public void ClosePanel()
        {
            _activeStationBuilding = null;
            _activeStationCollider = null;
            _selectedGlobalIndex = -1;

            if (_view != null) _view.Hide();
            _backpackPresenter?.HideSharedBagIfAttached();

            if (_countedAsModal)
            {
                _countedAsModal = false;
                InteractionUIEvents.NotifyModalClosed(Time.frameCount);
            }
        }

        private void HandleStationPanelRequested(string stationKey, object stationData, GameObject interactor)
        {
            int targetTier = ResolveStationTier(stationKey, stationData);
            if (targetTier < 1) return;

            if (_view != null && _view.IsOpen && _activeStationTier == targetTier)
            {
                ClosePanel();
                return;
            }

            if (_playerCrafting == null && interactor != null) _playerCrafting = interactor.GetComponent<PlayerCraftingController>();
            if (_playerInventory == null && interactor != null) _playerInventory = interactor.GetComponent<PlayerInventoryController>();
            if (_targetSelector == null && interactor != null) _targetSelector = interactor.GetComponent<PlayerTargetSelector>();

            OpenForStationTier(targetTier, stationData as BaseBuilding);
        }

        private void HandleCloseOtherPanels(object requester)
        {
            if (requester == (object)this) return;
            if (_view != null && _view.IsOpen) ClosePanel();
        }

        private void HandleGridSlotClicked(int localIndex)
        {
            int globalIdx = _currentPage * CraftingPanelView.SlotsPerPage + localIndex;
            if (globalIdx < 0 || globalIdx >= _allActions.Count) return;

            _selectedGlobalIndex = globalIdx;
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.65f);
            RefreshView();
        }

        private void HandlePrevPage()
        {
            if (_currentPage <= 0) return;
            _currentPage--;
            _selectedGlobalIndex = -1;
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.65f);
            RefreshView();
        }

        private void HandleNextPage()
        {
            int totalPages = GetTotalPages();
            if (_currentPage >= totalPages - 1) return;
            _currentPage++;
            _selectedGlobalIndex = -1;
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.65f);
            RefreshView();
        }

        private void HandleOkClicked()
        {
            if (_selectedGlobalIndex < 0 || _selectedGlobalIndex >= _allActions.Count) return;

            StationActionItem act = _allActions[_selectedGlobalIndex];
            if (act.IsRepair)
            {
                if (_playerInventory != null && _playerInventory.Model != null &&
                    _playerInventory.Model.TryRepairSlot(act.RepairSlotIndex))
                {
                    AudioEvents.RaiseSfx(SfxType.CraftSuccess);
                    _selectedGlobalIndex = -1;
                    RefreshView();
                }
                return;
            }

            if (_playerCrafting != null && act.Recipe != null &&
                _playerCrafting.Craft(act.Recipe, _activeStationTier))
            {
                RefreshView();
            }
        }

        private void HandleDataChanged()
        {
            if (_view != null && _view.IsOpen) RefreshView();
        }

        private void HandleSpChanged(int _)
        {
            if (_view != null && _view.IsOpen) RefreshView();
        }

        private void RefreshView()
        {
            if (_view == null || _playerCrafting == null || _playerCrafting.Model == null) return;

            RebuildActionsList();

            int totalPages = GetTotalPages();
            _currentPage = Mathf.Clamp(_currentPage, 0, totalPages - 1);
            if (_selectedGlobalIndex >= _allActions.Count) _selectedGlobalIndex = -1;

            int startIdx = _currentPage * CraftingPanelView.SlotsPerPage;
            _pageBuffer.Clear();

            for (int i = 0; i < CraftingPanelView.SlotsPerPage; i++)
            {
                int idx = startIdx + i;
                if (idx >= _allActions.Count)
                {
                    _pageBuffer.Add(new StationGridSlotData { HasItem = false });
                    continue;
                }

                _pageBuffer.Add(BuildSlotData(_allActions[idx], idx == _selectedGlobalIndex));
            }

            string info = "Chọn 1 món trong lưới để xem nguyên liệu.";
            bool canExec = false;

            if (_selectedGlobalIndex >= 0 && _selectedGlobalIndex < _allActions.Count)
            {
                StationActionItem sel = _allActions[_selectedGlobalIndex];
                canExec = CanExecuteAction(sel);
                info = BuildCompactActionInfo(sel);
            }

            _view.RenderPage(_pageBuffer, _currentPage, totalPages, info, canExec);
        }

        private void RebuildActionsList()
        {
            _allActions.Clear();

            // Tại Đe rèn (Anvil T4): đưa danh sách trang bị hao mòn cần sửa lên trước
            if (_activeStationTier == 4 && _playerInventory != null && _playerInventory.Model != null)
            {
                InventoryModel inv = _playerInventory.Model;
                TryAppendRepairSlot(inv, InventoryModel.ArmorSlotIndex);
                TryAppendRepairSlot(inv, InventoryModel.ShoesSlotIndex);
                for (int i = 0; i < inv.Capacity; i++)
                    TryAppendRepairSlot(inv, i);
            }

            List<RecipeDataSO> recipes = _playerCrafting.Model.GetRecipesForTier(_playerCrafting.AllRecipes, _activeStationTier);
            for (int i = 0; i < recipes.Count; i++)
            {
                _allActions.Add(new StationActionItem { IsRepair = false, RepairSlotIndex = -1, Recipe = recipes[i] });
            }
        }

        private void TryAppendRepairSlot(InventoryModel inv, int slotIndex)
        {
            InventorySlot slot = inv.GetSlot(slotIndex);
            if (slot == null || slot.IsEmpty) return;
            if (!(slot.item is EquipmentDataSO eq)) return;
            if (!eq.canRepairAtAnvil || eq.maxDurability <= 0 || slot.currentDurability >= eq.maxDurability) return;

            _allActions.Add(new StationActionItem { IsRepair = true, RepairSlotIndex = slotIndex, Recipe = null });
        }

        private StationGridSlotData BuildSlotData(StationActionItem act, bool selected)
        {
            if (act.IsRepair)
            {
                InventoryModel inv = _playerInventory.Model;
                InventorySlot slot = inv.GetSlot(act.RepairSlotIndex);
                EquipmentDataSO eq = slot.item as EquipmentDataSO;
                return new StationGridSlotData
                {
                    HasItem = true,
                    Icon = eq != null ? eq.icon : null,
                    ShortLabel = eq != null ? eq.displayName : "Sửa",
                    BadgeText = $"{slot.currentDurability}",
                    CanExecute = inv.CanRepairSlot(act.RepairSlotIndex),
                    IsSelected = selected
                };
            }

            RecipeDataSO r = act.Recipe;
            string badge = string.Empty;
            if (r.outputBuilding != null && r.outputBuilding.defenseCapCost > 0)
                badge = $"{r.outputBuilding.defenseCapCost}⚡";
            else if (r.spCost > 0)
                badge = $"{r.spCost}SP";
            else if (r.outputAmount > 1)
                badge = $"x{r.outputAmount}";

            return new StationGridSlotData
            {
                HasItem = true,
                Icon = r.outputItem != null ? r.outputItem.icon : null,
                ShortLabel = r.outputItem != null ? r.outputItem.displayName : r.recipeId,
                BadgeText = badge,
                CanExecute = _playerCrafting.Model.CanCraft(r, _activeStationTier),
                IsSelected = selected
            };
        }

        private bool CanExecuteAction(StationActionItem act)
        {
            if (act.IsRepair)
                return _playerInventory != null && _playerInventory.Model != null && _playerInventory.Model.CanRepairSlot(act.RepairSlotIndex);

            return _playerCrafting != null && _playerCrafting.Model != null && _playerCrafting.Model.CanCraft(act.Recipe, _activeStationTier);
        }

        private string BuildCompactActionInfo(StationActionItem act)
        {
            InventoryModel inv = _playerInventory != null ? _playerInventory.Model : null;
            StringBuilder sb = new StringBuilder();

            if (act.IsRepair && inv != null)
            {
                InventorySlot slot = inv.GetSlot(act.RepairSlotIndex);
                EquipmentDataSO eq = slot.item as EquipmentDataSO;
                sb.Append($"<b>[Sửa] {eq.displayName} ({slot.currentDurability}/{eq.maxDurability})</b> — ");
                AppendIngredients(sb, eq.repairIngredients, inv);
                return sb.ToString();
            }

            RecipeDataSO r = act.Recipe;
            string name = r.outputItem != null ? r.outputItem.displayName : r.recipeId;
            sb.Append($"<b>{name}</b> — ");
            AppendIngredients(sb, r.ingredients, inv);

            if (r.spCost > 0)
            {
                bool enoughSp = _playerCrafting.Wallet == null || _playerCrafting.Wallet.HasEnough(r.spCost);
                string hex = enoughSp ? "#9E5B08" : "#A62626";
                sb.Append($"  |  <color={hex}>{r.spCost} SP</color>");
            }

            return sb.ToString();
        }

        private static void AppendIngredients(StringBuilder sb, List<RecipeIngredient> ingredients, InventoryModel inv)
        {
            if (ingredients == null || ingredients.Count == 0)
            {
                sb.Append("Miễn phí");
                return;
            }

            for (int i = 0; i < ingredients.Count; i++)
            {
                RecipeIngredient ing = ingredients[i];
                if (ing.item == null || ing.amount <= 0) continue;
                int owned = inv != null ? inv.GetItemCount(ing.item) : 0;
                string hex = owned >= ing.amount ? "#1B6B2F" : "#A62626";
                if (i > 0) sb.Append("  |  ");
                sb.Append($"<color={hex}>{ing.item.displayName} {owned}/{ing.amount}</color>");
            }
        }

        private int GetTotalPages() => Mathf.Max(1, Mathf.CeilToInt(_allActions.Count / (float)CraftingPanelView.SlotsPerPage));

        private Color GetStationRibbonColor(int tier)
        {
            switch (tier)
            {
                case 1: return _worktableRibbonColor;
                case 2: return _factoryRibbonColor;
                case 3: return _labRibbonColor;
                case 4: return _anvilRibbonColor;
                default: return _worktableRibbonColor;
            }
        }

        private static string GetShortStationName(int tier)
        {
            switch (tier)
            {
                case 1: return "Worktable";
                case 2: return "Factory";
                case 3: return "Laboratory";
                case 4: return "Anvil";
                default: return string.Empty;
            }
        }

        private bool IsPlayerOutOfStationRange()
        {
            if (_activeStationBuilding == null || !_activeStationBuilding.gameObject.activeInHierarchy) return true;
            if (_targetSelector == null || _activeStationBuilding.WorldConfig == null) return false;

            float maxRange = _activeStationBuilding.WorldConfig.interactionRange;
            Vector2 playerPos = _targetSelector.transform.position;
            float dist = _activeStationCollider != null
                ? Vector2.Distance(playerPos, _activeStationCollider.ClosestPoint(playerPos))
                : Vector2.Distance(playerPos, _activeStationBuilding.transform.position);
            return dist > maxRange + 0.15f;
        }

        private void SubscribeWallet()
        {
            if (_walletSubscribed || _playerCrafting == null || _playerCrafting.Wallet == null) return;
            _playerCrafting.Wallet.OnSPChanged += HandleSpChanged;
            _walletSubscribed = true;
        }

        private static int ResolveStationTier(string stationKey, object stationData)
        {
            if (stationKey == "CraftingStation" && stationData is int tierInt) return Mathf.Clamp(tierInt, 1, 4);
            switch (stationKey)
            {
                case "Worktable": return 1;
                case "Factory": return 2;
                case "Laboratory": return 3;
                case "Anvil": return 4;
                default: return -1;
            }
        }
    }
}