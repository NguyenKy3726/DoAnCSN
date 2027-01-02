using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;
using SurvivalGame.Gameplay.Player;
using SurvivalGame.Systems.Grid;
using SurvivalGame.Systems.Time;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng Presenter (Strict MVP) nối sự kiện Gameplay (GameEvents) và trạng thái thế giới
    /// sang GameplayFeedbackHudView mà không để Gameplay/ hay Systems/ tham chiếu tới UI.
    /// </summary>
    public class GameplayFeedbackPresenter : MonoBehaviour
    {
        [Header("Tham chiếu View & Cấu hình")]
        [SerializeField] private GameplayFeedbackHudView _view;
        [SerializeField] private WorldConfigSO _worldConfig;

        [Header("Tham chiếu Thực thể & Hệ thống")]
        [SerializeField] private Camera _worldCamera;
        [SerializeField] private PlayerController _playerController;
        [SerializeField] private PlayerHomeFootArrow2D _playerFootArrow;
        [SerializeField] private PlayerTargetSelector _targetSelector;
        [SerializeField] private BuildingPlacementController _placementController;
        [SerializeField] private TimeManager _timeManager;

        [Header("Màu Chữ nổi nhặt đồ & Sát thương mất máu")]
        [SerializeField] private Color _pickupTextColor = new Color(1f, 0.94f, 0.48f, 1f);
        [SerializeField] private Color _damageTextColor = new Color(1f, 0.26f, 0.26f, 1f);

        private float _lastPickupBurstTime;
        private int _pickupBurstStackIndex;
        private int _lastStunTenths = -1;
        private string _cachedStunLabel = string.Empty;

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            GameEvents.OnItemPickedUp += HandleItemPickedUp;
            GameEvents.OnPlayerDamaged += HandlePlayerDamaged;
            GameEvents.OnHudToastRequested += HandleToastRequested;
            GameEvents.OnDawnReached += HandleDawnReached;
            GameEvents.OnWeatherChanged += HandleWeatherChanged;
            GameEvents.OnRainEnded += HandleRainEnded;

            if (_view != null)
                _view.OnCompassClicked += HandleCompassClicked;
        }

        private void OnDisable()
        {
            GameEvents.OnItemPickedUp -= HandleItemPickedUp;
            GameEvents.OnPlayerDamaged -= HandlePlayerDamaged;
            GameEvents.OnHudToastRequested -= HandleToastRequested;
            GameEvents.OnDawnReached -= HandleDawnReached;
            GameEvents.OnWeatherChanged -= HandleWeatherChanged;
            GameEvents.OnRainEnded -= HandleRainEnded;

            if (_view != null)
                _view.OnCompassClicked -= HandleCompassClicked;
        }

        private void Start()
        {
            ResolveReferences();

            int startDay = _timeManager != null ? _timeManager.CurrentDay : 1;
            float bannerDur = _worldConfig != null ? _worldConfig.dawnDayBannerDurationSeconds : 2.6f;
            _view?.ShowDayBanner($"NGÀY THỨ {startDay}", "Bình minh 05:00 • Sinh tồn & Xây dựng căn cứ", bannerDur);
        }

        private void LateUpdate()
        {
            if (_view == null) return;
            ResolveReferencesIfMissing();

            UpdateStunOverhead();
            UpdateInteractionPrompt();
            UpdateHomeTentCompass();
        }

        private void HandleItemPickedUp(string itemName, int amount, Vector3 worldPos)
        {
            if (_view == null || amount <= 0) return;
            ResolveReferencesIfMissing();

            // Xếp chồng nhẹ khi nhiều vật phẩm bay vào túi trong cùng khoảnh khắc (VD: +4 Gỗ & +1 Mầm cây)
            if (UnityEngine.Time.unscaledTime - _lastPickupBurstTime < 0.22f)
                _pickupBurstStackIndex = (_pickupBurstStackIndex + 1) % 4;
            else
                _pickupBurstStackIndex = 0;

            _lastPickupBurstTime = UnityEngine.Time.unscaledTime;

            Vector3 anchorWorld = _playerController != null ? _playerController.transform.position : worldPos;
            if (!_view.TryWorldToOverlayPoint(_worldCamera, anchorWorld + new Vector3(0f, 0.72f, 0f), out Vector2 pt))
                pt = new Vector2(0f, 48f);

            pt.y += _pickupBurstStackIndex * 24f;

            float dur = _worldConfig != null ? _worldConfig.floatingPickupDurationSeconds : 1.1f;
            _view.SpawnFloatingText(pt, $"+{amount} {itemName}", _pickupTextColor, dur);
        }

        private void HandlePlayerDamaged(float damageAmount, Vector3 sourceWorldPos, bool isCombatHit)
        {
            if (_view == null || damageAmount <= 0.05f) return;
            ResolveReferencesIfMissing();

            float flashIntensity = isCombatHit
                ? Mathf.Clamp(0.38f + damageAmount * 0.011f, 0.38f, 0.78f)
                : 0.30f;
            _view.TriggerDamageFlash(flashIntensity);

            Vector3 anchorWorld = _playerController != null ? _playerController.transform.position : sourceWorldPos;
            if (!_view.TryWorldToOverlayPoint(_worldCamera, anchorWorld + new Vector3(0f, 0.85f, 0f), out Vector2 pt))
                pt = new Vector2(0f, 56f);

            int roundedLoss = Mathf.Max(1, Mathf.RoundToInt(damageAmount));
            _view.SpawnFloatingText(pt, $"-{roundedLoss} HP", _damageTextColor, 0.95f);
        }

        private void HandleToastRequested(string message, bool isWarning)
        {
            if (_view == null || string.IsNullOrEmpty(message)) return;
            float dur = _worldConfig != null ? _worldConfig.hudToastDurationSeconds : 2.2f;
            _view.ShowToast(message, isWarning, dur);
        }

        private void HandleDawnReached(int newDay)
        {
            if (_view == null) return;
            float dur = _worldConfig != null ? _worldConfig.dawnDayBannerDurationSeconds : 2.6f;
            _view.ShowDayBanner($"NGÀY THỨ {newDay}", "Bình minh 05:00 • Đã tiêu diệt Zombie & Tự động lưu", dur);
        }

        private void HandleWeatherChanged(WeatherState state)
        {
            if (_view == null) return;
            if (state == WeatherState.Rain)
            {
                float dur = _worldConfig != null ? _worldConfig.hudToastDurationSeconds : 2.2f;
                _view.ShowToast("Trời bắt đầu mưa (60s) — Sắp nạp đầy hồ nước & mọc lại tài nguyên!", isWarning: false, dur);
            }
        }

        private void HandleRainEnded()
        {
            if (_view == null) return;
            float dur = _worldConfig != null ? _worldConfig.hudToastDurationSeconds : 2.2f;
            _view.ShowToast("Mưa đã tạnh — Hồ nước đầy 100%, tài nguyên & thú hoang đã tái sinh!", isWarning: false, dur);
        }

        private void UpdateStunOverhead()
        {
            if (_playerController == null || !_playerController.IsStunned)
            {
                _lastStunTenths = -1;
                _view.SetStunOverhead(false, Vector2.zero, string.Empty);
                return;
            }

            if (!_view.TryWorldToOverlayPoint(_worldCamera, _playerController.transform.position + new Vector3(0f, 0.55f, 0f), out Vector2 pt))
                pt = new Vector2(0f, 64f);

            int tenths = Mathf.CeilToInt(_playerController.RemainingStunTime * 10f);
            if (tenths != _lastStunTenths)
            {
                _lastStunTenths = tenths;
                int slowPct = Mathf.RoundToInt((_worldConfig != null ? _worldConfig.stunSlowPercent : 0.40f) * 100f);
                _cachedStunLabel = $"CHOÁNG! -{slowPct}% tốc ({(tenths * 0.1f):0.0}s)";
            }

            _view.SetStunOverhead(true, pt, _cachedStunLabel);
        }

        private void UpdateInteractionPrompt()
        {
            bool hidePrompt = UnityEngine.Time.timeScale <= 0f
                           || InteractionUIEvents.IsAnyModalOpen
                           || (_placementController != null && _placementController.IsBuildModeActive)
                           || _targetSelector == null
                           || _targetSelector.CurrentInteractable == null;

            if (hidePrompt)
            {
                _view.SetInteractionPrompt(false, string.Empty);
                return;
            }

            string prompt = _targetSelector.CurrentInteractable.GetPromptText();
            _view.SetInteractionPrompt(!string.IsNullOrEmpty(prompt), prompt);
        }

        private void HandleCompassClicked()
        {
            if (TentBuilding.ActiveBeaconTent == null) return;
            GameEvents.RaiseHomeFootArrowRequested();
        }

        private void UpdateHomeTentCompass()
        {
            // Chỉ hiện La bàn khi có Lều đang BẬT định vị (không giới hạn khoảng cách 12m; khi tắt Lều thì ẩn hoàn toàn)
            TentBuilding beaconTent = TentBuilding.ActiveBeaconTent;
            if (_playerController == null || beaconTent == null)
            {
                _view.SetHomeCompass(false, 0f, 0, false);
                return;
            }

            Vector2 toTent = (Vector2)beaconTent.transform.position - (Vector2)_playerController.transform.position;
            float dist = toTent.magnitude;
            float angleDeg = dist > 0.001f ? (Mathf.Atan2(toTent.y, toTent.x) * Mathf.Rad2Deg) : 90f;
            bool footArrowOn = _playerFootArrow != null && _playerFootArrow.IsArrowActive;

            _view.SetHomeCompass(true, angleDeg, Mathf.RoundToInt(dist), footArrowOn);
        }

        private void ResolveReferences()
        {
            if (_view == null) TryGetComponent(out _view);
            if (_worldCamera == null) _worldCamera = Camera.main;
            if (_playerController == null) _playerController = FindFirstObjectByType<PlayerController>();
            if (_playerController != null)
            {
                if (_targetSelector == null) _playerController.TryGetComponent(out _targetSelector);
                if (_playerFootArrow == null && !_playerController.TryGetComponent(out _playerFootArrow))
                    _playerFootArrow = _playerController.gameObject.AddComponent<PlayerHomeFootArrow2D>();
            }
            if (_placementController == null) _placementController = FindFirstObjectByType<BuildingPlacementController>();
            if (_timeManager == null) _timeManager = FindFirstObjectByType<TimeManager>();
        }

        private void ResolveReferencesIfMissing()
        {
            if (_worldCamera == null) _worldCamera = Camera.main;
            if (_playerController == null)
            {
                _playerController = FindFirstObjectByType<PlayerController>();
                if (_playerController != null)
                {
                    if (_targetSelector == null) _playerController.TryGetComponent(out _targetSelector);
                    if (_playerFootArrow == null && !_playerController.TryGetComponent(out _playerFootArrow))
                        _playerFootArrow = _playerController.gameObject.AddComponent<PlayerHomeFootArrow2D>();
                }
            }
        }
    }
}

