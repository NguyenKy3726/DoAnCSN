using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Survival;
using SurvivalGame.Systems.Grid;

namespace SurvivalGame.Gameplay.Buildings
{
    /// <summary>
    /// Công trình Lửa trại & Đuốc: phát ánh sáng, vùng sưởi ấm chống lạnh và xua sương mù ban đêm.
    /// Đọc 100% bán kính từ BuildingDataSO.heatRadius (Zero-Hardcode).
    /// </summary>
    public class CampfireBuilding : BaseBuilding
    {
        private static readonly HashSet<CampfireBuilding> _activeLitSources = new HashSet<CampfireBuilding>();
        public static IReadOnlyCollection<CampfireBuilding> ActiveLitSources => _activeLitSources;

        [Header("Thành phần hình ảnh & ánh sáng Lửa trại")]
        [SerializeField] private Light2D _fireLight;
        [SerializeField] private SpriteRenderer _visualRenderer;
        [SerializeField] private bool _startLit = true;

        [Header("Màu trạng thái bật / tắt lửa")]
        [SerializeField] private Color _litColor = Color.white;
        [SerializeField] private Color _unlitColor = new Color(0.45f, 0.45f, 0.45f, 1f);

        private PlayerSurvivalController _playerSurvival;
        private bool _isLit;
        private bool _playerInWarmZone;
        private float _baseLightIntensity = 1.2f;

        public bool IsLit => _isLit;
        public float HeatRadius => _data != null ? Mathf.Max(0.5f, _data.heatRadius) : 3.5f;

        public override void Initialize(
            BuildingDataSO data,
            Vector2Int cellPos,
            GridSystem gridSystem,
            WorldConfigSO worldConfig,
            float hpRatio = 1f)
        {
            base.Initialize(data, cellPos, gridSystem, worldConfig, hpRatio);
            CacheLightBaseline();
            SetLit(_startLit);
        }

        protected override void Start()
        {
            base.Start();
            _playerSurvival = FindFirstObjectByType<PlayerSurvivalController>();
            CacheLightBaseline();
            SetLit(_startLit);
        }

        protected override void Update()
        {
            base.Update();
            UpdateHeatZone();
            UpdateLightFlicker();
        }

        private void OnDisable()
        {
            _activeLitSources.Remove(this);
            ReleaseHeatFromPlayer();
        }

        private void OnDestroy()
        {
            _activeLitSources.Remove(this);
            ReleaseHeatFromPlayer();
        }

        public override string GetPromptText()
        {
            string display = _data != null ? _data.displayName : "Lửa trại";
            return _isLit
                ? $"Chuột phải: Tắt {display}"
                : $"Chuột phải: Đốt lại {display}";
        }

        public override void Interact(GameObject interactor)
        {
            SetLit(!_isLit);
            Debug.Log($"[Campfire] {(_isLit ? "Đã đốt lửa sưởi ấm" : "Đã tắt lửa")} (Bán kính ấm: {HeatRadius:F1}m)");
        }

        public void SetLit(bool lit)
        {
            _isLit = lit;

            if (_isLit && isActiveAndEnabled)
                _activeLitSources.Add(this);
            else
                _activeLitSources.Remove(this);

            if (_fireLight != null)
            {
                _fireLight.enabled = _isLit;
                _fireLight.pointLightOuterRadius = HeatRadius;
                _fireLight.pointLightInnerRadius = HeatRadius * 0.35f;
            }

            if (_visualRenderer != null)
                _visualRenderer.color = _isLit ? _litColor : _unlitColor;

            if (!_isLit)
                ReleaseHeatFromPlayer();
        }

        private void CacheLightBaseline()
        {
            if (_fireLight != null && _fireLight.intensity > 0.01f)
                _baseLightIntensity = _fireLight.intensity;
        }

        private void UpdateHeatZone()
        {
            if (!_isLit) return;

            if (_playerSurvival == null)
                _playerSurvival = FindFirstObjectByType<PlayerSurvivalController>();

            if (_playerSurvival == null) return;

            float dist = Vector2.Distance(transform.position, _playerSurvival.transform.position);
            bool inRange = dist <= HeatRadius;

            if (inRange && !_playerInWarmZone)
            {
                _playerInWarmZone = true;
                _playerSurvival.RegisterHeatSource(this);
            }
            else if (!inRange && _playerInWarmZone)
            {
                _playerInWarmZone = false;
                _playerSurvival.UnregisterHeatSource(this);
            }
        }

        private void UpdateLightFlicker()
        {
            if (!_isLit || _fireLight == null) return;
            float flicker = Mathf.Sin(Time.time * 9f) * 0.08f;
            _fireLight.intensity = Mathf.Max(0.2f, _baseLightIntensity + flicker);
        }

        private void ReleaseHeatFromPlayer()
        {
            if (_playerInWarmZone && _playerSurvival != null)
                _playerSurvival.UnregisterHeatSource(this);

            _playerInWarmZone = false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.55f, 0.1f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, HeatRadius);
        }
    }
}