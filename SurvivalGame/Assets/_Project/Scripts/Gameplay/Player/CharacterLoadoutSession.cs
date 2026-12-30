using System.Collections.Generic;
using UnityEngine;

namespace SurvivalGame.Gameplay.Player
{
    /// <summary>
    /// Quản lý trạng thái mở khóa & Nhân vật được chọn từ Sảnh chờ (01_MainMenu) sang 02_Gameplay.
    /// Hỗ trợ khóa cứng Nhân vật riêng của ván đang lưu dở (ActiveMatchOverride) để khi bấm TIẾP TỤC
    /// không bị đổi tướng giữa trận dù người chơi vừa xem/chọn nhân vật khác ở Sảnh chờ.
    /// </summary>
    public static class CharacterLoadoutSession
    {
        public const string DefaultCharacterId = "Char_Survivor";

        private const string PrefSelectedCharKey = "SG_Lobby_SelectedCharId";
        private const string PrefUnlockedCharsKey = "SG_Lobby_UnlockedCharIds";

        private static string _selectedCharacterId;
        private static string _matchOverrideCharacterId;
        private static bool _hasMatchOverride;
        private static HashSet<string> _unlockedIds;
        private static bool _loaded;

        public static string SelectedCharacterId
        {
            get
            {
                EnsureLoaded();
                return string.IsNullOrEmpty(_selectedCharacterId) ? DefaultCharacterId : _selectedCharacterId;
            }
        }

        public static string EffectiveMatchCharacterId
        {
            get
            {
                EnsureLoaded();
                if (_hasMatchOverride && !string.IsNullOrEmpty(_matchOverrideCharacterId))
                    return _matchOverrideCharacterId;
                return SelectedCharacterId;
            }
        }

        public static void SetMatchOverride(string characterId)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(characterId))
            {
                ClearMatchOverride();
                return;
            }

            _hasMatchOverride = true;
            _matchOverrideCharacterId = characterId;
        }

        public static void ClearMatchOverride()
        {
            _hasMatchOverride = false;
            _matchOverrideCharacterId = string.Empty;
        }

        public static void SelectCharacterForMatch(string characterId)
        {
            EnsureLoaded();
            _selectedCharacterId = string.IsNullOrEmpty(characterId) ? DefaultCharacterId : characterId;
            PlayerPrefs.SetString(PrefSelectedCharKey, _selectedCharacterId);
            PlayerPrefs.Save();
        }

        public static bool IsUnlockedInLobby(string characterId)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(characterId)) return false;
            if (characterId == DefaultCharacterId) return true;
            return _unlockedIds.Contains(characterId);
        }

        public static void MarkUnlockedInLobby(string characterId)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(characterId)) return;

            if (_unlockedIds.Add(characterId))
            {
                PlayerPrefs.SetString(PrefUnlockedCharsKey, string.Join("|", _unlockedIds));
                PlayerPrefs.Save();
            }
        }

        public static List<string> GetUnlockedCharacterIds()
        {
            EnsureLoaded();
            return new List<string>(_unlockedIds);
        }

        public static void RestoreFromSave(List<string> unlockedIds, string selectedCharacterId)
        {
            EnsureLoaded();
            _unlockedIds.Clear();
            _unlockedIds.Add(DefaultCharacterId);

            if (unlockedIds != null)
            {
                for (int i = 0; i < unlockedIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(unlockedIds[i]))
                        _unlockedIds.Add(unlockedIds[i]);
                }
            }

            string candidate = string.IsNullOrEmpty(selectedCharacterId) ? DefaultCharacterId : selectedCharacterId;
            _selectedCharacterId = _unlockedIds.Contains(candidate) ? candidate : DefaultCharacterId;

            PlayerPrefs.SetString(PrefUnlockedCharsKey, string.Join("|", _unlockedIds));
            PlayerPrefs.SetString(PrefSelectedCharKey, _selectedCharacterId);
            PlayerPrefs.Save();
        }

        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            _unlockedIds = new HashSet<string> { DefaultCharacterId };
            string raw = PlayerPrefs.GetString(PrefUnlockedCharsKey, DefaultCharacterId);
            if (!string.IsNullOrEmpty(raw))
            {
                string[] parts = raw.Split('|');
                for (int i = 0; i < parts.Length; i++)
                {
                    if (!string.IsNullOrEmpty(parts[i]))
                        _unlockedIds.Add(parts[i]);
                }
            }

            string savedSelected = PlayerPrefs.GetString(PrefSelectedCharKey, DefaultCharacterId);
            _selectedCharacterId = (!string.IsNullOrEmpty(savedSelected) && _unlockedIds.Contains(savedSelected))
                ? savedSelected
                : DefaultCharacterId;
        }
    }
}

