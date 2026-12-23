using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Systems.Weather;

namespace SurvivalGame.Systems.Vfx
{
    /// <summary>
    /// Điều khiển hiệu ứng hạt Mưa rơi 2D bám theo Camera chính (FS-36).
    /// Đọc toàn bộ thông số từ VfxConfigSO (Zero-Hardcode) & lắng nghe GameEvents.OnWeatherChanged.
    /// </summary>
    public class RainVfxController : MonoBehaviour
    {
        [Header("Cấu hình Flyweight & Tài nguyên hạt mưa")]
        [SerializeField] private VfxConfigSO _vfxConfig;
        [SerializeField] private Material _rainMaterial;
        [SerializeField] private Sprite _rainStreakSprite;

        [Header("Tham chiếu Hệ thống (Tự tìm nếu để trống)")]
        [SerializeField] private Camera _mainCamera;
        [SerializeField] private WeatherManager _weatherManager;

        private ParticleSystem _rainParticles;
        private ParticleSystemRenderer _rainRenderer;
        private bool _isRaining;

        private void Awake()
        {
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_weatherManager == null) _weatherManager = FindFirstObjectByType<WeatherManager>();

            BuildParticleSystem();
        }

        private void OnEnable()
        {
            GameEvents.OnWeatherChanged += HandleWeatherChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnWeatherChanged -= HandleWeatherChanged;
        }

        private void Start()
        {
            bool rainingNow = _weatherManager != null && _weatherManager.CurrentWeather == WeatherState.Rain;
            SetRainActive(rainingNow);
        }

        private void LateUpdate()
        {
            if (!_isRaining || _rainParticles == null) return;
            SyncEmitterToCamera();
        }

        private void HandleWeatherChanged(WeatherState weather)
        {
            SetRainActive(weather == WeatherState.Rain);
        }

        private void SetRainActive(bool active)
        {
            _isRaining = active;
            if (_rainParticles == null) return;

            var emission = _rainParticles.emission;
            emission.enabled = active;

            if (active)
            {
                SyncEmitterToCamera();
                if (!_rainParticles.isPlaying)
                    _rainParticles.Play();
            }
            else
            {
                _rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void BuildParticleSystem()
        {
            GameObject emitterObj = new GameObject("RainEmitter");
            emitterObj.transform.SetParent(transform, false);

            _rainParticles = emitterObj.AddComponent<ParticleSystem>();
            _rainRenderer = emitterObj.GetComponent<ParticleSystemRenderer>();

            float rate = _vfxConfig != null ? _vfxConfig.rainEmissionRate : 180f;
            int maxParticles = _vfxConfig != null ? _vfxConfig.rainMaxParticles : 450;
            float fallSpeed = _vfxConfig != null ? _vfxConfig.rainFallSpeed : 16f;
            float driftX = _vfxConfig != null ? _vfxConfig.rainHorizontalDrift : -3.2f;
            Vector2 dropSize = _vfxConfig != null ? _vfxConfig.rainDropSize : new Vector2(0.08f, 0.55f);
            Color dropColor = _vfxConfig != null ? _vfxConfig.rainDropColor : new Color(0.76f, 0.89f, 1f, 0.55f);
            int sortingOrder = _vfxConfig != null ? _vfxConfig.rainSortingOrder : 510;

            var main = _rainParticles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.startSpeed = 0f;
            main.startLifetime = 1.2f;
            main.startColor = dropColor;
            main.startSize3D = true;
            main.startSizeX = dropSize.x;
            main.startSizeY = dropSize.y;
            main.startSizeZ = 1f;

            // Xoay nhẹ hạt mưa theo góc xiên gió rơi
            float slantRad = Mathf.Atan2(-driftX, Mathf.Max(0.1f, fallSpeed));
            main.startRotation = slantRad;

            var emission = _rainParticles.emission;
            emission.enabled = false;
            emission.rateOverTime = rate;

            var shape = _rainParticles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(32f, 1f, 0.1f);

            var velocity = _rainParticles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = driftX;
            velocity.y = -fallSpeed;
            velocity.z = 0f;

            _rainRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            if (_rainMaterial != null)
                _rainRenderer.sharedMaterial = _rainMaterial;

            SortingLayer[] layers = SortingLayer.layers;
            if (layers != null && layers.Length > 0)
                _rainRenderer.sortingLayerID = layers[layers.Length - 1].id;
            _rainRenderer.sortingOrder = sortingOrder;

            // Hỗ trợ gán sprite qua Texture Sheet nếu không dùng custom texture trên material
            if (_rainStreakSprite != null)
            {
                var texSheet = _rainParticles.textureSheetAnimation;
                texSheet.enabled = true;
                texSheet.mode = ParticleSystemAnimationMode.Sprites;
                texSheet.AddSprite(_rainStreakSprite);
            }
        }

        private void SyncEmitterToCamera()
        {
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_mainCamera == null) return;

            float padX = _vfxConfig != null ? _vfxConfig.rainSpawnPaddingX : 10f;
            float offsetY = _vfxConfig != null ? _vfxConfig.rainSpawnOffsetY : 2.5f;
            float fallSpeed = _vfxConfig != null ? Mathf.Max(1f, _vfxConfig.rainFallSpeed) : 16f;

            float orthoHeight = _mainCamera.orthographicSize * 2f;
            float orthoWidth = orthoHeight * _mainCamera.aspect;

            Vector3 camPos = _mainCamera.transform.position;
            _rainParticles.transform.position = new Vector3(camPos.x + 1.5f, camPos.y + _mainCamera.orthographicSize + offsetY, 0f);

            var shape = _rainParticles.shape;
            shape.scale = new Vector3(orthoWidth + padX, 1f, 0.1f);

            var main = _rainParticles.main;
            main.startLifetime = (orthoHeight + offsetY + 3f) / fallSpeed;
        }
    }
}