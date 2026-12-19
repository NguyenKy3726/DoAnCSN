using UnityEngine;
using UnityEngine.SceneManagement;
using SurvivalGame.Core;
using SurvivalGame.Gameplay.Crafting;
using SurvivalGame.Gameplay.Pets;
using SurvivalGame.Systems.Save;

namespace SurvivalGame.Systems.SceneFlow
{
    public static class SceneFlowManager
    {
        public const string BootstrapSceneName = "00_Bootstrap";
        public const string MainMenuSceneName = "01_MainMenu";
        public const string GameplaySceneName = "02_Gameplay";

        public static bool PendingLoadFromSave { get; private set; }

        public static void ConsumePendingLoadFlag()
        {
            PendingLoadFromSave = false;
        }

        public static void LoadMainMenu()
        {
            PendingLoadFromSave = false;
            PrepareForSceneTransition();
            SceneManager.LoadScene(MainMenuSceneName);
        }

        public static void StartNewGame()
        {
            PendingLoadFromSave = false;
            PrepareForSceneTransition();
            SceneManager.LoadScene(GameplaySceneName);
        }

        public static bool ContinueSavedGame()
        {
            SaveLoadStatus status = JsonSaveService.TryLoad(out GameSaveData data);
            if ((status != SaveLoadStatus.LoadedPrimary && status != SaveLoadStatus.RestoredFromBackup)
                || data == null || !data.hasActiveMatch)
            {
                return false;
            }

            // Đồng bộ sẵn Meta (Ví SP + Pet) trước khi tải Scene 02_Gameplay
            GlobalWalletStore.SetSP(data.globalSP);
            PetLoadoutSession.RestoreFromSave(data.unlockedPetIds, data.selectedPetId);

            PendingLoadFromSave = true;
            PrepareForSceneTransition();
            SceneManager.LoadScene(GameplaySceneName);
            return true;
        }

        public static void RestartGameplay()
        {
            PendingLoadFromSave = false;
            PrepareForSceneTransition();
            SceneManager.LoadScene(GameplaySceneName);
        }

        public static void QuitGame()
        {
            PrepareForSceneTransition();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public static void ClearAllEventBuses()
        {
            GameEvents.ClearAll();
            InteractionUIEvents.ClearAll();
            VfxEvents.ClearAll();
            AudioEvents.ClearAll();
            GlobalWalletStore.ClearListeners();
        }

        private static void PrepareForSceneTransition()
        {
            UnityEngine.Time.timeScale = 1f;
            ClearAllEventBuses();
        }
    }
}