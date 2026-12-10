using System.Collections.Generic;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;

namespace SurvivalGame.Gameplay.Crafting
{
    public class CraftingModel
    {
        private readonly InventoryModel _inventory;
        private readonly WalletModel _wallet;

        public CraftingModel(InventoryModel inventory, WalletModel wallet)
        {
            _inventory = inventory;
            _wallet = wallet;
        }

        public bool CanCraft(RecipeDataSO recipe, int availableStationTier)
        {
            if (recipe == null || _inventory == null || _wallet == null) return false;

            // 1. Kiểm tra phân quyền Tier (0: Tay không chế mọi lúc; 1-4: phải đứng đúng trạm tương ứng)
            if (recipe.requiredStationTier > 0 && availableStationTier != recipe.requiredStationTier)
                return false;

            // 2. Kiểm tra đủ SP
            if (!_wallet.HasEnough(recipe.spCost)) return false;

            // 3. Kiểm tra đủ từng nguyên liệu trong túi 32 ô
            foreach (RecipeIngredient ing in recipe.ingredients)
            {
                if (ing.item == null || !_inventory.HasEnough(ing.item, ing.amount))
                    return false;
            }

            return true;
        }

        public bool TryCraft(RecipeDataSO recipe, int availableStationTier)
        {
            if (!CanCraft(recipe, availableStationTier)) return false;

            if (recipe.spCost > 0)
            {
                _wallet.TrySpendSP(recipe.spCost);
            }

            foreach (RecipeIngredient ing in recipe.ingredients)
            {
                _inventory.RemoveItem(ing.item, ing.amount);
            }

            if (recipe.outputItem != null)
            {
                _inventory.AddItem(recipe.outputItem, recipe.outputAmount);
            }

            return true;
        }

        public List<RecipeDataSO> GetRecipesForTier(IReadOnlyList<RecipeDataSO> allRecipes, int stationTier)
        {
            var result = new List<RecipeDataSO>();
            if (allRecipes == null) return result;

            for (int i = 0; i < allRecipes.Count; i++)
            {
                if (allRecipes[i] != null && allRecipes[i].requiredStationTier == stationTier)
                {
                    result.Add(allRecipes[i]);
                }
            }
            return result;
        }
    }
}