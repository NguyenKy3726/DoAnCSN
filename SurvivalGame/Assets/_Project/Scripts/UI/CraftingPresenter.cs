using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Inventory;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng Presenter của bảng Chế tạo: lọc công thức theo Tier 0-4 qua CraftingModel,
    /// đồng bộ nguyên liệu từ InventoryModel và SP từ WalletModel sang CraftingPanelView.
    /// </summary>
    public class CraftingPresenter : MonoBehaviour
    {
        [Header("Tham chiếu MVP")]
        [SerializeField] private CraftingPanelView _view;
        [SerializeField] private PlayerCraftingController _playerCrafting;
        [SerializeField] private PlayerInventoryController _playerInventory;

        [Header("Tùy chọn đóng bảng")]
        [SerializeField] private bool _closeOnClickOutside = true;

        [Header("Tên hiển thị 5 Bậc Trạm (Tier 0 -> 4)")]
        [SerializeField]
        private string[] _tierDisplayNames =
        {
            "Tay không (T0)",
            "Bàn chế tạo (T1)",
            "Nhà máy (T2)",
            "Phòng thí nghiệm (T3)",
            "Đe rèn (T4)"
        };

        private readonly List<RecipeDataSO> _displayedRecipes = new List<RecipeDataSO>();
        private readonly List<CraftingRecipeRowData> _rowDataBuffer = new List<CraftingRecipeRowData>();

        private int _activeStationTier; // Trạm thực tế Player đang đứng (0 = Tay không)
        private int _viewedTier;        // Tab Tier đang xem trên UI
        private int _openedFrame = -1;
        private bool _walletSubscribed;

        private void OnEnable()
        {
            GameEvents.OnInventoryChanged += HandleInventoryChanged;
            InteractionUIEvents.OnStationPanelRequested += HandleStationPanelRequested;

            if (_view != null)
            {
                _view.OnCloseClicked += ClosePanel;
                _view.OnTierTabClicked += HandleTierTabClicked;
                _view.OnRecipeCraftClicked += HandleRecipeCraftClicked;
            }
        }

        private void Start()
        {
            if (_playerCrafting == null)
                _playerCrafting = FindFirstObjectByType<PlayerCraftingController>();

            if (_playerInventory == null && _playerCrafting != null)
                _playerInventory = _playerCrafting.GetComponent<PlayerInventoryController>();

            SubscribeWallet();
        }

        private void OnDisable()
        {
            GameEvents.OnInventoryChanged -= HandleInventoryChanged;
            InteractionUIEvents.OnStationPanelRequested -= HandleStationPanelRequested;

            if (_view != null)
            {
                _view.OnCloseClicked -= ClosePanel;
                _view.OnTierTabClicked -= HandleTierTabClicked;
                _view.OnRecipeCraftClicked -= HandleRecipeCraftClicked;
            }
        }

        private void OnDestroy()
        {
            if (_walletSubscribed && _playerCrafting != null && _playerCrafting.Wallet != null)
            {
                _playerCrafting.Wallet.OnSPChanged -= HandleSPChanged;
                _walletSubscribed = false;
            }
        }

        private void Update()
        {
            if (_view == null) return;

            var kb = Keyboard.current;
            if (kb != null)
            {
                // Phím C: bật/tắt bảng chế tạo tay không (Tier 0)
                if (kb.cKey.wasPressedThisFrame)
                {
                    if (_view.IsOpen) ClosePanel();
                    else OpenForStationTier(0);
                    return;
                }

                if (_view.IsOpen && kb.escapeKey.wasPressedThisFrame)
                {
                    ClosePanel();
                    return;
                }
            }

            if (!_view.IsOpen || Time.frameCount == _openedFrame) return;

            if (_closeOnClickOutside && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Vector2 mousePos = Mouse.current.position.ReadValue();
                if (!_view.IsScreenPointInsidePanel(mousePos))
                {
                    ClosePanel();
                }
            }
        }

        /// <summary>
        /// Mở bảng chế tạo với bậc trạm đang đứng (0 = Tay không, 1..4 = Trạm tương ứng).
        /// </summary>
        public void OpenForStationTier(int stationTier)
        {
            if (_view == null) return;

            SubscribeWallet();
            _activeStationTier = Mathf.Clamp(stationTier, 0, 4);
            _viewedTier = _activeStationTier;
            _openedFrame = Time.frameCount;

            _view.Show();
            RefreshView();
        }

        public void ClosePanel()
        {
            if (_view != null) _view.Hide();
        }

        private void HandleStationPanelRequested(string stationKey, object stationData, GameObject interactor)
        {
            int targetTier = ResolveStationTier(stationKey, stationData);
            if (targetTier < 0) return;

            if (_playerCrafting == null && interactor != null)
                _playerCrafting = interactor.GetComponent<PlayerCraftingController>();

            if (_playerInventory == null && interactor != null)
                _playerInventory = interactor.GetComponent<PlayerInventoryController>();

            OpenForStationTier(targetTier);
        }

        private void HandleTierTabClicked(int tier)
        {
            _viewedTier = Mathf.Clamp(tier, 0, 4);
            RefreshView();
        }

        private void HandleRecipeCraftClicked(int rowIndex)
        {
            if (_playerCrafting == null || rowIndex < 0 || rowIndex >= _displayedRecipes.Count)
                return;

            RecipeDataSO recipe = _displayedRecipes[rowIndex];
            if (_playerCrafting.Craft(recipe, _activeStationTier))
            {
                RefreshView();
            }
        }

        private void HandleInventoryChanged()
        {
            if (_view != null && _view.IsOpen)
                RefreshView();
        }

        private void HandleSPChanged(int newSP)
        {
            if (_view != null && _view.IsOpen)
                RefreshView();
        }

        private void RefreshView()
        {
            if (_view == null || _playerCrafting == null || _playerCrafting.Model == null)
                return;

            int currentSP = _playerCrafting.Wallet != null ? _playerCrafting.Wallet.CurrentSP : 0;
            string stationLabel = GetTierName(_activeStationTier);
            _view.SetHeaderAndSP($"CHẾ TẠO — Đang tại: {stationLabel}", currentSP);
            _view.SetSelectedTierTab(_viewedTier);

            _displayedRecipes.Clear();
            List<RecipeDataSO> filtered = _playerCrafting.Model.GetRecipesForTier(_playerCrafting.AllRecipes, _viewedTier);
            _displayedRecipes.AddRange(filtered);

            _rowDataBuffer.Clear();
            for (int i = 0; i < _displayedRecipes.Count; i++)
            {
                _rowDataBuffer.Add(BuildRowData(_displayedRecipes[i]));
            }

            _view.RenderRecipes(_rowDataBuffer);
        }

        private CraftingRecipeRowData BuildRowData(RecipeDataSO recipe)
        {
            InventoryModel inv = _playerInventory != null ? _playerInventory.Model : null;
            WalletModel wallet = _playerCrafting.Wallet;
            CraftingModel crafting = _playerCrafting.Model;

            bool rightStation = recipe.requiredStationTier == 0 || _activeStationTier == recipe.requiredStationTier;
            bool hasEnoughSP = wallet == null || wallet.HasEnough(recipe.spCost);
            bool hasEnoughItems = true;

            StringBuilder ingBuilder = new StringBuilder();
            if (recipe.ingredients != null)
            {
                for (int i = 0; i < recipe.ingredients.Count; i++)
                {
                    RecipeIngredient ing = recipe.ingredients[i];
                    if (ing.item == null || ing.amount <= 0) continue;

                    int owned = inv != null ? inv.GetItemCount(ing.item) : 0;
                    bool enough = owned >= ing.amount;
                    if (!enough) hasEnoughItems = false;

                    string hex = enough ? "#6BFF8B" : "#FF6B6B";
                    if (ingBuilder.Length > 0) ingBuilder.Append("  |  ");
                    ingBuilder.Append($"<color={hex}>{ing.item.displayName}: {owned}/{ing.amount}</color>");
                }
            }

            string outputName = recipe.outputItem != null
                ? recipe.outputItem.displayName
                : (recipe.outputBuilding != null ? recipe.outputBuilding.displayName : recipe.recipeId);

            string title = recipe.outputAmount > 1 ? $"{outputName} x{recipe.outputAmount}" : outputName;
            Sprite icon = recipe.outputItem != null ? recipe.outputItem.icon : null;

            string spText = recipe.spCost > 0
                ? $"<color={(hasEnoughSP ? "#FFE066" : "#FF6B6B")}>SP: {recipe.spCost}</color>"
                : "SP: 0";

            bool canCraft = crafting.CanCraft(recipe, _activeStationTier);
            string buttonLabel = !rightStation ? $"Cần {GetTierName(recipe.requiredStationTier)}"
                               : !hasEnoughSP ? "Thiếu SP"
                               : !hasEnoughItems ? "Thiếu nguyên liệu"
                               : "Chế tạo";

            return new CraftingRecipeRowData
            {
                Icon = icon,
                Title = title,
                IngredientsInfo = ingBuilder.Length > 0 ? ingBuilder.ToString() : "Miễn phí",
                SpCostInfo = spText,
                CanCraft = canCraft,
                ButtonLabel = buttonLabel
            };
        }

        private void SubscribeWallet()
        {
            if (_walletSubscribed || _playerCrafting == null || _playerCrafting.Wallet == null)
                return;

            _playerCrafting.Wallet.OnSPChanged += HandleSPChanged;
            _walletSubscribed = true;
        }

        private string GetTierName(int tier)
        {
            if (_tierDisplayNames != null && tier >= 0 && tier < _tierDisplayNames.Length)
                return _tierDisplayNames[tier];

            return $"Tier {tier}";
        }

        private static int ResolveStationTier(string stationKey, object stationData)
        {
            if (stationKey == "CraftingStation" && stationData is int tierInt)
                return Mathf.Clamp(tierInt, 0, 4);

            switch (stationKey)
            {
                case "Worktable": return 1;
                case "Factory": return 2;
                case "Laboratory": return 3;
                case "Anvil": return 4;
                default: return -1;
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Test: Mở bảng Chế tạo tại Trạm Tier 1 (Worktable)")]
        private void DebugOpenTier1() => OpenForStationTier(1);

        [ContextMenu("Test: Mở bảng Chế tạo tại Trạm Tier 2 (Factory)")]
        private void DebugOpenTier2() => OpenForStationTier(2);

        [ContextMenu("Test: Cộng +100 SP vào Ví")]
        private void DebugAdd100SP() => _playerCrafting?.Wallet?.AddSP(100);
#endif
    }
}