using System;
using System.Collections.Generic;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Crafting;

namespace SurvivalGame.Gameplay.Pets
{
    /// <summary>
    /// Pure C# Model quản lý danh sách Pet đã mở khóa bằng SP và Pet đang triệu hồi.
    /// </summary>
    public class PetRosterModel
    {
        private readonly List<PetDataSO> _allPets;
        private readonly HashSet<string> _unlockedIds = new HashSet<string>();
        private readonly WalletModel _wallet;

        public IReadOnlyList<PetDataSO> AllPets => _allPets;
        public PetDataSO ActivePet { get; private set; }

        public event Action OnRosterChanged;
        public event Action<PetDataSO> OnActivePetChanged;

        public PetRosterModel(IReadOnlyList<PetDataSO> allPets, WalletModel wallet)
        {
            _allPets = new List<PetDataSO>();
            if (allPets != null)
            {
                for (int i = 0; i < allPets.Count; i++)
                {
                    if (allPets[i] != null)
                        _allPets.Add(allPets[i]);
                }
            }

            _wallet = wallet;
        }

        public bool IsUnlocked(PetDataSO pet)
        {
            if (pet == null) return false;
            return pet.unlockSpCost <= 0 || _unlockedIds.Contains(pet.petId);
        }

        public bool CanUnlock(PetDataSO pet)
        {
            if (pet == null || IsUnlocked(pet)) return false;
            return _wallet != null && _wallet.HasEnough(pet.unlockSpCost);
        }

        public bool TryUnlockPet(PetDataSO pet)
        {
            if (!CanUnlock(pet)) return false;

            if (!_wallet.TrySpendSP(pet.unlockSpCost))
                return false;

            _unlockedIds.Add(pet.petId);
            OnRosterChanged?.Invoke();

            // Nếu chưa triệu hồi Pet nào thì tự gọi Pet vừa mở khóa ra luôn
            if (ActivePet == null)
            {
                SummonPet(pet);
            }

            return true;
        }

        public bool SummonPet(PetDataSO pet)
        {
            if (pet == null || !IsUnlocked(pet)) return false;
            if (ActivePet == pet) return true;

            ActivePet = pet;
            OnActivePetChanged?.Invoke(ActivePet);
            OnRosterChanged?.Invoke();
            return true;
        }

        public void DismissPet()
        {
            if (ActivePet == null) return;

            ActivePet = null;
            OnActivePetChanged?.Invoke(null);
            OnRosterChanged?.Invoke();
        }

        public void UnlockDirectly(string petId)
        {
            if (string.IsNullOrEmpty(petId)) return;
            if (_unlockedIds.Add(petId))
                OnRosterChanged?.Invoke();
        }

        public IReadOnlyCollection<string> GetUnlockedIds() => _unlockedIds;
    }
}