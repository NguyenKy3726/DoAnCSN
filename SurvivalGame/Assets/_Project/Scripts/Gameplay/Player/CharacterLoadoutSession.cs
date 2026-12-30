using System.Collections.Generic;
using SurvivalGame.Core;

namespace SurvivalGame.Gameplay.Player
{
    /// <summary>
    /// Phiên chọn & mở khóa Nhân vật từ Sảnh chờ (01_MainMenu) sang 02_Gameplay, ủy quyền qua LoadoutChannel dùng chung.
    /// </summary>
    public static class CharacterLoadoutSession
    {
        public const string DefaultCharacterId = "Char_Survivor";

        private static readonly LoadoutChannel Channel = new LoadoutChannel(
            prefSelectedKey: "SG_Lobby_SelectedCharId",
            prefUnlockedKey: "SG_Lobby_UnlockedCharIds",
            defaultId: DefaultCharacterId,
            allowEmptySelection: false);

        public static string SelectedCharacterId => Channel.SelectedId;
        public static string EffectiveMatchCharacterId => Channel.EffectiveMatchId;

        public static void SetMatchOverride(string characterId) => Channel.SetMatchOverride(characterId);
        public static void ClearMatchOverride() => Channel.ClearMatchOverride();
        public static void SelectCharacterForMatch(string characterId) => Channel.Select(characterId);
        public static bool IsUnlockedInLobby(string characterId) => Channel.IsUnlocked(characterId);
        public static void MarkUnlockedInLobby(string characterId) => Channel.MarkUnlocked(characterId);
        public static List<string> GetUnlockedCharacterIds() => Channel.GetUnlockedIds();
        public static void RestoreFromSave(List<string> unlockedIds, string selectedCharacterId) => Channel.Restore(unlockedIds, selectedCharacterId);
    }
}
