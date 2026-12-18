using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Systems.Time;
using SurvivalGame.Systems.Weather;

namespace SurvivalGame.Systems.Audio
{
    /// <summary>
    /// Quản lý BGM (Crossfade Ngày/Đêm/Menu), âm thanh Mưa và Pool SFX.
    /// Lắng nghe GameEvents, VfxEvents và AudioEvents (chuẩn Observer, không gắn cứng vào Gameplay).
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const string PrefMasterKey = "SG_Audio_Master";
        private const string PrefBgmKey = "SG_Audio_Bgm";
        private const string PrefSfxKey = "SG_Audio_Sfx";
        private const string PrefBgmMutedKey = "SG_Audio_BgmMuted";
        private const string PrefSfxMutedKey = "SG_Audio_SfxMuted";

        public bool IsBgmMuted { get; private set; }
        public bool IsSfxMuted { get; private set; }

        private float EffectiveBgmVolume => IsBgmMuted ? 0f : BgmVolume;
        private float EffectiveSfxVolume => IsSfxMuted ? 0f : SfxVolume;

        public static AudioManager Instance { get; private set; }

        [Header("Cấu hình Flyweight (Bắt buộc)")]
        [SerializeField] private AudioConfigSO _audioConfig;

        [Header("Tham chiếu đồng bộ trạng thái ban đầu (Tùy chọn)")]
        [SerializeField] private TimeManager _timeManager;
        [SerializeField] private WeatherManager _weatherManager;

        [Header("Theo dõi Runtime (Chỉ đọc)")]
        [SerializeField] private BgmType _currentBgmType = BgmType.None;
        [SerializeField] private bool _isRaining;

        private readonly Dictionary<BgmType, BgmEntry> _bgmLookup = new Dictionary<BgmType, BgmEntry>();
        private readonly Dictionary<SfxType, SfxEntry> _sfxLookup = new Dictionary<SfxType, SfxEntry>();
        private readonly Dictionary<SfxType, float> _lastPlayedTime = new Dictionary<SfxType, float>();

        private AudioSource _bgmSourceA;
        private AudioSource _bgmSourceB;
        private AudioSource _activeBgmSource;
        private AudioSource _fadingOutBgmSource;
        private float _activeBgmTargetRatio;
        private float _crossfadeElapsed;
        private float _crossfadeDuration = 1.5f;
        private bool _isCrossfading;

        private AudioSource _rainSource;
        private float _rainFadeFactor;

        private AudioSource[] _sfxPool;
        private int _nextSfxIndex;

