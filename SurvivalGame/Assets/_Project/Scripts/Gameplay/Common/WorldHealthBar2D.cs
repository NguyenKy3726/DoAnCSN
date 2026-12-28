using UnityEngine;
using SurvivalGame.Data;

namespace SurvivalGame.Gameplay
{
    /// <summary>
    /// Thanh máu nhỏ tại chỗ (World-Space, 0 GC, không phụ thuộc UI/Canvas — Strict MVP):
    /// - Nằm ngay phía trên đầu thực thể bị mất HP (Công trình có máu, Động vật, Zombie; KHÔNG gắn cho ResourceNode).
    /// - Chỉ hiện lên trong entityHpBarVisibleSeconds (4 giây) mỗi khi bị tấn công; ngừng bị đánh 4s tự ẩn,
    ///   bị đánh tiếp lại hiện 4s; chết hoặc hồi đầy 100% HP thì ẩn ngay lập tức.
    /// - Tự bù góc xoay và bù lật ngang (localScale.x < 0 của Động vật) để thanh luôn nằm ngang căn trái chuẩn.
    /// </summary>
    public class WorldHealthBar2D : MonoBehaviour
    {
        private static Sprite _sharedUnitSprite;
        private static Material _sharedUnlitMaterial;

        [Header("Cấu hình kích thước & vị trí trên đầu thực thể")]
        [SerializeField] private Vector3 _headOffset = new Vector3(0f, 0.62f, 0f);
        [SerializeField] private Vector2 _barInnerSize = new Vector2(0.72f, 0.09f);
        [SerializeField] private float _borderPadding = 0.04f;

        [Header("Bảng màu theo tỷ lệ % HP")]
        [SerializeField] private Color _highHpColor = new Color(0.24f, 0.92f, 0.36f, 0.95f);
        [SerializeField] private Color _midHpColor = new Color(0.98f, 0.80f, 0.18f, 0.95f);
        [SerializeField] private Color _lowHpColor = new Color(0.96f, 0.24f, 0.22f, 0.95f);

        [Header("Tham chiếu nội bộ (Tự dựng nếu để trống)")]
        [SerializeField] private Transform _barRoot;
        [SerializeField] private SpriteRenderer _bgRenderer;
        [SerializeField] private SpriteRenderer _trackRenderer;
        [SerializeField] private SpriteRenderer _fillRenderer;

        private float _hideTimer;
        private float _currentRatio = 1f;
        private bool _isBarBuilt;

        public bool IsVisible => _barRoot != null && _barRoot.gameObject.activeSelf;

        // ==================== STATIC TIỆN ÍCH GỌI TỪ BUILDING / ANIMAL / ZOMBIE ====================

        public static void ShowOnHit(
            Transform owner,
            float currentHp,
            float maxHp,
            WorldConfigSO worldConfig,
            float yOffset = 0.62f,
            float barWidth = 0.72f)
        {
            if (owner == null || maxHp <= 0f) return;

            if (currentHp <= 0f || currentHp >= maxHp - 0.001f)
            {
                HideIfPresent(owner);
                return;
            }

            if (!owner.TryGetComponent(out WorldHealthBar2D bar))
            {
                bar = owner.gameObject.AddComponent<WorldHealthBar2D>();
                bar._headOffset = new Vector3(0f, yOffset, 0f);
                bar._barInnerSize = new Vector2(barWidth, 0.09f);
            }

            float duration = worldConfig != null ? Mathf.Max(0.5f, worldConfig.entityHpBarVisibleSeconds) : 4f;
            bar.ShowForDuration(currentHp / maxHp, duration);
        }

        public static void RefreshIfVisible(Transform owner, float currentHp, float maxHp)
        {
            if (owner == null) return;
            if (!owner.TryGetComponent(out WorldHealthBar2D bar) || !bar.IsVisible) return;

            if (maxHp <= 0f || currentHp <= 0f || currentHp >= maxHp - 0.001f)
            {
                bar.HideImmediate();
                return;
            }

            bar.ApplyRatioVisual(currentHp / maxHp);
        }

