using UnityEngine;
using SurvivalGame.Core;
using SurvivalGame.Data;
using SurvivalGame.Gameplay.Buildings;

namespace SurvivalGame.Gameplay.Player
{
    /// <summary>
    /// Mũi tên chỉ đường dưới chân nhân vật (World-Space, 0 GC, không phụ thuộc Canvas — Strict MVP):
    /// - Kích hoạt khi người chơi nhấn vào nút La bàn trên HUD (khi Lều đang BẬT định vị).
    /// - Nằm dưới chân nhân vật ở khoảng cách homeFootArrowRadius (~1.0m), xoay chỉ TRỰC TIẾP về tâm Lều.
    /// - Tự động tắt sau homeFootArrowDurationSeconds (5.0s) hoặc tắt ngay nếu Lều bị TẮT định vị / bị phá hủy.
    /// - Có thể nhấn lại La bàn bất cứ lúc nào để bật lại / làm mới 5 giây.
    /// </summary>
    public class PlayerHomeFootArrow2D : MonoBehaviour
    {
        private static Sprite _runtimeArrowSprite;
        private static Material _runtimeUnlitMaterial;

        [Header("Cấu hình Zero-Hardcode & Hình ảnh")]
        [SerializeField] private WorldConfigSO _worldConfig;
        [SerializeField] private Transform _arrowTransform;
        [SerializeField] private SpriteRenderer _arrowRenderer;
        [SerializeField] private Sprite _arrowSpriteOverride;
        [SerializeField] private Color _arrowColor = new Color(0.36f, 1f, 0.52f, 0.94f);
        [SerializeField] private Vector3 _arrowScale = new Vector3(0.46f, 0.46f, 1f);

        private float _remainingTimer;

        public bool IsArrowActive => _remainingTimer > 0f && TentBuilding.ActiveBeaconTent != null;
        public float RemainingSeconds => Mathf.Max(0f, _remainingTimer);

        private void Awake()
        {
            EnsureArrowVisual();
            SetVisualVisible(false);
        }

        private void OnEnable()
        {
            GameEvents.OnHomeFootArrowRequested += HandleArrowRequested;
        }

        private void OnDisable()
        {
            GameEvents.OnHomeFootArrowRequested -= HandleArrowRequested;
            _remainingTimer = 0f;
            SetVisualVisible(false);
        }

        private void LateUpdate()
        {
            if (_remainingTimer <= 0f)
                return;

            TentBuilding targetTent = TentBuilding.ActiveBeaconTent;
            if (targetTent == null)
            {
                _remainingTimer = 0f;
                SetVisualVisible(false);
                return;
            }

            _remainingTimer -= Time.deltaTime;
            if (_remainingTimer <= 0f)
            {
                _remainingTimer = 0f;
                SetVisualVisible(false);
                return;
            }

            UpdateArrowTransformAndFade(targetTent.transform.position);
        }

        public void ActivateFootArrow()
        {
            TentBuilding targetTent = TentBuilding.ActiveBeaconTent;
            if (targetTent == null)
            {
                _remainingTimer = 0f;
                SetVisualVisible(false);
                return;
            }

            EnsureArrowVisual();
            float duration = _worldConfig != null ? Mathf.Max(0.5f, _worldConfig.homeFootArrowDurationSeconds) : 5.0f;
            _remainingTimer = duration;

            SetVisualVisible(true);
            UpdateArrowTransformAndFade(targetTent.transform.position);
            AudioEvents.RaiseSfx(SfxType.UiClick, 0.85f);
        }

        private void HandleArrowRequested()
        {
            ActivateFootArrow();
        }

        private void UpdateArrowTransformAndFade(Vector3 tentWorldPos)
        {
            if (_arrowTransform == null || _arrowRenderer == null) return;

            Vector2 playerPos = transform.position;
            Vector2 toTent = (Vector2)tentWorldPos - playerPos;
            float dist = toTent.magnitude;
            Vector2 dir = dist > 0.001f ? (toTent / dist) : Vector2.up;

            float targetRadius = _worldConfig != null ? Mathf.Max(0.35f, _worldConfig.homeFootArrowRadius) : 1.0f;

            // Khi đứng sát cạnh Lều (< 1.15m), thu nhẹ bán kính để mũi tên vẫn nằm giữa nhân vật và Lều,
            // chỉ thẳng vào tâm Lều mà không bị lố sang phía bên kia Lều
            float effectiveRadius = dist < targetRadius + 0.20f
                ? Mathf.Max(0.28f, dist * 0.62f)
                : targetRadius;

            float pulseOffset = Mathf.Sin(Time.time * 8.5f) * 0.06f;
            Vector2 worldPos = playerPos + dir * (effectiveRadius + pulseOffset);

            _arrowTransform.position = new Vector3(worldPos.x, worldPos.y, 0f);

            // Sprite mũi tên gốc hướng lên (+Y = 90 độ) -> xoay đầu mũi tên chĩa thẳng trực tiếp vào Lều
            float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            _arrowTransform.rotation = Quaternion.Euler(0f, 0f, angleDeg - 90f);
            _arrowTransform.localScale = _arrowScale;

            Color c = _arrowColor;
            if (_remainingTimer < 0.45f)
                c.a *= Mathf.Clamp01(_remainingTimer / 0.45f);
            _arrowRenderer.color = c;
        }

