using System;
using System.Collections.Generic;
using UnityEngine;

namespace SurvivalGame.Data
{
    [Serializable]
    public struct RecipeIngredient
    {
        public ItemDataSO item;
        [Min(1)] public int amount;
    }

    [CreateAssetMenu(fileName = "NewRecipe", menuName = "SurvivalGame/Data/Recipe Data")]
    public class RecipeDataSO : ScriptableObject
    {
        [Header("Công thức chế tạo (Tier 0 - 4)")]
        public string recipeId;
        [Range(0, 4)] public int requiredStationTier;
        public List<RecipeIngredient> ingredients = new List<RecipeIngredient>();
        public int spCost;

        [Header("Thành phẩm (Chọn Item hoặc Building)")]
        public ItemDataSO outputItem;
        public int outputAmount = 1;
        public BuildingDataSO outputBuilding;
    }
}