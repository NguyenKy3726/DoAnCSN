using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SurvivalGame.UI
{
    /// <summary>
    /// Tầng View thuần hiển thị (Strict MVP, 0 GC Pool) cho toàn bộ phản hồi trực quan trong trận chuẩn Mine Survival:
    /// 1) Bể 8 chữ nổi nhặt đồ (+4 Gỗ, +2 Quặng Sắt...) bay lên từ vị trí nhân vật.
    /// 2) Huy hiệu CHOÁNG (-40% tốc) bám phía trên đầu nhân vật trong 5 giây ngộ độc.
    /// 3) Banner NGÀY THỨ X hiện mượt lúc 05:00 Bình minh (AC-015 / AC-053).
    /// 4) Thanh Toast thông báo ngắn ("Hòm đồ đã đầy!", "Lửa trại đang tắt!", "Hồ đã cạn!"...).
    /// 5) Thanh nhắc Tương tác (GetPromptText) khi trỏ vào công trình.
    /// 6) La bàn nhỏ chỉ hướng & khoảng cách về Lều chính (Home Tent Compass) khi đi xa > 12m trên Đảo 12x.
    /// </summary>
    public class GameplayFeedbackHudView : MonoBehaviour
    {
        private struct FloatingTextSlot
        {
            public bool Active;
            public Vector2 StartPos;
            public float Elapsed;
            public float Duration;
            public Color BaseColor;
        }

        [Header("Khung tham chiếu toạ độ Canvas 1920x1080")]
        [SerializeField] private RectTransform _overlayRect;

        [Header("1. Bể Chữ nổi nhặt vật phẩm (Pooled 0 GC)")]
        [SerializeField] private TMP_Text[] _floatingTexts;
        [SerializeField] private float _floatRisePixels = 56f;

        [Header("2. Huy hiệu Choáng bám đầu Nhân vật")]
        [SerializeField] private RectTransform _stunBadgeRect;
        [SerializeField] private TMP_Text _stunBadgeText;
        [SerializeField] private Vector2 _stunScreenOffset = new Vector2(0f, 58f);

        [Header("3. Banner Bình minh Qua ngày mới (05:00)")]
        [SerializeField] private CanvasGroup _dayBannerGroup;
        [SerializeField] private TMP_Text _dayBannerTitleText;
        [SerializeField] private TMP_Text _dayBannerSubtitleText;

        [Header("4. Thanh Toast Thông báo ngắn")]
        [SerializeField] private CanvasGroup _toastGroup;
        [SerializeField] private Image _toastBgImage;
        [SerializeField] private TMP_Text _toastText;
        [SerializeField] private Color _toastWarningBgColor = new Color(0.46f, 0.14f, 0.12f, 0.92f);
        [SerializeField] private Color _toastInfoBgColor = new Color(0.14f, 0.34f, 0.24f, 0.92f);

        [Header("5. Dòng nhắc Tương tác Công trình (GetPromptText)")]
        [SerializeField] private GameObject _promptRoot;
        [SerializeField] private TMP_Text _promptText;

        [Header("6. Nút La bàn chỉ hướng về Lều (Nhấn để hiện mũi tên dưới chân 5s)")]
        [SerializeField] private GameObject _compassRoot;
        [SerializeField] private Button _compassButton;
        [SerializeField] private Image _compassBgImage;
        [SerializeField] private RectTransform _compassArrowRect;
        [SerializeField] private TMP_Text _compassDistanceText;
        [SerializeField] private Color _compassIdleBgColor = new Color(0.10f, 0.12f, 0.15f, 0.90f);
        [SerializeField] private Color _compassActiveBgColor = new Color(0.14f, 0.38f, 0.24f, 0.95f);

        [Header("7. Viền đỏ chớp cảnh báo khi bị tấn công / mất HP (Tự dựng 0 GC)")]
        [SerializeField] private Image _damageVignetteImage;
        [SerializeField] private Color _damageVignetteColor = new Color(0.92f, 0.10f, 0.10f, 1f);
        [SerializeField] private float _damageFlashFadeSpeed = 1.85f;

        private static Sprite _sharedDamageVignetteSprite;

        public event Action OnCompassClicked;

        private Canvas _parentCanvas;
        private FloatingTextSlot[] _floatStates;
        private int _nextFloatCursor;
        private float _damageFlashAlpha;

        private float _dayBannerElapsed;
        private float _dayBannerDuration;
        private bool _dayBannerActive;

        private float _toastElapsed;
        private float _toastDuration;
        private bool _toastActive;

        private string _lastPromptValue = string.Empty;
        private string _lastStunValue = string.Empty;
        private int _lastCompassMeters = -1;

        private void Awake()
        {
            if (_overlayRect == null)
                _overlayRect = GetComponent<RectTransform>();

            _parentCanvas = GetComponentInParent<Canvas>();

            int poolLen = _floatingTexts != null ? _floatingTexts.Length : 0;
            _floatStates = new FloatingTextSlot[poolLen];
            for (int i = 0; i < poolLen; i++)
            {
                if (_floatingTexts[i] != null)
                    _floatingTexts[i].gameObject.SetActive(false);
            }

            if (_stunBadgeRect != null) _stunBadgeRect.gameObject.SetActive(false);
            if (_dayBannerGroup != null)
            {
                _dayBannerGroup.alpha = 0f;
                _dayBannerGroup.gameObject.SetActive(false);
            }
            if (_toastGroup != null)
            {
                _toastGroup.alpha = 0f;
                _toastGroup.gameObject.SetActive(false);
            }
            if (_promptRoot != null) _promptRoot.SetActive(false);
            if (_compassButton != null)
                _compassButton.onClick.AddListener(() => OnCompassClicked?.Invoke());
            if (_compassRoot != null) _compassRoot.SetActive(false);

            EnsureDamageVignetteBuilt();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            TickFloatingTexts(dt);
            TickDayBanner(dt);
            TickToast(dt);
            TickDamageVignette(dt);
        }

        public bool TryWorldToOverlayPoint(Camera worldCamera, Vector3 worldPos, out Vector2 anchoredPoint)
        {
            anchoredPoint = Vector2.zero;
            if (_overlayRect == null || worldCamera == null) return false;

            Vector3 screenPt = worldCamera.WorldToScreenPoint(worldPos);
            if (screenPt.z < 0f) return false;

            Camera uiCam = (_parentCanvas != null && _parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? _parentCanvas.worldCamera
                : null;

            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_overlayRect, screenPt, uiCam, out anchoredPoint);
        }

        // ==================== 1. CHỮ NỔI NHẶT VẬT PHẨM ====================

        public void SpawnFloatingText(Vector2 startAnchoredPos, string message, Color textColor, float durationSeconds)
        {
            if (_floatingTexts == null || _floatingTexts.Length == 0) return;

            int chosen = -1;
            for (int i = 0; i < _floatingTexts.Length; i++)
            {
                int idx = (_nextFloatCursor + i) % _floatingTexts.Length;
                if (!_floatStates[idx].Active)
                {
                    chosen = idx;
                    break;
                }
            }

            if (chosen < 0)
                chosen = _nextFloatCursor;

            _nextFloatCursor = (chosen + 1) % _floatingTexts.Length;

            TMP_Text label = _floatingTexts[chosen];
            if (label == null) return;

            _floatStates[chosen] = new FloatingTextSlot
            {
                Active = true,
                StartPos = startAnchoredPos,
                Elapsed = 0f,
                Duration = Mathf.Max(0.35f, durationSeconds),
                BaseColor = textColor
            };

            label.text = message;
            label.color = textColor;
            label.rectTransform.anchoredPosition = startAnchoredPos;
            if (!label.gameObject.activeSelf)
                label.gameObject.SetActive(true);
        }

        private void TickFloatingTexts(float dt)
        {
            if (_floatStates == null) return;

            for (int i = 0; i < _floatStates.Length; i++)
            {
                if (!_floatStates[i].Active) continue;

                TMP_Text label = _floatingTexts[i];
                if (label == null)
                {
                    _floatStates[i].Active = false;
                    continue;
                }

                _floatStates[i].Elapsed += dt;
                float t = Mathf.Clamp01(_floatStates[i].Elapsed / _floatStates[i].Duration);

                if (t >= 1f)
                {
                    _floatStates[i].Active = false;
                    label.gameObject.SetActive(false);
                    continue;
                }

                float easedY = (1f - (1f - t) * (1f - t)) * _floatRisePixels;
                label.rectTransform.anchoredPosition = _floatStates[i].StartPos + new Vector2(0f, easedY);

                Color c = _floatStates[i].BaseColor;
                c.a = t < 0.6f ? c.a : Mathf.Lerp(c.a, 0f, (t - 0.6f) / 0.4f);
                label.color = c;
            }
        }

        // ==================== 2. HUY HIỆU CHOÁNG BÁM ĐẦU ====================

        public void SetStunOverhead(bool visible, Vector2 playerAnchoredPos, string labelText)
        {
            if (_stunBadgeRect == null) return;

            if (_stunBadgeRect.gameObject.activeSelf != visible)
                _stunBadgeRect.gameObject.SetActive(visible);

            if (!visible)
            {
                _lastStunValue = string.Empty;
                return;
            }

            float wobbleY = Mathf.Sin(Time.unscaledTime * 8f) * 3f;
            _stunBadgeRect.anchoredPosition = playerAnchoredPos + _stunScreenOffset + new Vector2(0f, wobbleY);

            if (_stunBadgeText != null && labelText != _lastStunValue)
            {
                _lastStunValue = labelText;
                _stunBadgeText.text = labelText;
            }
        }

        // ==================== 3. BANNER NGÀY THỨ X (05:00) ====================

        public void ShowDayBanner(string title, string subtitle, float durationSeconds)
        {
            if (_dayBannerGroup == null) return;

            if (_dayBannerTitleText != null) _dayBannerTitleText.text = title;
            if (_dayBannerSubtitleText != null) _dayBannerSubtitleText.text = subtitle;

            _dayBannerElapsed = 0f;
            _dayBannerDuration = Mathf.Max(1f, durationSeconds);
            _dayBannerActive = true;
            _dayBannerGroup.alpha = 0f;

            if (!_dayBannerGroup.gameObject.activeSelf)
                _dayBannerGroup.gameObject.SetActive(true);
        }

        private void TickDayBanner(float dt)
        {
            if (!_dayBannerActive || _dayBannerGroup == null) return;

            _dayBannerElapsed += dt;
            if (_dayBannerElapsed >= _dayBannerDuration)
            {
                _dayBannerActive = false;
                _dayBannerGroup.alpha = 0f;
                _dayBannerGroup.gameObject.SetActive(false);
                return;
            }

            const float fadeIn = 0.28f;
            const float fadeOut = 0.50f;
            float remain = _dayBannerDuration - _dayBannerElapsed;

            if (_dayBannerElapsed < fadeIn)
                _dayBannerGroup.alpha = Mathf.Clamp01(_dayBannerElapsed / fadeIn);
            else if (remain < fadeOut)
                _dayBannerGroup.alpha = Mathf.Clamp01(remain / fadeOut);
            else
                _dayBannerGroup.alpha = 1f;
        }

        // ==================== 4. TOAST THÔNG BÁO NGẮN ====================

        public void ShowToast(string message, bool isWarning, float durationSeconds)
        {
            if (_toastGroup == null || string.IsNullOrEmpty(message)) return;

            if (_toastText != null) _toastText.text = message;
            if (_toastBgImage != null) _toastBgImage.color = isWarning ? _toastWarningBgColor : _toastInfoBgColor;

            _toastElapsed = 0f;
            _toastDuration = Mathf.Max(0.8f, durationSeconds);
            _toastActive = true;
            _toastGroup.alpha = 1f;

            if (!_toastGroup.gameObject.activeSelf)
                _toastGroup.gameObject.SetActive(true);
        }

        private void TickToast(float dt)
        {
            if (!_toastActive || _toastGroup == null) return;

            _toastElapsed += dt;
            if (_toastElapsed >= _toastDuration)
            {
                _toastActive = false;
                _toastGroup.alpha = 0f;
                _toastGroup.gameObject.SetActive(false);
                return;
            }

            const float fadeOut = 0.40f;
            float remain = _toastDuration - _toastElapsed;
            _toastGroup.alpha = remain < fadeOut ? Mathf.Clamp01(remain / fadeOut) : 1f;
        }

        // ==================== 5. NHÃN NHẮC TƯƠNG TÁC ====================

        public void SetInteractionPrompt(bool visible, string prompt)
        {
            if (_promptRoot == null) return;

            bool shouldShow = visible && !string.IsNullOrEmpty(prompt);
            if (_promptRoot.activeSelf != shouldShow)
                _promptRoot.SetActive(shouldShow);

            if (!shouldShow)
            {
                _lastPromptValue = string.Empty;
                return;
            }

            if (_promptText != null && prompt != _lastPromptValue)
            {
                _lastPromptValue = prompt;
                _promptText.text = prompt;
            }
        }

        // ==================== 6. NÚT LA BÀN CHỈ HƯỚNG VỀ LỀU ====================

        private bool _lastFootArrowActive;

        public void SetHomeCompass(bool visible, float angleDegreesFromRight, int distanceMeters, bool isFootArrowActive)
        {
            if (_compassRoot == null) return;

            if (_compassRoot.activeSelf != visible)
                _compassRoot.SetActive(visible);

            if (!visible)
            {
                _lastCompassMeters = -1;
                _lastFootArrowActive = false;
                return;
            }

            if (_compassArrowRect != null)
            {
                // Sprite mũi tên mặc định hướng lên (+Y = 90 độ)
                _compassArrowRect.localRotation = Quaternion.Euler(0f, 0f, angleDegreesFromRight - 90f);
            }

            if (_compassBgImage != null && isFootArrowActive != _lastFootArrowActive)
            {
                _lastFootArrowActive = isFootArrowActive;
                _compassBgImage.color = isFootArrowActive ? _compassActiveBgColor : _compassIdleBgColor;
            }

            if (_compassDistanceText != null && distanceMeters != _lastCompassMeters)
            {
                _lastCompassMeters = distanceMeters;
                _compassDistanceText.text = $"{distanceMeters}m";
            }
        }

        // ==================== 7. VIỀN ĐỎ MÀN HÌNH KHI MẤT HP ====================

        public void TriggerDamageFlash(float intensity01 = 0.58f)
        {
            EnsureDamageVignetteBuilt();
            if (_damageVignetteImage == null) return;

            _damageFlashAlpha = Mathf.Clamp(Mathf.Max(_damageFlashAlpha, intensity01), 0.18f, 0.85f);
            Color c = _damageVignetteColor;
            c.a = _damageFlashAlpha;
            _damageVignetteImage.color = c;
            if (!_damageVignetteImage.enabled)
                _damageVignetteImage.enabled = true;
        }

        private void TickDamageVignette(float dt)
        {
            if (_damageVignetteImage == null || _damageFlashAlpha <= 0f)
                return;

            _damageFlashAlpha = Mathf.MoveTowards(_damageFlashAlpha, 0f, dt * _damageFlashFadeSpeed);
            if (_damageFlashAlpha <= 0.005f)
            {
                _damageFlashAlpha = 0f;
                _damageVignetteImage.enabled = false;
                return;
            }

            Color c = _damageVignetteColor;
            c.a = _damageFlashAlpha;
            _damageVignetteImage.color = c;
        }

        private void EnsureDamageVignetteBuilt()
        {
            if (_damageVignetteImage == null && _overlayRect != null)
            {
                Transform existing = _overlayRect.Find("DamageVignetteOverlay");
                GameObject vigObj;
                if (existing != null)
                {
                    vigObj = existing.gameObject;
                }
                else
                {
                    vigObj = new GameObject("DamageVignetteOverlay", typeof(RectTransform), typeof(Image));
                    RectTransform rt = vigObj.GetComponent<RectTransform>();
                    rt.SetParent(_overlayRect, false);
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                    rt.SetAsFirstSibling();
                }

                _damageVignetteImage = vigObj.GetComponent<Image>();
            }

            if (_damageVignetteImage != null)
            {
                _damageVignetteImage.raycastTarget = false;
                if (_damageVignetteImage.sprite == null)
                    _damageVignetteImage.sprite = GetOrCreateDamageVignetteSprite();
                _damageVignetteImage.type = Image.Type.Simple;
                _damageVignetteImage.preserveAspect = false;
                if (_damageFlashAlpha <= 0.005f)
                    _damageVignetteImage.enabled = false;
            }
        }

        private static Sprite GetOrCreateDamageVignetteSprite()
        {
            if (_sharedDamageVignetteSprite != null)
                return _sharedDamageVignetteSprite;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Tex_DamageVignette_Procedural",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f; // -1..+1
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f; // -1..+1
                    // Khoảng cách Chebyshev kết hợp Euclidean để ôm đều 4 cạnh và đậm hơn ở 4 góc màn hình
                    float edgeDist = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                    float radialDist = Mathf.Sqrt(nx * nx + ny * ny) * 0.75f;
                    float d = Mathf.Max(edgeDist, radialDist);

                    // Trong suốt hoàn toàn ở vùng giữa màn hình (d <= 0.56), mượt dần ra mép ngoài
                    float t = Mathf.Clamp01((d - 0.56f) / 0.44f);
                    float alpha = t * t;
                    byte aByte = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, aByte);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);

            _sharedDamageVignetteSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                64f);

            return _sharedDamageVignetteSprite;
        }
    }
}

