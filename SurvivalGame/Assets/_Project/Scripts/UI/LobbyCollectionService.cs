using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Pets;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Systems.Save;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Lớp nghiệp vụ Pure C# (0 phụ thuộc UnityEngine.UI hay TMPro):
    /// Quản lý mở khóa, chọn Loadout Nhân vật / Thú cưng, quay Gacha SP không trùng và lưu Meta vào JSON.
    /// </summary>
    public sealed class LobbyCollectionService
    {
        private readonly WorldConfigSO _worldConfig;
        private readonly IReadOnlyList<CharacterDataSO> _characters;
        private readonly IReadOnlyList<PetDataSO> _pets;

        private readonly List<CharacterDataSO> _lockedCharsBuffer = new List<CharacterDataSO>(8);
        private readonly List<PetDataSO> _lockedPetsBuffer = new List<PetDataSO>(8);

        public IReadOnlyList<CharacterDataSO> Characters => _characters;
        public IReadOnlyList<PetDataSO> Pets => _pets;

        public LobbyCollectionService(
            WorldConfigSO worldConfig,
            IReadOnlyList<CharacterDataSO> characters,
            IReadOnlyList<PetDataSO> pets)
        {
            _worldConfig = worldConfig;
            _characters = characters ?? new List<CharacterDataSO>();
            _pets = pets ?? new List<PetDataSO>();
        }

        public int CharacterGachaSpCost => _worldConfig != null ? Mathf.Max(0, _worldConfig.characterGachaSpCost) : 1000;
        public int PetGachaSpCost => _worldConfig != null ? Mathf.Max(0, _worldConfig.petGachaSpCost) : 1000;

        public static bool IsCharacterUnlocked(CharacterDataSO c)
        {
            return c != null && (c.isDefaultUnlocked || CharacterLoadoutSession.IsUnlockedInLobby(c.characterId));
        }

        public static bool IsPetUnlocked(PetDataSO p)
        {
            return p != null && (p.unlockSpCost <= 0 || PetLoadoutSession.IsUnlockedInLobby(p.petId));
        }

        public CharacterDataSO GetSelectedCharacter()
        {
            string id = CharacterLoadoutSession.SelectedCharacterId;
            CharacterDataSO fallback = null;

            for (int i = 0; i < _characters.Count; i++)
            {
                CharacterDataSO c = _characters[i];
                if (c == null) continue;
                if (c.isDefaultUnlocked || c.characterId == CharacterLoadoutSession.DefaultCharacterId)
                    fallback = c;
                if (c.characterId == id && IsCharacterUnlocked(c))
                    return c;
            }

            return fallback != null ? fallback : (_characters.Count > 0 ? _characters[0] : null);
        }

        public PetDataSO GetSelectedPet()
        {
            string id = PetLoadoutSession.SelectedPetId;
            if (string.IsNullOrEmpty(id)) return null;

            for (int i = 0; i < _pets.Count; i++)
            {
                if (_pets[i] != null && _pets[i].petId == id)
                    return _pets[i];
            }
            return null;
        }

        public int FindCharacterIndex(string characterId)
        {
            for (int i = 0; i < _characters.Count; i++)
            {
                if (_characters[i] != null && _characters[i].characterId == characterId)
                    return i;
            }
            return 0;
        }

        public int FindPetIndex(string petId)
        {
            if (string.IsNullOrEmpty(petId)) return -1;
            for (int i = 0; i < _pets.Count; i++)
            {
                if (_pets[i] != null && _pets[i].petId == petId)
                    return i;
            }
            return -1;
        }

        public void GetCharacterGachaCounts(out int remainingLocked, out int totalGachaUnlockable)
        {
            CollectLockedCharacters(_lockedCharsBuffer);
            remainingLocked = _lockedCharsBuffer.Count;
            totalGachaUnlockable = 0;

            for (int i = 0; i < _characters.Count; i++)
            {
                if (_characters[i] != null && !_characters[i].isDefaultUnlocked)
                    totalGachaUnlockable++;
            }
        }

        public void GetPetGachaCounts(out int remainingLocked, out int totalGachaUnlockable)
        {
            CollectLockedPets(_lockedPetsBuffer);
            remainingLocked = _lockedPetsBuffer.Count;
            totalGachaUnlockable = 0;

            for (int i = 0; i < _pets.Count; i++)
            {
                if (_pets[i] != null && _pets[i].unlockSpCost > 0)
                    totalGachaUnlockable++;
            }
        }

        public bool TrySelectCharacter(CharacterDataSO character, out string lockedHint)
        {
            lockedHint = string.Empty;
            if (character == null) return false;

            if (!IsCharacterUnlocked(character))
            {
                lockedHint = "Chưa sở hữu! Hãy chuyển sang Tab Xúc xắc (Gacha) ở trên để quay mở khóa.";
                return false;
            }

            if (CharacterLoadoutSession.SelectedCharacterId != character.characterId)
            {
                CharacterLoadoutSession.SelectCharacterForMatch(character.characterId);
                SaveMetaToJson();
            }
            return true;
        }

        public bool TryToggleOrSelectPet(PetDataSO pet, out string lockedHint)
        {
            lockedHint = string.Empty;
            if (pet == null) return false;

            if (!IsPetUnlocked(pet))
            {
                lockedHint = "Chưa sở hữu! Hãy chuyển sang Tab Xúc xắc (Gacha) ở trên để quay mở khóa.";
                return false;
            }

            if (PetLoadoutSession.SelectedPetId == pet.petId)
                PetLoadoutSession.ClearSelectedPet();
            else
                PetLoadoutSession.SelectPetForMatch(pet.petId);

            SaveMetaToJson();
            return true;
        }

        public bool TryRollCharacterGacha(out CharacterDataSO wonCharacter, out string statusMessage)
        {
            wonCharacter = null;
            CollectLockedCharacters(_lockedCharsBuffer);

            if (_lockedCharsBuffer.Count == 0)
            {
                statusMessage = "Bạn đã mở khóa trọn bộ Nhân vật!";
                return false;
            }

            int spCost = CharacterGachaSpCost;
            if (!GlobalWalletStore.TrySpendSP(spCost))
            {
                statusMessage = $"Chưa đủ SP! Cần {spCost:N0} SP (Sinh tồn qua mỗi ngày & tiêu diệt Zombie để nhận SP).";
                return false;
            }

            wonCharacter = _lockedCharsBuffer[Random.Range(0, _lockedCharsBuffer.Count)];
            CharacterLoadoutSession.MarkUnlockedInLobby(wonCharacter.characterId);
            SaveMetaToJson();

            statusMessage = $"Mở khóa thành công Nhân vật: {wonCharacter.displayName}!";
            return true;
        }

        public bool TryRollPetGacha(out PetDataSO wonPet, out string statusMessage)
        {
            wonPet = null;
            CollectLockedPets(_lockedPetsBuffer);

            if (_lockedPetsBuffer.Count == 0)
            {
                statusMessage = "Bạn đã mở khóa trọn bộ Thú cưng!";
                return false;
            }

            int spCost = PetGachaSpCost;
            if (!GlobalWalletStore.TrySpendSP(spCost))
            {
                statusMessage = $"Chưa đủ SP! Cần {spCost:N0} SP (Sinh tồn qua mỗi ngày & tiêu diệt Zombie để nhận SP).";
                return false;
            }

            wonPet = _lockedPetsBuffer[Random.Range(0, _lockedPetsBuffer.Count)];
            PetLoadoutSession.MarkUnlockedInLobby(wonPet.petId);
            if (string.IsNullOrEmpty(PetLoadoutSession.SelectedPetId))
                PetLoadoutSession.SelectPetForMatch(wonPet.petId);

            SaveMetaToJson();
            statusMessage = $"Mở khóa thành công Thú cưng: {wonPet.displayName}!";
            return true;
        }

        public void EquipWonReward(bool isCharacter, string rewardId)
        {
            if (string.IsNullOrEmpty(rewardId)) return;

            if (isCharacter)
                CharacterLoadoutSession.SelectCharacterForMatch(rewardId);
            else
                PetLoadoutSession.SelectPetForMatch(rewardId);

            SaveMetaToJson();
        }

        public void SaveMetaToJson()
        {
            SaveLoadStatus status = JsonSaveService.TryLoad(out GameSaveData existing);
            GameSaveData data = ((status == SaveLoadStatus.LoadedPrimary || status == SaveLoadStatus.RestoredFromBackup) && existing != null)
                ? existing
                : new GameSaveData { hasActiveMatch = false };

            data.globalSP = GlobalWalletStore.CurrentSP;
            data.unlockedPetIds = PetLoadoutSession.GetUnlockedPetIds();
            data.selectedPetId = PetLoadoutSession.SelectedPetId;
            data.unlockedCharacterIds = CharacterLoadoutSession.GetUnlockedCharacterIds();
            data.selectedCharacterId = CharacterLoadoutSession.SelectedCharacterId;
            JsonSaveService.Save(data, alsoWriteDawnBackup: false);
        }

        public static string BuildCharacterStatPill(CharacterDataSO c)
        {
            if (c == null) return string.Empty;
            return !string.IsNullOrEmpty(c.statPillSummary)
                ? c.statPillSummary
                : "Chỉ số cân bằng gốc (150 HP • 20 DMG)";
        }

        public static string BuildCompactLobbyCharacterLine(CharacterDataSO c)
        {
            if (c == null) return string.Empty;
            return !string.IsNullOrEmpty(c.statPillSummary)
                ? c.statPillSummary.Replace("\n", "  •  ")
                : "Chỉ số cân bằng chuẩn";
        }

        public static string BuildPetStatPill(PetDataSO pet)
        {
            if (pet == null) return string.Empty;
            switch (pet.petType)
            {
                case PetType.Miner:
                    return $"Khai thác: Đào phụ cùng chủ nhân\nSức đào {pet.skillPower:F0} • Nhịp {pet.skillCooldown:F1}s";
                case PetType.Lucky:
                    return $"May mắn: Định kỳ rơi quà ngẫu nhiên\nChu kỳ rớt vật phẩm {pet.skillCooldown:F0}s";
                case PetType.Mechanic:
                    return $"Thợ máy: Tự sửa công trình hư hại\nHồi máu nhà mỗi {pet.skillCooldown:F1}s (Bán kính {pet.scanRadius:F0}m)";
                case PetType.Combat:
                    return $"Vệ sĩ: Hộ tống & tấn công Zombie\nSát thương {pet.skillPower:F0} • Nhịp {pet.skillCooldown:F1}s";
                default:
                    return pet.description;
            }
        }

        private void CollectLockedCharacters(List<CharacterDataSO> buffer)
        {
            buffer.Clear();
            for (int i = 0; i < _characters.Count; i++)
            {
                CharacterDataSO c = _characters[i];
                if (c != null && !IsCharacterUnlocked(c))
                    buffer.Add(c);
            }
        }

        private void CollectLockedPets(List<PetDataSO> buffer)
        {
            buffer.Clear();
            for (int i = 0; i < _pets.Count; i++)
            {
                PetDataSO p = _pets[i];
                if (p != null && !IsPetUnlocked(p))
                    buffer.Add(p);
            }
        }
    }
}

