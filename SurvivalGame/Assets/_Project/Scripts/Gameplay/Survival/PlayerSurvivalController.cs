using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;

namespace SurvivalGame.Gameplay.Survival
{
    public class PlayerSurvivalController : MonoBehaviour, IDamageable
    {
        [Header("Cấu hình dữ liệu")]
        [SerializeField] private WorldConfigSO _worldConfig;

        [Header("Tốc độ tụt chỉ số (điểm / phút thực)")]
        [SerializeField] private float _hungerDrainPerMin = 6.25f;
        [SerializeField] private float _thirstDrainPerMin = 6.25f;
        [SerializeField] private float _hygieneDrainPerMin = 3.125f;
        [SerializeField] private float _tempChangePerMin = 10f;

        [Header("Trạng thái môi trường (sẽ nối với TimeManager & Campfire)")]
        [SerializeField] private bool _isNearHeatSource;
        [SerializeField] private bool _isColdNight;

        [Header("Theo dõi trực tiếp khi Play (Chỉ đọc)")]
        [SerializeField] private float _debugHP;
        [SerializeField] private float _debugHunger;
        [SerializeField] private float _debugThirst;
        [SerializeField] private float _debugTemp;
        [SerializeField] private float _debugHygiene;

        public SurvivalStatsModel Model { get; private set; }
        public float CurrentHP => Model != null ? Model.CurrentHP : 0f;
        public float MaxHP => Model != null ? Model.MaxStat : 150f;

        private void Awake()
        {
            Model = new SurvivalStatsModel(_worldConfig);
            SyncDebugFields();
        }

        private void Update()
        {
            if (Model == null || Model.IsDead) return;

            Model.Tick(
                Time.deltaTime,
                _hungerDrainPerMin / 60f,
                _thirstDrainPerMin / 60f,
                _hygieneDrainPerMin / 60f,
                _isNearHeatSource,
                _isColdNight,
                _tempChangePerMin / 60f);

            SyncDebugFields();
        }

        public void TakeDamage(DamageInfo info)
        {
            Model?.TakeDamage(info.Amount);
            SyncDebugFields();
        }

        public void SetNearHeatSource(bool value) => _isNearHeatSource = value;
        public void SetColdNight(bool value) => _isColdNight = value;

        private void SyncDebugFields()
        {
            if (Model == null) return;
            _debugHP = Model.CurrentHP;
            _debugHunger = Model.CurrentHunger;
            _debugThirst = Model.CurrentThirst;
            _debugTemp = Model.CurrentTemperature;
            _debugHygiene = Model.CurrentHygiene;
        }

        [ContextMenu("Test: Nhận 20 Sát thương")]
        private void TestTakeDamage()
        {
            TakeDamage(new DamageInfo(20f, ToolType.Unarmed, null, false));
            Debug.Log($"[Survival] HP còn lại: {CurrentHP}/{MaxHP}");
        }

        [ContextMenu("Test: Ăn thịt (+30 Đói, +15 HP)")]
        private void TestEatFood()
        {
            Model?.ModifyHunger(30f);
            Model?.Heal(15f);
            SyncDebugFields();
            Debug.Log($"[Survival] Đói: {_debugHunger:F1} | HP: {_debugHP:F1}");
        }
    }
}