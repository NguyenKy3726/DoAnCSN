using System.Collections.Generic;
using UnityEngine;

namespace SurvivalGame.Core
{
    /// <summary>
    /// Kênh lưu trữ trạng thái mở khóa, lựa chọn ở Sảnh chờ và khóa cứng theo ván đang dở (MatchOverride).
    /// Dùng chung cho cả Nhân vật (CharacterLoadoutSession) và Thú cưng (PetLoadoutSession), tránh lặp code 95%.
    /// </summary>
    public sealed class LoadoutChannel
    {
        private readonly string _prefSelectedKey;
        private readonly string _prefUnlockedKey;
        private readonly string _defaultId;
        private readonly bool _allowEmptySelection;

        private string _selectedId;
        private string _matchOverrideId;
        private bool _hasMatchOverride;
        private HashSet<string> _unlockedIds;
        private bool _loaded;

        public LoadoutChannel(string prefSelectedKey, string prefUnlockedKey, string defaultId, bool allowEmptySelection)
        {
            _prefSelectedKey = prefSelectedKey;
            _prefUnlockedKey = prefUnlockedKey;
            _defaultId = defaultId ?? string.Empty;
            _allowEmptySelection = allowEmptySelection;
        }

        public string SelectedId
        {
            get
            {
                EnsureLoaded();
                if (_allowEmptySelection)
                    return _selectedId ?? string.Empty;
                return string.IsNullOrEmpty(_selectedId) ? _defaultId : _selectedId;
            }
        }

        public string EffectiveMatchId
        {
            get
            {
                EnsureLoaded();
                if (_hasMatchOverride)
                {
                    if (_allowEmptySelection)
                        return _matchOverrideId ?? string.Empty;
                    if (!string.IsNullOrEmpty(_matchOverrideId))
                        return _matchOverrideId;
                }
                return SelectedId;
            }
        }

        public void SetMatchOverride(string id)
        {
            EnsureLoaded();
            if (!_allowEmptySelection && string.IsNullOrEmpty(id))
            {
                ClearMatchOverride();
                return;
            }

            _hasMatchOverride = true;
            _matchOverrideId = id ?? string.Empty;
        }

        public void ClearMatchOverride()
        {
            _hasMatchOverride = false;
            _matchOverrideId = string.Empty;
        }

        public void Select(string id)
        {
            EnsureLoaded();
            _selectedId = string.IsNullOrEmpty(id)
                ? (_allowEmptySelection ? string.Empty : _defaultId)
                : id;

            PlayerPrefs.SetString(_prefSelectedKey, _selectedId);
            PlayerPrefs.Save();
        }

        public bool IsUnlocked(string id)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(id)) return false;
            if (!string.IsNullOrEmpty(_defaultId) && id == _defaultId) return true;
            return _unlockedIds.Contains(id);
        }

        public void MarkUnlocked(string id)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(id)) return;

            if (_unlockedIds.Add(id))
            {
                PlayerPrefs.SetString(_prefUnlockedKey, string.Join("|", _unlockedIds));
                PlayerPrefs.Save();
            }
        }

        public List<string> GetUnlockedIds()
        {
            EnsureLoaded();
            return new List<string>(_unlockedIds);
        }

        public void Restore(List<string> unlockedIds, string selectedId)
        {
            EnsureLoaded();
            _unlockedIds.Clear();
            if (!string.IsNullOrEmpty(_defaultId))
                _unlockedIds.Add(_defaultId);

            if (unlockedIds != null)
            {
                for (int i = 0; i < unlockedIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(unlockedIds[i]))
                        _unlockedIds.Add(unlockedIds[i]);
                }
            }

            if (_allowEmptySelection)
            {
                _selectedId = string.IsNullOrEmpty(selectedId) ? string.Empty : selectedId;
            }
            else
            {
                string candidate = string.IsNullOrEmpty(selectedId) ? _defaultId : selectedId;
                _selectedId = _unlockedIds.Contains(candidate) ? candidate : _defaultId;
            }

            PlayerPrefs.SetString(_prefUnlockedKey, string.Join("|", _unlockedIds));
            PlayerPrefs.SetString(_prefSelectedKey, _selectedId);
            PlayerPrefs.Save();
        }

        private void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            _unlockedIds = new HashSet<string>();
            if (!string.IsNullOrEmpty(_defaultId))
                _unlockedIds.Add(_defaultId);

            string raw = PlayerPrefs.GetString(_prefUnlockedKey, _defaultId);
            if (!string.IsNullOrEmpty(raw))
            {
                string[] parts = raw.Split('|');
                for (int i = 0; i < parts.Length; i++)
                {
                    if (!string.IsNullOrEmpty(parts[i]))
                        _unlockedIds.Add(parts[i]);
                }
            }

            string savedSelected = PlayerPrefs.GetString(_prefSelectedKey, _defaultId);
            if (_allowEmptySelection)
            {
                _selectedId = savedSelected ?? string.Empty;
            }
            else
            {
                _selectedId = (!string.IsNullOrEmpty(savedSelected) && _unlockedIds.Contains(savedSelected))
                    ? savedSelected
                    : _defaultId;
            }
        }
    }
}

