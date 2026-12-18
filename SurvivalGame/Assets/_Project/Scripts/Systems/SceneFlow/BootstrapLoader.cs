using UnityEngine;

namespace SurvivalGame.Systems.SceneFlow
{
    /// <summary>
    /// Điểm khởi chạy đầu tiên tại 00_Bootstrap: thiết lập trạng thái chuẩn và chuyển vào 01_MainMenu.
    /// </summary>
    public class BootstrapLoader : MonoBehaviour
    {
        private void Start()
        {
            UnityEngine.Time.timeScale = 1f;
            SceneFlowManager.LoadMainMenu();
        }
    }
}
