using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Player;

namespace SurvivalGame.Systems.Time
{
    /// <summary>
    /// Điều khiển lớp Sương mù Ban đêm che tuyệt đối công trình & tài nguyên ngoài tầm nhìn.
    /// Dày dần theo 3 bậc Hoàng hôn (17:30 / 18:30 / 20:00) và đặc 100% từ 22:00 đến 05:00.
    /// </summary>
    public class NightFogController : MonoBehaviour
    {
        private const int MaxRevealCircles = 64;

        private static readonly int FogColorId = Shader.PropertyToID("_FogColor");
        private static readonly int FogAccentColorId = Shader.PropertyToID("_FogAccentColor");
        private static readonly int FogOpacityId = Shader.PropertyToID("_FogOpacity");
        private static readonly int NoiseScaleId = Shader.PropertyToID("_NoiseScale");
        private static readonly int NoiseSpeedId = Shader.PropertyToID("_NoiseSpeed");
        private static readonly int NoiseStrengthId = Shader.PropertyToID("_NoiseStrength");
        private static readonly int RevealCountId = Shader.PropertyToID("_RevealCount");
        private static readonly int RevealCirclesId = Shader.PropertyToID("_RevealCircles");

        [Header("Cấu hình Flyweight & Tài nguyên hiển thị")]
        [SerializeField] private NightFogConfigSO _config;
        [SerializeField] private Material _fogMaterialTemplate;
        [SerializeField] private Sprite _whitePixelSprite;

        [Header("Tham chiếu Hệ thống (Tự tìm nếu để trống)")]
        [SerializeField] private Camera _mainCamera;
        [SerializeField] private Transform _playerTransform;
        [SerializeField] private TimeManager _timeManager;

        [Header("Thứ tự hiển thị trên mọi vật thể thế giới (Dưới UI Canvas)")]
        [SerializeField] private int _fogSortingOrder = 500;

        private SpriteRenderer _fogRenderer;
        private Material _runtimeMaterial;
        private readonly Vector4[] _circleBuffer = new Vector4[MaxRevealCircles];

        private TimePhase _currentPhase = TimePhase.Dawn;
        private int _currentDuskStage;
        private float _currentOpacity;
        private float _targetOpacity;

        private void Awake()
        {
            ResolveReferences();
            CreateFogOverlayRenderer();
        }

        private void OnEnable()
        {
            GameEvents.OnTimePhaseChanged += HandleTimePhaseChanged;
            GameEvents.OnDuskStageChanged += HandleDuskStageChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnTimePhaseChanged -= HandleTimePhaseChanged;
            GameEvents.OnDuskStageChanged -= HandleDuskStageChanged;
        }

        private void Start()
        {
            if (_timeManager != null)
            {
                _currentPhase = _timeManager.CurrentPhase;
                _currentDuskStage = _timeManager.CurrentDuskStage;
                _targetOpacity = GetTargetOpacityForState(_currentPhase, _currentDuskStage);
                _currentOpacity = _targetOpacity;
                ApplyStaticConfigToMaterial();
                UpdateRendererVisibility();
            }
        }

        private void OnDestroy()
        {
            if (_runtimeMaterial != null)
            {
                Destroy(_runtimeMaterial);
                _runtimeMaterial = null;
            }
        }

        private void LateUpdate()
        {
            if (_config == null || _fogRenderer == null || _runtimeMaterial == null)
                return;

            float speed = Mathf.Max(0.1f, _config.transitionSpeed);
            _currentOpacity = Mathf.MoveTowards(_currentOpacity, _targetOpacity, UnityEngine.Time.deltaTime * speed);

            UpdateRendererVisibility();
            if (!_fogRenderer.enabled) return;

            SyncOverlayToCamera();
            UpdateShaderUniforms();
        }

        private void HandleTimePhaseChanged(TimePhase phase)
        {
            _currentPhase = phase;
            _currentDuskStage = (phase == TimePhase.Dusk && _timeManager != null)
                ? Mathf.Max(1, _timeManager.CurrentDuskStage)
                : 0;
            _targetOpacity = GetTargetOpacityForState(_currentPhase, _currentDuskStage);
        }

        private void HandleDuskStageChanged(int stage)
        {
            if (_currentPhase != TimePhase.Dusk) return;
            _currentDuskStage = stage;
            _targetOpacity = GetTargetOpacityForState(_currentPhase, _currentDuskStage);
        }

