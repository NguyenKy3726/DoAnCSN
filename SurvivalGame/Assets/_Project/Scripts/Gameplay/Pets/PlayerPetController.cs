using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Crafting;

namespace SurvivalGame.Gameplay.Pets
{
    /// <summary>
    /// Quản lý đội hình 4 Pet gắn trên Player: kết nối PetRosterModel với WalletModel
    /// và sinh/hủy thực thể BasePet đi theo Player trên bản đồ.
    /// </summary>
    public class PlayerPetController : MonoBehaviour
    {
        [Header("Danh sách 4 Pet & Cấu hình")]
        [SerializeField] private List<PetDataSO> _allPets = new List<PetDataSO>();
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private LayerMask _enemyLayerMask;

        [Header("Theo dõi Runtime (Chỉ đọc)")]
        [SerializeField] private string _activePetName = "Chưa gọi Pet";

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
        }

        private void OnDestroy()
        {
            if (Roster != null)
                Roster.OnActivePetChanged -= HandleActivePetChanged;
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
                _activePetName = "Chưa gọi Pet";
                return;
            }

            Vector3 spawnPos = transform.position + new Vector3(-1f, -0.5f, 0f);
            spawnPos.z = 0f;

            GameObject petObj = Instantiate(newPet.prefab, spawnPos, Quaternion.identity);
            petObj.name = $"ActivePet_{newPet.petId}";

            _spawnedPetInstance = petObj.GetComponent<BasePet>();
            if (_spawnedPetInstance != null)
            {
                _spawnedPetInstance.Initialize(newPet, transform, _worldConfig, _enemyLayerMask);
            }

            _activePetName = newPet.displayName;
            AudioEvents.RaiseSfx(SfxType.CraftSuccess, 0.85f);
            Debug.Log($"[Pet] Đã triệu hồi đồng hành: {newPet.displayName}");
        }

#if UNITY_EDITOR
        [ContextMenu("Test: Mở khóa toàn bộ 4 Pet miễn phí")]
        private void DebugUnlockAllPets()
        {
            if (Roster == null) return;
            foreach (PetDataSO pet in _allPets)
            {
                if (pet != null) Roster.UnlockDirectly(pet.petId);
            }
            Debug.Log("[Test] Đã mở khóa sẵn toàn bộ 4 Pet!");
        }
#endif
    }
}