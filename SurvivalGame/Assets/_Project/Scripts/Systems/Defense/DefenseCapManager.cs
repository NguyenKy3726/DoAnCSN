using UnityEngine;
using SurvivalGame.Data;
using SurvivalGame.Core;

namespace SurvivalGame.Systems.Defense
{
    /// <summary>
    /// Quản lý vòng đời DefenseCapModel trong Scene 02_Gameplay.
    /// Đọc mức trần gốc (120 đ) từ WorldConfigSO (không hardcode).
    /// </summary>
    public class DefenseCapManager : MonoBehaviour
    {
        public static DefenseCapManager Instance { get; private set; }

        [Header("Cấu hình Thế giới (Kéo WorldConfig_Default vào đây)")]
        [SerializeField] private WorldConfigSO _worldConfig;

        [Header("Theo dõi trực tiếp (Chỉ để đọc trong Inspector)")]
        [SerializeField] private int _debugUsedCap;
        [SerializeField] private int _debugMaxCap;
        [SerializeField] private bool _debugIsOverCap;

        public DefenseCapModel Model { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Đọc trần gốc từ WorldConfigSO
            int baseCap = _worldConfig != null ? _worldConfig.baseDefenseCap : 120;
            Model = new DefenseCapModel(baseCap);
            Model.OnDefenseCapChanged += HandleCapChanged;
            HandleCapChanged(Model.UsedCap, Model.MaxCap);
        }

        private void OnDestroy()
        {
            if (Model != null)
                Model.OnDefenseCapChanged -= HandleCapChanged;

            if (Instance == this)
                Instance = null;
        }

        private void HandleCapChanged(int used, int max)
        {
            _debugUsedCap = used;
            _debugMaxCap = max;
            _debugIsOverCap = Model.IsOverCap;

            GameEvents.RaiseDefenseCapChanged(used, max);
        }
    }
}