        private float GetTargetOpacityForState(TimePhase phase, int duskStage)
        {
            if (_config == null) return 0f;

            switch (phase)
            {
                case TimePhase.Dawn: return _config.dawnFogOpacity;
                case TimePhase.Day: return _config.dayFogOpacity;
                case TimePhase.Dusk:
                    if (duskStage >= 3) return _config.duskStage3FogOpacity;
                    if (duskStage == 2) return _config.duskStage2FogOpacity;
                    return _config.duskFogOpacity;
                case TimePhase.Night: return _config.nightFogOpacity;
                default: return 0f;
            }
        }

        private void ResolveReferences()
        {
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_timeManager == null) _timeManager = FindFirstObjectByType<TimeManager>();
            if (_playerTransform == null)
            {
                PlayerController player = FindFirstObjectByType<PlayerController>();
                if (player != null) _playerTransform = player.transform;
            }
        }

        private void CreateFogOverlayRenderer()
        {
            GameObject overlay = new GameObject("NightFogOverlay");
            overlay.transform.SetParent(transform, false);

            _fogRenderer = overlay.AddComponent<SpriteRenderer>();
            _fogRenderer.sprite = _whitePixelSprite;

            SortingLayer[] layers = SortingLayer.layers;
            if (layers != null && layers.Length > 0)
                _fogRenderer.sortingLayerID = layers[layers.Length - 1].id;
            _fogRenderer.sortingOrder = _fogSortingOrder;

            if (_fogMaterialTemplate != null)
            {
                _runtimeMaterial = new Material(_fogMaterialTemplate);
                _fogRenderer.sharedMaterial = _runtimeMaterial;
                ApplyStaticConfigToMaterial();
            }

            _fogRenderer.enabled = false;
        }

        private void ApplyStaticConfigToMaterial()
        {
            if (_runtimeMaterial == null || _config == null) return;

            _runtimeMaterial.SetColor(FogColorId, _config.fogBaseColor);
            _runtimeMaterial.SetColor(FogAccentColorId, _config.fogMistAccentColor);
            _runtimeMaterial.SetFloat(NoiseScaleId, _config.mistNoiseScale);
            _runtimeMaterial.SetFloat(NoiseSpeedId, _config.mistDriftSpeed);
            _runtimeMaterial.SetFloat(NoiseStrengthId, _config.mistContrast);
        }

        private void UpdateRendererVisibility()
        {
            if (_fogRenderer == null) return;
            _fogRenderer.enabled = _currentOpacity > 0.005f;
        }

        private void SyncOverlayToCamera()
        {
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_mainCamera == null) return;

            Vector3 camPos = _mainCamera.transform.position;
            _fogRenderer.transform.position = new Vector3(camPos.x, camPos.y, 0f);

            float worldHeight = _mainCamera.orthographicSize * 2f;
            float worldWidth = worldHeight * _mainCamera.aspect;
            _fogRenderer.transform.localScale = new Vector3(worldWidth + 4f, worldHeight + 4f, 1f);
        }

        private void UpdateShaderUniforms()
        {
            ApplyStaticConfigToMaterial();
            _runtimeMaterial.SetFloat(FogOpacityId, _currentOpacity);

            int count = 0;

            if (_playerTransform != null)
            {
                Vector3 p = _playerTransform.position;
                _circleBuffer[count++] = new Vector4(p.x, p.y, _config.playerClearRadius, _config.playerFadeRadius);
            }

            Vector2 camPos = _mainCamera != null ? (Vector2)_mainCamera.transform.position : Vector2.zero;
            float cullDistSqr = _mainCamera != null
                ? Mathf.Pow(_mainCamera.orthographicSize * (_mainCamera.aspect + 1f) + 10f, 2f)
                : 900f;

            foreach (CampfireBuilding fire in CampfireBuilding.ActiveLitSources)
            {
                if (count >= MaxRevealCircles) break;
                if (fire == null || !fire.IsLit || !fire.isActiveAndEnabled) continue;

                Vector3 pos = fire.transform.position;
                if (((Vector2)pos - camPos).sqrMagnitude > cullDistSqr) continue;

                float outer = fire.HeatRadius * _config.lightSourceOuterMultiplier;
                float inner = outer * _config.lightSourceInnerRatio;
                _circleBuffer[count++] = new Vector4(pos.x, pos.y, inner, outer);
            }

            _runtimeMaterial.SetInt(RevealCountId, count);
            _runtimeMaterial.SetVectorArray(RevealCirclesId, _circleBuffer);
        }
    }
}