        public static void HideIfPresent(Transform owner)
        {
            if (owner == null) return;
            if (owner.TryGetComponent(out WorldHealthBar2D bar))
                bar.HideImmediate();
        }

        // ==================== VÒNG ĐỜI INSTANCE ====================

        private void Awake()
        {
            EnsureBarVisualsBuilt();
            HideImmediate();
        }

        private void OnDisable()
        {
            _hideTimer = 0f;
            if (_barRoot != null && _barRoot.gameObject.activeSelf)
                _barRoot.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (_hideTimer <= 0f)
                return;

            _hideTimer -= Time.deltaTime;
            if (_hideTimer <= 0f)
            {
                HideImmediate();
                return;
            }

            SyncWorldPose();
        }

        public void ConfigureLayout(float yOffset, float width)
        {
            _headOffset = new Vector3(0f, yOffset, 0f);
            _barInnerSize = new Vector2(Mathf.Max(0.25f, width), 0.09f);
            EnsureBarVisualsBuilt();
            HideImmediate();
        }

        public void ShowForDuration(float normalizedHp, float durationSeconds)
        {
            EnsureBarVisualsBuilt();
            if (_barRoot == null) return;

            _hideTimer = Mathf.Max(0.2f, durationSeconds);
            if (!_barRoot.gameObject.activeSelf)
                _barRoot.gameObject.SetActive(true);

            SyncWorldPose();
            ApplyRatioVisual(normalizedHp);
        }

        public void HideImmediate()
        {
            _hideTimer = 0f;
            if (_barRoot != null && _barRoot.gameObject.activeSelf)
                _barRoot.gameObject.SetActive(false);
        }

        private void SyncWorldPose()
        {
            if (_barRoot == null) return;

            // Giữ thanh máu luôn nằm ngang ngay phía trên đầu thực thể theo tọa độ thế giới,
            // không bị xoay nghiêng hay lật ngược khi Động vật đảo dấu localScale.x
            _barRoot.position = transform.position + _headOffset;
            _barRoot.rotation = Quaternion.identity;

            Vector3 parentLossy = transform.lossyScale;
            float invX = Mathf.Abs(parentLossy.x) > 0.001f ? (1f / parentLossy.x) : 1f;
            float invY = Mathf.Abs(parentLossy.y) > 0.001f ? (1f / parentLossy.y) : 1f;
            _barRoot.localScale = new Vector3(invX, invY, 1f);
        }

        private void ApplyRatioVisual(float ratio)
        {
            _currentRatio = Mathf.Clamp01(ratio);
            if (_fillRenderer == null) return;

            float innerW = Mathf.Max(0.2f, _barInnerSize.x);
            float innerH = Mathf.Max(0.04f, _barInnerSize.y);

            if (_bgRenderer != null)
            {
                _bgRenderer.transform.localPosition = Vector3.zero;
                _bgRenderer.transform.localScale = new Vector3(innerW + _borderPadding, innerH + _borderPadding, 1f);
            }

            if (_trackRenderer != null)
            {
                _trackRenderer.transform.localPosition = Vector3.zero;
                _trackRenderer.transform.localScale = new Vector3(innerW, innerH, 1f);
            }

            float fillW = innerW * _currentRatio;
            float leftAlignedX = -innerW * 0.5f + fillW * 0.5f;
            _fillRenderer.transform.localPosition = new Vector3(leftAlignedX, 0f, 0f);
            _fillRenderer.transform.localScale = new Vector3(fillW, innerH, 1f);

            Color barColor = _currentRatio >= 0.5f
                ? Color.Lerp(_midHpColor, _highHpColor, (_currentRatio - 0.5f) * 2f)
                : Color.Lerp(_lowHpColor, _midHpColor, _currentRatio * 2f);
            _fillRenderer.color = barColor;
        }

