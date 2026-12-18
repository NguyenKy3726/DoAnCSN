using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Inventory;

namespace SurvivalGame.Gameplay.Crafting
{
    [RequireComponent(typeof(PlayerInventoryController))]
    public class PlayerCraftingController : MonoBehaviour
    {
        [Header("Danh sách công thức & Ví SP")]
        [SerializeField] private List<RecipeDataSO> _allRecipes = new List<RecipeDataSO>();
        [SerializeField] private int _startingSP = 0;

        [Header("Theo dõi trực tiếp (Chỉ đọc)")]
        [SerializeField] private int _debugSP;

        private PlayerInventoryController _inventoryController;

        public WalletModel Wallet { get; private set; }
        public CraftingModel Model { get; private set; }
        public IReadOnlyList<RecipeDataSO> AllRecipes => _allRecipes;

        private void Awake()
        {
            _inventoryController = GetComponent<PlayerInventoryController>();

            int savedSP = GlobalWalletStore.CurrentSP;
            if (savedSP == 0 && _startingSP > 0)
            {
                savedSP = _startingSP;
                GlobalWalletStore.SetSP(savedSP);
            }

            Wallet = new WalletModel(savedSP);
            Wallet.OnSPChanged += sp =>
            {
                _debugSP = sp;
                GlobalWalletStore.SetSP(sp);
            };
            _debugSP = Wallet.CurrentSP;
        }


        private void OnEnable()
        {
            GameEvents.OnEnemyKilled += HandleEnemyKilled;
        }

        private void OnDisable()
        {
            GameEvents.OnEnemyKilled -= HandleEnemyKilled;
        }

        private void Start()
        {
            Model = new CraftingModel(_inventoryController.Model, Wallet);
        }

        private void HandleEnemyKilled(int spReward)
        {
            if (spReward <= 0 || Wallet == null) return;

            Wallet.AddSP(spReward);
            Debug.Log($"[SP] Hạ gục kẻ địch -> +{spReward} SP (Tổng ví: {Wallet.CurrentSP} SP)");
        }

        public bool Craft(RecipeDataSO recipe, int stationTier = 0)
        {
            if (Model == null || recipe == null) return false;

            bool success = Model.TryCraft(recipe, stationTier);
            if (success)
                AudioEvents.RaiseSfx(SfxType.CraftSuccess);

            string nameOut = recipe.outputItem != null ? recipe.outputItem.displayName : recipe.recipeId;
            Debug.Log(success
                ? $"[Crafting] Chế tạo thành công: {nameOut} x{recipe.outputAmount}"
                : $"[Crafting] Chưa đủ nguyên liệu / SP / Tier để chế tạo: {nameOut}");
            return success;
        }

        [ContextMenu("Test: Chế tạo công thức đầu tiên (Tier 0)")]
        private void TestCraftFirstRecipe()
        {
            if (_allRecipes.Count == 0)
            {
                Debug.LogWarning("[Crafting] Chưa kéo RecipeDataSO nào vào All Recipes!");
                return;
            }
            Craft(_allRecipes[0], stationTier: 0);
        }
    }
}