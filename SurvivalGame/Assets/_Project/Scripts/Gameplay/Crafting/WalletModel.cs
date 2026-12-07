using System;

namespace SurvivalGame.Gameplay.Crafting
{
    public class WalletModel
    {
        public int CurrentSP { get; private set; }
        public event Action<int> OnSPChanged;

        public WalletModel(int initialSP = 0)
        {
            CurrentSP = initialSP < 0 ? 0 : initialSP;
        }

        public bool HasEnough(int amount) => amount <= 0 || CurrentSP >= amount;

        public void AddSP(int amount)
        {
            if (amount <= 0) return;
            CurrentSP += amount;
            OnSPChanged?.Invoke(CurrentSP);
        }

        public bool TrySpendSP(int amount)
        {
            if (amount <= 0) return true;
            if (CurrentSP < amount) return false;

            CurrentSP -= amount;
            OnSPChanged?.Invoke(CurrentSP);
            return true;
        }
    }
}