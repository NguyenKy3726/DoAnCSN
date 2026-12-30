using System.Collections.Generic;
using UnityEngine;

namespace SurvivalGame.Gameplay.Pets
{
    /// <summary>
    /// Lưu trữ trạng thái mở khóa & 1 Pet được chọn trong Loadout từ Sảnh chờ (01_MainMenu)
    /// sang Scene chiến đấu (02_Gameplay). Trong trận tuyệt đối không cho mua hay đổi Pet.
    /// </summary>
    public static class PetLoadoutSession
    {
        private const string PrefSelectedPetKey = "SG_Lobby_SelectedPetId";
        private const string PrefUnlockedPetsKey = "SG_Lobby_UnlockedPetIds";

        private static string _selectedPetId;
        private static string _matchOverridePetId;
        private static bool _hasMatchOverride;
        private static HashSet<string> _unlockedIds;
        private static bool _loaded;

        public static string SelectedPetId
        {
            get
            {
                EnsureLoaded();
                return _selectedPetId;
            }
        }

        public static string EffectiveMatchPetId
        {
            get
            {
                EnsureLoaded();
                return _hasMatchOverride ? (_matchOverridePetId ?? string.Empty) : _selectedPetId;
            }
        }

        public static void SetMatchOverride(string petId)
        {
            EnsureLoaded();
            _hasMatchOverride = true;
            _matchOverridePetId = string.IsNullOrEmpty(petId) ? string.Empty : petId;
        }

        public static void ClearMatchOverride()
        {
            _hasMatchOverride = false;
            _matchOverridePetId = string.Empty;
        }

        public static void SelectPetForMatch(string petId)
        {
            EnsureLoaded();
            _selectedPetId = string.IsNullOrEmpty(petId) ? string.Empty : petId;
            PlayerPrefs.SetString(PrefSelectedPetKey, _selectedPetId);
            PlayerPrefs.Save();
        }

        public static void ClearSelectedPet()
        {
            SelectPetForMatch(string.Empty);
        }

        public static bool IsUnlockedInLobby(string petId)
        {
            EnsureLoaded();
            return !string.IsNullOrEmpty(petId) && _unlockedIds.Contains(petId);
        }

        public static void MarkUnlockedInLobby(string petId)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(petId)) return;

            if (_unlockedIds.Add(petId))
            {
                PlayerPrefs.SetString(PrefUnlockedPetsKey, string.Join("|", _unlockedIds));
                PlayerPrefs.Save();
            }
        }

        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            _selectedPetId = PlayerPrefs.GetString(PrefSelectedPetKey, string.Empty);
            _unlockedIds = new HashSet<string>();

            string raw = PlayerPrefs.GetString(PrefUnlockedPetsKey, string.Empty);
            if (!string.IsNullOrEmpty(raw))
            {
                string[] parts = raw.Split('|');
                for (int i = 0; i < parts.Length; i++)
                {
                    if (!string.IsNullOrEmpty(parts[i]))
                        _unlockedIds.Add(parts[i]);
                }
            }
        }
        public static List<string> GetUnlockedPetIds()
        {
            EnsureLoaded();
            return new List<string>(_unlockedIds);
        }

        public static void RestoreFromSave(List<string> unlockedIds, string selectedPetId)
        {
            EnsureLoaded();
            _unlockedIds.Clear();
            if (unlockedIds != null)
            {
                for (int i = 0; i < unlockedIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(unlockedIds[i]))
                        _unlockedIds.Add(unlockedIds[i]);
                }
            }

            _selectedPetId = string.IsNullOrEmpty(selectedPetId) ? string.Empty : selectedPetId;
            PlayerPrefs.SetString(PrefUnlockedPetsKey, string.Join("|", _unlockedIds));
            PlayerPrefs.SetString(PrefSelectedPetKey, _selectedPetId);
            PlayerPrefs.Save();
        }
    }
}