        public float MasterVolume { get; private set; } = 0.9f;
        public float BgmVolume { get; private set; } = 0.6f;
        public float SfxVolume { get; private set; } = 0.85f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            BuildLookups();
            LoadSavedVolumes();
            CreateAudioSources();
        }

        private void OnEnable()
        {
            GameEvents.OnTimePhaseChanged += HandleTimePhaseChanged;
            GameEvents.OnWeatherChanged += HandleWeatherChanged;
            GameEvents.OnPlayerDied += HandlePlayerDied;
            VfxEvents.OnVfxRequested += HandleVfxRequested;
            AudioEvents.OnSfxRequested += PlaySfx;
            AudioEvents.OnBgmRequested += PlayBgm;
        }

        private void OnDisable()
        {
            GameEvents.OnTimePhaseChanged -= HandleTimePhaseChanged;
            GameEvents.OnWeatherChanged -= HandleWeatherChanged;
            GameEvents.OnPlayerDied -= HandlePlayerDied;
            VfxEvents.OnVfxRequested -= HandleVfxRequested;
            AudioEvents.OnSfxRequested -= PlaySfx;
            AudioEvents.OnBgmRequested -= PlayBgm;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void Start()
        {
            if (_timeManager == null)
                _timeManager = FindFirstObjectByType<TimeManager>();

            if (_weatherManager == null)
                _weatherManager = FindFirstObjectByType<WeatherManager>();

            // Đồng bộ nhạc nền theo pha hiện tại nếu đang ở Scene Gameplay
            if (_timeManager != null)
            {
                HandleTimePhaseChanged(_timeManager.CurrentPhase);
            }

            if (_weatherManager != null)
            {
                HandleWeatherChanged(_weatherManager.CurrentWeather);
            }
        }

        private void Update()
        {
            float dt = UnityEngine.Time.unscaledDeltaTime;
            UpdateBgmCrossfade(dt);
            UpdateRainFade(dt);
        }

        // ==================== ĐIỀU KHIỂN BGM & SFX ====================

        public void PlayBgm(BgmType bgmType)
        {
            if (bgmType == _currentBgmType) return;
            _currentBgmType = bgmType;

            if (bgmType == BgmType.None || !_bgmLookup.TryGetValue(bgmType, out BgmEntry entry) || entry.clip == null)
            {
                StopBgmSmooth();
                return;
            }

            AudioSource incoming = (_activeBgmSource == _bgmSourceA) ? _bgmSourceB : _bgmSourceA;
            _fadingOutBgmSource = _activeBgmSource;
            _activeBgmSource = incoming;
            _activeBgmTargetRatio = entry.volume;

            _activeBgmSource.clip = entry.clip;
            _activeBgmSource.volume = 0f;
            _activeBgmSource.loop = true;
            _activeBgmSource.Play();

            _crossfadeDuration = _audioConfig != null ? Mathf.Max(0.1f, _audioConfig.bgmCrossfadeSeconds) : 1.5f;
            _crossfadeElapsed = 0f;
            _isCrossfading = true;
        }

        public void PlaySfx(SfxType sfxType, float volumeScale = 1f)
        {
            if (_sfxPool == null || _sfxPool.Length == 0) return;
            if (!_sfxLookup.TryGetValue(sfxType, out SfxEntry entry) || entry.clip == null) return;

            float minInterval = _audioConfig != null ? _audioConfig.minRepeatIntervalSeconds : 0.06f;
            float now = UnityEngine.Time.unscaledTime;
            if (_lastPlayedTime.TryGetValue(sfxType, out float lastTime) && now - lastTime < minInterval)
                return;

            _lastPlayedTime[sfxType] = now;

            AudioSource src = GetAvailableSfxSource();
            src.pitch = Random.Range(entry.pitchMin, entry.pitchMax);
            src.volume = Mathf.Clamp01(entry.volume * volumeScale * EffectiveSfxVolume * MasterVolume);
            src.PlayOneShot(entry.clip);
        }

        public void SetMasterVolume(float value)
        {
            MasterVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefMasterKey, MasterVolume);
            ApplyCurrentVolumes();
        }

        public void SetBgmVolume(float value)
        {
            BgmVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefBgmKey, BgmVolume);
            ApplyCurrentVolumes();
        }

        public void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefSfxKey, SfxVolume);
            ApplyCurrentVolumes();
        }

        // ==================== LẮNG NGHE SỰ KIỆN TỰ ĐỘNG ====================

        private void HandleTimePhaseChanged(TimePhase phase)
        {
            BgmType targetBgm = (phase == TimePhase.Night || phase == TimePhase.Dusk)
                ? BgmType.Night
                : BgmType.Day;

            PlayBgm(targetBgm);
        }

        private void HandleWeatherChanged(WeatherState weather)
        {
            _isRaining = (weather == WeatherState.Rain);

            if (_isRaining && _rainSource != null && _rainSource.clip != null && !_rainSource.isPlaying)
            {
                _rainSource.Play();
            }
        }

        private void HandlePlayerDied()
        {
            PlaySfx(SfxType.PlayerDeath);
        }

        private void HandleVfxRequested(VfxType vfxType, Vector3 pos, float scale)
        {
            switch (vfxType)
            {
                case VfxType.CannonExplosion: PlaySfx(SfxType.CannonExplosion); break;
                case VfxType.ElectricSpark: PlaySfx(SfxType.ElectricSpark); break;
                case VfxType.ResourceHit: PlaySfx(SfxType.ResourceHit); break;
                case VfxType.ResourceDepleted: PlaySfx(SfxType.ResourceDepleted); break;
                case VfxType.ZombieHit: PlaySfx(SfxType.ZombieHit, 0.85f); break;
                case VfxType.ZombieDeath: PlaySfx(SfxType.ZombieDeath); break;
            }
        }

        // ==================== NỘI BỘ KHỞI TẠO & FADE ====================

        private void BuildLookups()
        {
            _bgmLookup.Clear();
            _sfxLookup.Clear();
            if (_audioConfig == null) return;

            foreach (BgmEntry b in _audioConfig.bgmEntries)
            {
                if (b != null && b.clip != null)
                    _bgmLookup[b.type] = b;
            }

            foreach (SfxEntry s in _audioConfig.sfxEntries)
            {
                if (s != null && s.clip != null)
                    _sfxLookup[s.type] = s;
            }
        }

        private void LoadSavedVolumes()
        {
            float defMaster = _audioConfig != null ? _audioConfig.defaultMasterVolume : 0.9f;
            float defBgm = _audioConfig != null ? _audioConfig.defaultBgmVolume : 0.6f;
            float defSfx = _audioConfig != null ? _audioConfig.defaultSfxVolume : 0.85f;

            MasterVolume = PlayerPrefs.GetFloat(PrefMasterKey, defMaster);
            BgmVolume = PlayerPrefs.GetFloat(PrefBgmKey, defBgm);
            SfxVolume = PlayerPrefs.GetFloat(PrefSfxKey, defSfx);
            IsBgmMuted = PlayerPrefs.GetInt(PrefBgmMutedKey, 0) == 1;
            IsSfxMuted = PlayerPrefs.GetInt(PrefSfxMutedKey, 0) == 1;
        }

        private void CreateAudioSources()
        {
            _bgmSourceA = CreateChildSource("BGM_ChannelA", loop: true);
            _bgmSourceB = CreateChildSource("BGM_ChannelB", loop: true);
            _activeBgmSource = _bgmSourceA;

            _rainSource = CreateChildSource("Ambience_Rain", loop: true);
            if (_audioConfig != null && _audioConfig.rainAmbienceClip != null)
            {
                _rainSource.clip = _audioConfig.rainAmbienceClip;
                _rainSource.volume = 0f;
            }

            int poolSize = _audioConfig != null ? Mathf.Max(4, _audioConfig.sfxSourcePoolSize) : 12;
            _sfxPool = new AudioSource[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                _sfxPool[i] = CreateChildSource($"SFX_Pool_{i:00}", loop: false);
            }
        }

        private AudioSource CreateChildSource(string childName, bool loop)
        {
            GameObject go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            AudioSource src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f; // Âm thanh 2D rõ đều toàn màn hình
            return src;
        }

        private AudioSource GetAvailableSfxSource()
        {
            for (int i = 0; i < _sfxPool.Length; i++)
            {
                int idx = (_nextSfxIndex + i) % _sfxPool.Length;
                if (!_sfxPool[idx].isPlaying)
                {
                    _nextSfxIndex = (idx + 1) % _sfxPool.Length;
                    return _sfxPool[idx];
                }
            }

            AudioSource fallback = _sfxPool[_nextSfxIndex];
            _nextSfxIndex = (_nextSfxIndex + 1) % _sfxPool.Length;
            return fallback;
        }

        private void StopBgmSmooth()
        {
            _fadingOutBgmSource = _activeBgmSource;
            _activeBgmTargetRatio = 0f;
            _crossfadeElapsed = 0f;
            _isCrossfading = true;
        }

        private void UpdateBgmCrossfade(float dt)
        {
            if (!_isCrossfading) return;

            _crossfadeElapsed += dt;
            float t = Mathf.Clamp01(_crossfadeElapsed / _crossfadeDuration);
            float maxBgmVol = _activeBgmTargetRatio * EffectiveBgmVolume * MasterVolume;

            if (_activeBgmSource != null && _activeBgmSource.isPlaying)
                _activeBgmSource.volume = Mathf.Lerp(0f, maxBgmVol, t);

            if (_fadingOutBgmSource != null && _fadingOutBgmSource != _activeBgmSource && _fadingOutBgmSource.isPlaying)
                _fadingOutBgmSource.volume = Mathf.Lerp(_fadingOutBgmSource.volume, 0f, t);

            if (t >= 1f)
            {
                _isCrossfading = false;
                if (_fadingOutBgmSource != null && _fadingOutBgmSource != _activeBgmSource)
                {
                    _fadingOutBgmSource.Stop();
                    _fadingOutBgmSource.volume = 0f;
                }
                ApplyCurrentVolumes();
            }
        }

        private void UpdateRainFade(float dt)
        {
            if (_rainSource == null || _rainSource.clip == null) return;

            float fadeDuration = _audioConfig != null ? Mathf.Max(0.1f, _audioConfig.ambienceFadeSeconds) : 1.2f;
            float target = _isRaining ? 1f : 0f;
            _rainFadeFactor = Mathf.MoveTowards(_rainFadeFactor, target, dt / fadeDuration);

            float rainBase = _audioConfig != null ? _audioConfig.rainAmbienceVolume : 0.35f;
            _rainSource.volume = _rainFadeFactor * rainBase * MasterVolume * (IsSfxMuted ? 0f : 1f);

            if (!_isRaining && _rainFadeFactor <= 0.001f && _rainSource.isPlaying)
                _rainSource.Stop();
        }

        private void ApplyCurrentVolumes()
        {
            if (!_isCrossfading && _activeBgmSource != null && _activeBgmSource.isPlaying)
                _activeBgmSource.volume = _activeBgmTargetRatio * EffectiveBgmVolume * MasterVolume;
        }
        public void ToggleBgmMute()
        {
            IsBgmMuted = !IsBgmMuted;
            PlayerPrefs.SetInt(PrefBgmMutedKey, IsBgmMuted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyCurrentVolumes();
        }

        public void ToggleSfxMute()
        {
            IsSfxMuted = !IsSfxMuted;
            PlayerPrefs.SetInt(PrefSfxMutedKey, IsSfxMuted ? 1 : 0);
            PlayerPrefs.Save();
        }

#if UNITY_EDITOR
        [ContextMenu("Test: Chuyển nhạc Ban ngày (Day)")]
        private void DebugPlayDayBgm() => PlayBgm(BgmType.Day);

        [ContextMenu("Test: Chuyển nhạc Ban đêm (Night)")]
        private void DebugPlayNightBgm() => PlayBgm(BgmType.Night);

        [ContextMenu("Test: Phát SFX Pháo nổ")]
        private void DebugPlayExplosionSfx() => PlaySfx(SfxType.CannonExplosion);

        [ContextMenu("Test: Phát SFX Chế tạo thành công")]
        private void DebugPlayCraftSfx() => PlaySfx(SfxType.CraftSuccess);
#endif
    }
}