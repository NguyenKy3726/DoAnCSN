using System.Collections.Generic;
using System.Text;
using UnityEngine;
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
    /// Tầng Presenter của bảng Chế tạo:
    /// - Bấm phím C: CHỈ hiện công thức chế tạo trực tiếp bằng Tay không (Tier 0).
    /// - Chuột phải vào trạm (Worktable T1 / Factory T2 / Lab T3 / Anvil T4): CHỈ hiện công thức của trạm đó.
    /// </summary>
    public class CraftingPresenter : MonoBehaviour
    {
        [Header("Tham chiếu MVP")]
        [SerializeField] private CraftingPanelView _view;
        [SerializeField] private PlayerCraftingController _playerCrafting;
        [SerializeField] private PlayerInventoryController _playerInventory;
        [SerializeField] private PlayerTargetSelector _targetSelector;

        [Header("Tùy chọn đóng bảng")]
        [SerializeField] private bool _closeOnClickOutside = true;

        [Header("Tên hiển thị 5 Bậc Trạm (Tier 0 -> 4)")]
        [SerializeField]
        private string[] _tierDisplayNames =
        {
            "Chế tạo tay không",
            "Bàn chế tạo (Worktable)",
            "Nhà máy (Factory)",
            "Phòng thí nghiệm (Laboratory)",
            "Đe rèn (Anvil)"
        };

        private readonly List<RecipeDataSO> _displayedRecipes = new List<RecipeDataSO>();
        private readonly List<CraftingRecipeRowData> _rowDataBuffer = new List<CraftingRecipeRowData>();

        private BaseBuilding _activeStationBuilding;
        private Collider2D _activeStationCollider;
        private int _activeStationTier; // 0 = Tay không; 1..4 = Trạm vật lý tương ứng
        private int _openedFrame = -1;
        private bool _walletSubscribed;

        private void OnEnable()
        {
            GameEvents.OnInventoryChanged += HandleInventoryChanged;
            InteractionUIEvents.OnStationPanelRequested += HandleStationPanelRequested;

            if (_view != null)
            {
                _view.OnCloseClicked += ClosePanel;
                _view.OnRecipeCraftClicked += HandleRecipeCraftClicked;
            }
        }

        private void Start()
        {
            if (_playerCrafting == null)
                _playerCrafting = FindFirstObjectByType<PlayerCraftingController>();

            if (_playerInventory == null && _playerCrafting != null)
                _playerInventory = _playerCrafting.GetComponent<PlayerInventoryController>();

            if (_targetSelector == null && _playerCrafting != null)
                _targetSelector = _playerCrafting.GetComponent<PlayerTargetSelector>();

            SubscribeWallet();
        }

        private void OnDisable()
        {
            GameEvents.OnInventoryChanged -= HandleInventoryChanged;
            InteractionUIEvents.OnStationPanelRequested -= HandleStationPanelRequested;

            if (_view != null)
            {
                _view.OnCloseClicked -= ClosePanel;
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
            if (UnityEngine.Time.timeScale <= 0f) return;

            var kb = Keyboard.current;
            if (kb != null)
            {
                // Phím C: bật/tắt bảng chế tạo tay không (CHỈ Tier 0)
                if (kb.cKey.wasPressedThisFrame)
                {
                    if (_view.IsOpen && _activeStationTier == 0) ClosePanel();
                    else OpenForStationTier(0);
                    return;
                }

                if (_view.IsOpen && kb.escapeKey.wasPressedThisFrame)
                {
                    ClosePanel();
                    return;
                }
            }

            if (!_view.IsOpen) return;

            if (_activeStationTier > 0 && _activeStationBuilding != null && IsPlayerOutOfStationRange())
            {
                ClosePanel();
                return;
            }

            if (Time.frameCount == _openedFrame) return;

            if (_closeOnClickOutside && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Vector2 mousePos = Mouse.current.position.ReadValue();
                if (!_view.IsScreenPointInsidePanel(mousePos))
                {
                    ClosePanel();
                }
            }
        }

        public void OpenForStationTier(int stationTier, BaseBuilding stationBuilding = null)
        {
            if (_view == null) return;

            SubscribeWallet();
            _activeStationBuilding = stationBuilding;
            _activeStationCollider = stationBuilding != null ? stationBuilding.GetComponent<Collider2D>() : null;
            _activeStationTier = Mathf.Clamp(stationTier, 0, 4);
            _openedFrame = Time.frameCount;

            _view.SetTierTabsVisible(false);
            _view.Show();
            RefreshView();
        }

        public void ClosePanel()
        {
            _activeStationBuilding = null;
            _activeStationCollider = null;
            if (_view != null) _view.Hide();
        }

        private void HandleStationPanelRequested(string stationKey, object stationData, GameObject interactor)
        {
            int targetTier = ResolveStationTier(stationKey, stationData);
            if (targetTier < 0) return;

            if (_view != null && _view.IsOpen && _activeStationTier == targetTier)
            {
                ClosePanel();
                return;
            }

            if (_playerCrafting == null && interactor != null)
                _playerCrafting = interactor.GetComponent<PlayerCraftingController>();

            if (_playerInventory == null && interactor != null)
                _playerInventory = interactor.GetComponent<PlayerInventoryController>();

            if (_targetSelector == null && interactor != null)
                _targetSelector = interactor.GetComponent<PlayerTargetSelector>();

            OpenForStationTier(targetTier, stationData as BaseBuilding);
        }

        private bool IsPlayerOutOfStationRange()
        {
            if (_activeStationBuilding == null || !_activeStationBuilding.gameObject.activeInHierarchy)
                return true;

            if (_targetSelector == null || _activeStationBuilding.WorldConfig == null)
                return false;

            float maxRange = _activeStationBuilding.WorldConfig.interactionRange;
            Vector2 playerPos = _targetSelector.transform.position;

            float dist = _activeStationCollider != null
                ? Vector2.Distance(playerPos, _activeStationCollider.ClosestPoint(playerPos))
                : Vector2.Distance(playerPos, _activeStationBuilding.transform.position);

            return dist > maxRange + 0.15f;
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
            _view.SetHeaderAndSP(stationLabel, currentSP);

            // Chỉ lấy đúng danh sách công thức thuộc bậc của trạm hiện tại (0 = Tay không; 1..4 = Trạm tương ứng)
            _displayedRecipes.Clear();
            List<RecipeDataSO> filtered = _playerCrafting.Model.GetRecipesForTier(_playerCrafting.AllRecipes, _activeStationTier);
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
            string buttonLabel = !hasEnoughSP ? "Thiếu SP"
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
    }
}