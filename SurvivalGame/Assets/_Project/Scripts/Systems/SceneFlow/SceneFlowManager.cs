using UnityEngine;
using UnityEngine.SceneManagement;
using SurvivalGame.Core;
using SurvivalGame.Gameplay.Crafting;

namespace SurvivalGame.Systems.SceneFlow
{
    /// <summary>
    /// Bộ điều phối chuyển Scene tập trung cho chuỗi 00_Bootstrap -> 01_MainMenu -> 02_Gameplay.
    /// Luôn khôi phục UnityEngine.Time.timeScale = 1f và dọn sạch 4 kênh Event Bus trước khi tải Scene.
    /// </summary>
    public static class SceneFlowManager
    {
        public const string BootstrapSceneName = "00_Bootstrap";
        public const string MainMenuSceneName = "01_MainMenu";
        public const string GameplaySceneName = "02_Gameplay";

        public static void LoadMainMenu()
        {
            PrepareForSceneTransition();
            SceneManager.LoadScene(MainMenuSceneName);
        }

        public static void StartNewGame()
        {
            PrepareForSceneTransition();
            SceneManager.LoadScene(GameplaySceneName);
        }

        public static void RestartGameplay()
        {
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

        /// <summary>
        /// Dọn sạch toàn bộ listener trên 4 kênh Event Bus tĩnh để tránh rò rỉ bộ nhớ & NullReferenceException.
        /// </summary>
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
