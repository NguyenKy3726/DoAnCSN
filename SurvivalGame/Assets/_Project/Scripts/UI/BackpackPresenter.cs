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
    /// Tầng Presenter điều phối bảng Ba lô 24 ô (8..31) + 2 ô Trang bị Giáp/Giày (32..33)
    /// + đồng bộ Kéo-thả 2 chiều với Hotbar (0..7) & Chế tạo tay không Tier 0.
    /// </summary>
    public class BackpackPresenter : MonoBehaviour
    {
        [Header("Tham chiếu MVP")]
        [SerializeField] private BackpackPanelView _view;
        [SerializeField] private PlayerInventoryController _playerInventory;
        [SerializeField] private PlayerCraftingController _playerCrafting;

        private readonly List<RecipeDataSO> _tier0Recipes = new List<RecipeDataSO>();
        private readonly List<HandcraftIconData> _handcraftBuffer = new List<HandcraftIconData>();

        private int _selectedRecipeIndex;
        private int _selectedInventorySlot = -1; // Hỗ trợ 0..31 và 32..33

        private void OnEnable()
        {
            GameEvents.OnInventoryChanged += HandleInventoryChanged;
            GameEvents.OnEquipmentChanged += HandleInventoryChanged;

            if (_view != null)
            {
                _view.OnHandcraftSlotClicked += HandleHandcraftSlotClicked;
                _view.OnCraftOkClicked += HandleCraftOkClicked;
                _view.OnBagSlotClicked += HandleBagSlotClicked;
                _view.OnEquipmentSlotClicked += HandleEquipmentSlotClicked;
                _view.OnSlotDragDropped += HandleSlotDragDropped;
                _view.OnTrashSlotDropped += HandleTrashSlotDropped;
                _view.OnTrashClicked += HandleTrashClicked;
                _view.OnSplitHalfClicked += HandleSplitHalfClicked;
            }
        }

        private void OnDisable()
        {
            GameEvents.OnInventoryChanged -= HandleInventoryChanged;
            GameEvents.OnEquipmentChanged -= HandleInventoryChanged;

            if (_view != null)
            {
                _view.OnHandcraftSlotClicked -= HandleHandcraftSlotClicked;
                _view.OnCraftOkClicked -= HandleCraftOkClicked;
                _view.OnBagSlotClicked -= HandleBagSlotClicked;
                _view.OnEquipmentSlotClicked -= HandleEquipmentSlotClicked;
                _view.OnSlotDragDropped -= HandleSlotDragDropped;
                _view.OnTrashSlotDropped -= HandleTrashSlotDropped;
                _view.OnTrashClicked -= HandleTrashClicked;
                _view.OnSplitHalfClicked -= HandleSplitHalfClicked;
            }
        }

        private void Start()
        {
            if (_playerInventory == null)
                _playerInventory = FindFirstObjectByType<PlayerInventoryController>();

            if (_playerCrafting == null && _playerInventory != null)
                _playerCrafting = _playerInventory.GetComponent<PlayerCraftingController>();
        }

        private void Update()
        {
            if (_view == null || UnityEngine.Time.timeScale <= 0f) return;

            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.cKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)
            {
                TogglePanel();
                return;
            }

            if (_view.IsOpen && kb.escapeKey.wasPressedThisFrame)
            {
                ClosePanel();
            }
        }

        public void TogglePanel()
        {
            if (_view == null) return;
            if (_view.IsOpen) ClosePanel();
            else OpenPanel();
        }

        public void OpenPanel()
        {
            if (_view == null) return;
            _selectedInventorySlot = -1;
            _view.Show();
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.8f);
            RefreshAll();
        }

        public void ClosePanel()
        {
            _selectedInventorySlot = -1;
            _view?.Hide();
        }

        public void SelectSlotForTools(int globalSlotIndex)
        {
            if (_view == null || !_view.IsOpen) return;
            if (_playerInventory == null || _playerInventory.Model == null) return;

            InventorySlot slot = _playerInventory.Model.GetSlot(globalSlotIndex);
            _selectedInventorySlot = (slot != null && !slot.IsEmpty) ? globalSlotIndex : -1;
            RefreshEquipmentSlots();
            RefreshBagSlots();
        }

        private void HandleInventoryChanged()
        {
            if (_view != null && _view.IsOpen)
                RefreshAll();
        }

        private void HandleHandcraftSlotClicked(int recipeIndex)
        {
            if (recipeIndex < 0 || recipeIndex >= _tier0Recipes.Count) return;
            _selectedRecipeIndex = recipeIndex;
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.65f);
            RefreshHandcraft();
        }

        private void HandleCraftOkClicked()
        {
            if (_playerCrafting == null || _selectedRecipeIndex < 0 || _selectedRecipeIndex >= _tier0Recipes.Count)
                return;

            RecipeDataSO recipe = _tier0Recipes[_selectedRecipeIndex];
            if (_playerCrafting.Craft(recipe, stationTier: 0))
            {
                RefreshAll();
            }
        }

        private void HandleBagSlotClicked(int bagIndex)
        {
            int realSlotIndex = InventoryModel.HotbarSize + bagIndex;

            // Nếu bấm lại đúng ô Giáp/Giày đang chọn -> mặc nhanh vào ô Trang bị
            if (_selectedInventorySlot == realSlotIndex &&
                _playerInventory != null && _playerInventory.Model != null &&
                _playerInventory.Model.TryEquipFromInventory(realSlotIndex))
            {
                _selectedInventorySlot = -1;
                AudioEvents.RaiseSfx(SfxType.BuildPlace, 0.75f);
                RefreshAll();
                return;
            }

            SelectSlotForTools(realSlotIndex);
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.6f);
        }

        private void HandleEquipmentSlotClicked(int equipSlotIndex)
        {
            if (_playerInventory == null || _playerInventory.Model == null) return;

            // Bấm vào ô Giáp/Giày đang mặc -> tháo nhanh về ô trống trong túi
            if (_playerInventory.Model.TryUnequipToInventory(equipSlotIndex))
            {
                _selectedInventorySlot = -1;
                AudioEvents.RaiseSfx(SfxType.UiClick, 0.75f);
                RefreshAll();
            }
            else
            {
                SelectSlotForTools(equipSlotIndex);
            }
        }

        private void HandleSlotDragDropped(int fromGlobalIndex, int toGlobalIndex)
        {
            if (_playerInventory == null || _playerInventory.Model == null) return;

            if (_playerInventory.Model.SwapOrMergeSlots(fromGlobalIndex, toGlobalIndex))
            {
                _selectedInventorySlot = toGlobalIndex;
                AudioEvents.RaiseSfx(SfxType.UiClick, 0.7f);
                RefreshAll();
            }
        }

        private void HandleTrashSlotDropped(int globalSlotIndex)
        {
            if (_playerInventory == null || _playerInventory.Model == null) return;

            if (_playerInventory.Model.DeleteSlot(globalSlotIndex))
            {
                if (_selectedInventorySlot == globalSlotIndex)
                    _selectedInventorySlot = -1;

                AudioEvents.RaiseSfx(SfxType.UiClick, 0.8f);
                RefreshAll();
            }
        }

        private void HandleTrashClicked()
        {
            if (_selectedInventorySlot < 0 || _playerInventory == null || _playerInventory.Model == null) return;

            if (_playerInventory.Model.DeleteSlot(_selectedInventorySlot))
            {
                _selectedInventorySlot = -1;
                AudioEvents.RaiseSfx(SfxType.UiClick, 0.8f);
                RefreshAll();
            }
        }

        private void HandleSplitHalfClicked()
        {
            if (_selectedInventorySlot < 0 || _playerInventory == null || _playerInventory.Model == null) return;

            if (_playerInventory.Model.SplitHalfSlot(_selectedInventorySlot))
            {
                AudioEvents.RaiseSfx(SfxType.UiClick, 0.75f);
                RefreshAll();
            }
        }

        private void RefreshAll()
        {
            RefreshEquipmentSlots();
            RefreshHandcraft();
            RefreshBagSlots();
        }

        private void RefreshEquipmentSlots()
        {
            if (_view == null || _playerInventory == null || _playerInventory.Model == null) return;

            InventoryModel inv = _playerInventory.Model;
            RenderSingleEquipment(inv.ArmorSlot, InventoryModel.ArmorSlotIndex);
            RenderSingleEquipment(inv.ShoesSlot, InventoryModel.ShoesSlotIndex);
        }

        private void RenderSingleEquipment(InventorySlot slot, int globalIndex)
        {
            bool hasItem = slot != null && !slot.IsEmpty;
            bool selected = (_selectedInventorySlot == globalIndex);
            string badge = (hasItem && slot.item is EquipmentDataSO eq && eq.maxDurability > 0)
                ? slot.currentDurability.ToString()
                : string.Empty;

            _view.RenderEquipmentSlot(
                globalIndex,
                hasItem ? slot.item.icon : null,
                hasItem ? slot.item.displayName : string.Empty,
                badge,
                hasItem,
                selected);
        }

        private void RefreshHandcraft()
        {
            if (_view == null || _playerCrafting == null || _playerCrafting.Model == null) return;

            _tier0Recipes.Clear();
            List<RecipeDataSO> raw = _playerCrafting.Model.GetRecipesForTier(_playerCrafting.AllRecipes, 0);
            int maxIcons = _view.HandcraftSlotCount;
            for (int i = 0; i < raw.Count && i < maxIcons; i++)
                _tier0Recipes.Add(raw[i]);

            if (_selectedRecipeIndex >= _tier0Recipes.Count)
                _selectedRecipeIndex = 0;

            _handcraftBuffer.Clear();
            for (int i = 0; i < _tier0Recipes.Count; i++)
            {
                RecipeDataSO r = _tier0Recipes[i];
                _handcraftBuffer.Add(new HandcraftIconData
                {
                    Icon = r.outputItem != null ? r.outputItem.icon : null,
                    ShortLabel = r.outputItem != null ? r.outputItem.displayName : r.recipeId,
                    CanCraft = _playerCrafting.Model.CanCraft(r, 0),
                    IsSelected = (i == _selectedRecipeIndex)
                });
            }

            string info = "Chưa có công thức tay không.";
            bool canCraft = false;

            if (_tier0Recipes.Count > 0)
            {
                RecipeDataSO sel = _tier0Recipes[_selectedRecipeIndex];
                canCraft = _playerCrafting.Model.CanCraft(sel, 0);
                info = BuildCompactRecipeInfo(sel);
            }

            _view.RenderHandcraftGrid(_handcraftBuffer, info, canCraft);
        }

        private void RefreshBagSlots()
        {
            if (_view == null || _playerInventory == null || _playerInventory.Model == null) return;

            InventoryModel inv = _playerInventory.Model;
            int bagCount = _view.BagSlotCount;

            for (int i = 0; i < bagCount; i++)
            {
                int realIdx = InventoryModel.HotbarSize + i;
                InventorySlot slot = inv.GetSlot(realIdx);
                bool selected = (_selectedInventorySlot == realIdx);

                if (slot == null || slot.IsEmpty)
                {
                    _view.UpdateBagSlotEmpty(i, selected);
                }
                else
                {
                    string badge = (slot.item is EquipmentDataSO eq && eq.maxDurability > 0)
                        ? slot.currentDurability.ToString()
                        : (slot.quantity > 1 ? slot.quantity.ToString() : string.Empty);

                    _view.UpdateBagSlotItem(i, slot.item.icon, slot.item.displayName, badge, selected);
                }
            }

            InventorySlot active = _selectedInventorySlot >= 0 ? inv.GetSlot(_selectedInventorySlot) : null;
            bool canTrash = active != null && !active.IsEmpty;
            bool canSplit = canTrash
                         && !InventoryModel.IsEquipmentSlotIndex(_selectedInventorySlot)
                         && active.quantity >= 2
                         && !(active.item is EquipmentDataSO);
            _view.SetBagActionsInteractable(canTrash, canSplit);
        }

        private string BuildCompactRecipeInfo(RecipeDataSO recipe)
        {
            InventoryModel inv = _playerInventory != null ? _playerInventory.Model : null;
            string outName = recipe.outputItem != null ? recipe.outputItem.displayName : recipe.recipeId;

            StringBuilder sb = new StringBuilder();
            sb.Append($"<b>{outName}</b> — ");

            if (recipe.ingredients != null && recipe.ingredients.Count > 0)
            {
                for (int i = 0; i < recipe.ingredients.Count; i++)
                {
                    RecipeIngredient ing = recipe.ingredients[i];
                    if (ing.item == null) continue;
                    int owned = inv != null ? inv.GetItemCount(ing.item) : 0;
                    string hex = owned >= ing.amount ? "#1B6B2F" : "#A62626";
                    if (i > 0) sb.Append("  |  ");
                    sb.Append($"<color={hex}>{ing.item.displayName} {owned}/{ing.amount}</color>");
                }
            }

            return sb.ToString();
        }
    }
}