        private void EnsureBarVisualsBuilt()
        {
            if (_isBarBuilt && _barRoot != null && _fillRenderer != null)
                return;

            Sprite unitSpr = GetOrCreateUnitSprite();
            Material unlitMat = GetOrCreateUnlitMaterial();

            ResolveOwnerSorting(out int sortingLayerId, out int baseOrder);

            if (_barRoot == null)
            {
                Transform existing = transform.Find("WorldHpBarRoot");
                if (existing != null)
                {
                    _barRoot = existing;
                }
                else
                {
                    GameObject rootObj = new GameObject("WorldHpBarRoot");
                    rootObj.transform.SetParent(transform, false);
                    _barRoot = rootObj.transform;
                }
            }

            _bgRenderer = EnsureChildRenderer(
                _barRoot, "HpBg", unitSpr, unlitMat,
                new Color(0.07f, 0.06f, 0.05f, 0.90f), sortingLayerId, baseOrder);

            _trackRenderer = EnsureChildRenderer(
                _barRoot, "HpTrack", unitSpr, unlitMat,
                new Color(0.22f, 0.18f, 0.18f, 0.88f), sortingLayerId, baseOrder + 1);

            _fillRenderer = EnsureChildRenderer(
                _barRoot, "HpFill", unitSpr, unlitMat,
                _highHpColor, sortingLayerId, baseOrder + 2);

            _isBarBuilt = true;
        }

        private void ResolveOwnerSorting(out int sortingLayerId, out int baseOrder)
        {
            SpriteRenderer ownerSr = null;
            if (!TryGetComponent(out ownerSr))
                ownerSr = GetComponentInChildren<SpriteRenderer>();

            if (ownerSr != null && (_barRoot == null || !ownerSr.transform.IsChildOf(_barRoot)))
            {
                sortingLayerId = ownerSr.sortingLayerID;
                baseOrder = ownerSr.sortingOrder + 30;
                return;
            }

            int entitiesId = SortingLayer.NameToID("Entities");
            sortingLayerId = SortingLayer.IsValid(entitiesId) ? entitiesId : 0;
            baseOrder = 45;
        }

        private static SpriteRenderer EnsureChildRenderer(
            Transform parent,
            string childName,
            Sprite sprite,
            Material material,
            Color color,
            int sortingLayerId,
            int sortingOrder)
        {
            Transform child = parent.Find(childName);
            GameObject go;
            if (child != null)
            {
                go = child.gameObject;
            }
            else
            {
                go = new GameObject(childName);
                go.transform.SetParent(parent, false);
            }

            if (!go.TryGetComponent(out SpriteRenderer sr))
                sr = go.AddComponent<SpriteRenderer>();

            if (sr.sprite == null)
                sr.sprite = sprite;

            if (material != null)
                sr.sharedMaterial = material;

            sr.color = color;
            sr.sortingLayerID = sortingLayerId;
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        private static Sprite GetOrCreateUnitSprite()
        {
            if (_sharedUnitSprite != null) return _sharedUnitSprite;

            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                name = "Runtime_WorldHpUnit",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color32 white = new Color32(255, 255, 255, 255);
            Color32[] pixels = { white, white, white, white, white, white, white, white, white, white, white, white, white, white, white, white };
            tex.SetPixels32(pixels);
            tex.Apply();

            _sharedUnitSprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
            return _sharedUnitSprite;
        }

        private static Material GetOrCreateUnlitMaterial()
        {
            if (_sharedUnlitMaterial != null) return _sharedUnlitMaterial;

            Shader unlitShader = Shader.Find("Sprites/Default");
            if (unlitShader != null)
                _sharedUnlitMaterial = new Material(unlitShader) { name = "Mat_WorldHpBar_Unlit" };

            return _sharedUnlitMaterial;
        }
    }
}