        private void EnsureArrowVisual()
        {
            if (_arrowTransform == null)
            {
                Transform existing = transform.Find("HomeFootArrow");
                if (existing != null)
                {
                    _arrowTransform = existing;
                }
                else
                {
                    GameObject go = new GameObject("HomeFootArrow");
                    go.transform.SetParent(transform, false);
                    _arrowTransform = go.transform;
                }
            }

            if (_arrowRenderer == null && !_arrowTransform.TryGetComponent(out _arrowRenderer))
                _arrowRenderer = _arrowTransform.gameObject.AddComponent<SpriteRenderer>();

            if (_arrowRenderer != null)
            {
                if (_arrowSpriteOverride != null)
                    _arrowRenderer.sprite = _arrowSpriteOverride;
                else if (_arrowRenderer.sprite == null)
                    _arrowRenderer.sprite = GetOrCreateArrowSprite();

                Material unlit = GetOrCreateUnlitMaterial();
                if (unlit != null)
                    _arrowRenderer.sharedMaterial = unlit;

                int entitiesLayer = SortingLayer.NameToID("Entities");
                if (SortingLayer.IsValid(entitiesLayer))
                    _arrowRenderer.sortingLayerID = entitiesLayer;

                // Đặt ngay dưới/cạnh chân nhân vật nhưng nổi trên toàn bộ mặt đất & bóng tối ban đêm
                _arrowRenderer.sortingOrder = 9;
                _arrowRenderer.color = _arrowColor;
            }

            _arrowTransform.localScale = _arrowScale;
        }

        private void SetVisualVisible(bool visible)
        {
            if (_arrowTransform != null && _arrowTransform.gameObject.activeSelf != visible)
                _arrowTransform.gameObject.SetActive(visible);
        }

        private static Sprite GetOrCreateArrowSprite()
        {
            if (_runtimeArrowSprite != null) return _runtimeArrowSprite;

            const int s = 64;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                name = "Runtime_HomeFootArrow",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color darkRim = new Color(0.06f, 0.22f, 0.10f, 1f);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float u = (x + 0.5f) / s;
                    float v = (y + 0.5f) / s;

                    // Mũi tên chevron nhọn hướng lên (+Y) có viền đậm sắc nét
                    float halfW = Mathf.Lerp(0.38f, 0.02f, Mathf.InverseLerp(0.14f, 0.90f, v));
                    bool inOuter = v >= 0.14f && v <= 0.90f && Mathf.Abs(u - 0.5f) <= halfW;
                    bool notch = v < 0.32f && Mathf.Abs(u - 0.5f) < (0.32f - v) * 0.95f;

                    if (!inOuter || notch)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    bool isBorder = v <= 0.18f || v >= 0.86f || Mathf.Abs(u - 0.5f) >= halfW - 0.045f
                                 || (v < 0.36f && Mathf.Abs(u - 0.5f) < (0.36f - v) * 0.95f);
                    tex.SetPixel(x, y, isBorder ? darkRim : Color.white);
                }
            }

            tex.Apply();
            _runtimeArrowSprite = Sprite.Create(tex, new Rect(0f, 0f, s, s), new Vector2(0.5f, 0.5f), 64f);
            return _runtimeArrowSprite;
        }

        private static Material GetOrCreateUnlitMaterial()
        {
            if (_runtimeUnlitMaterial != null) return _runtimeUnlitMaterial;

            Shader sh = Shader.Find("Sprites/Default");
            if (sh != null)
                _runtimeUnlitMaterial = new Material(sh) { name = "Mat_HomeFootArrow_Unlit" };

            return _runtimeUnlitMaterial;
        }
    }
}

