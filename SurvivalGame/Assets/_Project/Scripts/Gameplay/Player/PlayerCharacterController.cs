using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Data;

namespace SurvivalGame.Gameplay.Player
{
    /// <summary>
    /// Áp dụng Nhân vật được chọn từ Sảnh chờ (CharacterLoadoutSession) vào thực thể Player trong 02_Gameplay:
    /// - Cập nhật màu trang phục + phụ kiện Mũ đặc trưng trên đầu (chuẩn bị đồng bộ cho Bước 13.1 Chibi Art).
    /// - Cung cấp các hệ số nội tại Flyweight (Zero-Hardcode) cho Sinh tồn, Di chuyển, Cận chiến, Đào mỏ & Đặt công trình.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public class PlayerCharacterController : MonoBehaviour
    {
        [Header("Danh sách Nhân vật Flyweight (Nối tự động bằng Editor Tool)")]
        [SerializeField] private List<CharacterDataSO> _allCharacters = new List<CharacterDataSO>();

        [Header("Ghi đè để Test trực tiếp trong Scene (Để trống = đọc từ Sảnh chờ)")]
        [SerializeField] private CharacterDataSO _characterOverride;

        [Header("Theo dõi Runtime (Chỉ đọc)")]
        [SerializeField] private string _activeCharacterId = CharacterLoadoutSession.DefaultCharacterId;
        [SerializeField] private string _activeCharacterName = "Người Sống Sót";

        private PlayerController _playerController;

        public CharacterDataSO ActiveCharacter { get; private set; }
        public string ActiveCharacterId => ActiveCharacter != null && !string.IsNullOrEmpty(ActiveCharacter.characterId)
            ? ActiveCharacter.characterId
            : _activeCharacterId;

        public float BonusMaxHP => ActiveCharacter != null ? Mathf.Max(0f, ActiveCharacter.bonusMaxHP) : 0f;
        public float BonusMeleeStrength => ActiveCharacter != null ? Mathf.Max(0f, ActiveCharacter.bonusMeleeStrength) : 0f;
        public float BonusMoveSpeed => ActiveCharacter != null ? Mathf.Max(0f, ActiveCharacter.bonusMoveSpeed) : 0f;
        public float HungerThirstDrainMultiplier => ActiveCharacter != null ? Mathf.Clamp(ActiveCharacter.hungerThirstDrainMultiplier, 0.2f, 2f) : 1f;
        public float NightTempDrainMultiplier => ActiveCharacter != null ? Mathf.Clamp(ActiveCharacter.nightTempDrainMultiplier, 0.2f, 2f) : 1f;
        public float BuildSpeedMultiplier => ActiveCharacter != null ? Mathf.Clamp(ActiveCharacter.buildSpeedMultiplier, 0.5f, 2.5f) : 1f;
        public float ResourceMiningDamageMultiplier => ActiveCharacter != null ? Mathf.Clamp(ActiveCharacter.resourceMiningDamageMultiplier, 0.5f, 2.5f) : 1f;

        private void Awake()
        {
            TryGetComponent(out _playerController);
            ApplyResolvedCharacter();
        }

        public void ApplyCharacterById(string characterId)
        {
            if (!string.IsNullOrEmpty(characterId))
                CharacterLoadoutSession.SetMatchOverride(characterId);

            ApplyResolvedCharacter();
        }

        public void ApplyResolvedCharacter()
        {
            ActiveCharacter = ResolveCharacter();
            if (ActiveCharacter != null)
            {
                _activeCharacterId = ActiveCharacter.characterId;
                _activeCharacterName = ActiveCharacter.displayName;
            }
            else
            {
                _activeCharacterId = CharacterLoadoutSession.DefaultCharacterId;
                _activeCharacterName = "Người Sống Sót";
            }

            if (_playerController == null)
                TryGetComponent(out _playerController);

            if (_playerController != null && ActiveCharacter != null)
                _playerController.ApplyCharacterProfile(ActiveCharacter);
        }

        private CharacterDataSO ResolveCharacter()
        {
            if (_characterOverride != null)
                return _characterOverride;

            string wantedId = CharacterLoadoutSession.EffectiveMatchCharacterId;
            CharacterDataSO defaultFallback = null;

            for (int i = 0; i < _allCharacters.Count; i++)
            {
                CharacterDataSO c = _allCharacters[i];
                if (c == null) continue;
                if (c.isDefaultUnlocked || c.characterId == CharacterLoadoutSession.DefaultCharacterId)
                    defaultFallback = c;
                if (!string.IsNullOrEmpty(wantedId) && c.characterId == wantedId)
                    return c;
            }

            if (defaultFallback != null)
                return defaultFallback;

            return _allCharacters.Count > 0 ? _allCharacters[0] : null;
        }
    }
}

