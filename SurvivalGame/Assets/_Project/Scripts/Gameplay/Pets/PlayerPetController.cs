using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Crafting;

namespace SurvivalGame.Gameplay.Pets
{
    /// <summary>
    /// Triệu hồi đúng 1 Pet duy nhất đã được người chơi chọn ở Sảnh chờ (PetLoadoutSession)
    /// xuất hiện trong bán kính 1.5m cạnh Player ngay đầu trận (không đổi/mua giữa trận).
    /// </summary>
    public class PlayerPetController : MonoBehaviour
    {
        [Header("Danh sách 4 Pet & Cấu hình")]
        [SerializeField] private List<PetDataSO> _allPets = new List<PetDataSO>();
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private LayerMask _enemyLayerMask;

        [Header("Test trước Bước 12.1 (Để trống = đọc từ Sảnh chờ PetLoadoutSession)")]
        [SerializeField] private PetDataSO _lobbyLoadoutOverride;

        [Header("Theo dõi Runtime (Chỉ đọc)")]
        [SerializeField] private string _activePetName = "Không mang Pet";

        private PlayerCraftingController _craftingController;
        private BasePet _spawnedPetInstance;

        public PetRosterModel Roster { get; private set; }
        public BasePet ActivePetInstance => _spawnedPetInstance;

        private void Awake()
        {
            _craftingController = GetComponent<PlayerCraftingController>();
        }

        private void Start()
        {
            WalletModel wallet = _craftingController != null ? _craftingController.Wallet : null;
            Roster = new PetRosterModel(_allPets, wallet);
            Roster.OnActivePetChanged += HandleActivePetChanged;

            // Nạp danh sách Pet đã mở khóa ở Sảnh chờ
            for (int i = 0; i < _allPets.Count; i++)
            {
                PetDataSO pet = _allPets[i];
                if (pet != null && PetLoadoutSession.IsUnlockedInLobby(pet.petId))
                    Roster.UnlockDirectly(pet.petId);
            }

            // Triệu hồi đúng 1 Pet đã chọn trong Loadout Sảnh chờ
            PetDataSO chosenPet = ResolveStartingLoadoutPet();
            if (chosenPet != null)
            {
                Roster.UnlockDirectly(chosenPet.petId);
                Roster.SummonPet(chosenPet);
            }
        }

        private void OnDestroy()
        {
            if (Roster != null)
                Roster.OnActivePetChanged -= HandleActivePetChanged;
        }

        private PetDataSO ResolveStartingLoadoutPet()
        {
            if (_lobbyLoadoutOverride != null)
                return _lobbyLoadoutOverride;

            string savedId = PetLoadoutSession.EffectiveMatchPetId;
            if (string.IsNullOrEmpty(savedId)) return null;

            for (int i = 0; i < _allPets.Count; i++)
            {
                if (_allPets[i] != null && _allPets[i].petId == savedId)
                    return _allPets[i];
            }

            return null;
        }

        private void HandleActivePetChanged(PetDataSO newPet)
        {
            if (_spawnedPetInstance != null)
            {
                Destroy(_spawnedPetInstance.gameObject);
                _spawnedPetInstance = null;
            }

            if (newPet == null || newPet.prefab == null)
            {
                _activePetName = "Không mang Pet";
                return;
            }

            // Xuất hiện trong bán kính 1.5m quanh nhân vật
            Vector3 spawnPos = transform.position + new Vector3(-1.2f, 0f, 0f);
            spawnPos.z = 0f;

            GameObject petObj = Instantiate(newPet.prefab, spawnPos, Quaternion.identity);
            petObj.name = $"ActivePet_{newPet.petId}";

            _spawnedPetInstance = petObj.GetComponent<BasePet>();
            if (_spawnedPetInstance != null)
            {
                _spawnedPetInstance.Initialize(newPet, transform, _worldConfig, _enemyLayerMask);
            }

            _activePetName = newPet.displayName;
            Debug.Log($"[Pet] Xuất trận cùng thú cưng Loadout: {newPet.displayName}");
        }

#if UNITY_EDITOR
        [ContextMenu("Loadout Test: Mang Thú Khai Thác (Miner)")]
        private void TestEquipMiner() => EquipTestPetByType(PetType.Miner);

        [ContextMenu("Loadout Test: Mang Thú May Mắn (Lucky)")]
        private void TestEquipLucky() => EquipTestPetByType(PetType.Lucky);

        [ContextMenu("Loadout Test: Mang Thú Thợ Máy (Mechanic)")]
        private void TestEquipMechanic() => EquipTestPetByType(PetType.Mechanic);

        [ContextMenu("Loadout Test: Mang Thú Vệ Sĩ (Combat)")]
        private void TestEquipCombat() => EquipTestPetByType(PetType.Combat);

        [ContextMenu("Loadout Test: Không mang Pet (0/1)")]
        private void TestClearPet()
        {
            PetLoadoutSession.ClearSelectedPet();
            Roster?.DismissPet();
        }

        private void EquipTestPetByType(PetType type)
        {
            for (int i = 0; i < _allPets.Count; i++)
            {
                if (_allPets[i] != null && _allPets[i].petType == type)
                {
                    PetLoadoutSession.MarkUnlockedInLobby(_allPets[i].petId);
                    PetLoadoutSession.SelectPetForMatch(_allPets[i].petId);
                    if (Roster != null)
                    {
                        Roster.UnlockDirectly(_allPets[i].petId);
                        Roster.SummonPet(_allPets[i]);
                    }
                    return;
                }
            }
        }
#endif
    }
}