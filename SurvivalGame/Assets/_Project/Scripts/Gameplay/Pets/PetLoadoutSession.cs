using System.Collections.Generic;
using SurvivalGame.Core;

namespace SurvivalGame.Gameplay.Pets
{
    /// <summary>
    /// Phiên chọn & mở khóa 1 Thú cưng từ Sảnh chờ (01_MainMenu) sang 02_Gameplay, ủy quyền qua LoadoutChannel dùng chung.
    /// </summary>
    public static class PetLoadoutSession
    {
        private static readonly LoadoutChannel Channel = new LoadoutChannel(
            prefSelectedKey: "SG_Lobby_SelectedPetId",
            prefUnlockedKey: "SG_Lobby_UnlockedPetIds",
            defaultId: string.Empty,
            allowEmptySelection: true);

        public static string SelectedPetId => Channel.SelectedId;
        public static string EffectiveMatchPetId => Channel.EffectiveMatchId;

        public static void SetMatchOverride(string petId) => Channel.SetMatchOverride(petId);
        public static void ClearMatchOverride() => Channel.ClearMatchOverride();
        public static void SelectPetForMatch(string petId) => Channel.Select(petId);
        public static void ClearSelectedPet() => Channel.Select(string.Empty);
        public static bool IsUnlockedInLobby(string petId) => Channel.IsUnlocked(petId);
        public static void MarkUnlockedInLobby(string petId) => Channel.MarkUnlocked(petId);
        public static List<string> GetUnlockedPetIds() => Channel.GetUnlockedIds();
        public static void RestoreFromSave(List<string> unlockedIds, string selectedPetId) => Channel.Restore(unlockedIds, selectedPetId);
    }
}
