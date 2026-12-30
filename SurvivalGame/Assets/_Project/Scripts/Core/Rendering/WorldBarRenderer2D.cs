using UnityEngine;

namespace SurvivalGame.Core
{
    /// <summary>
    /// Bộ dựng & cập nhật thanh tiến trình ngang 3 lớp (Viền - Nền - Ruột căn trái) trong World-Space (0 GC, không phụ thuộc UI).
    /// Dùng chung cho Thanh máu thực thể (WorldHealthBar2D) và Thanh tiến trình giữ chuột đặt công trình.
    /// </summary>
    public static class WorldBarRenderer2D
    {
        private static Sprite _sharedUnitSprite;
        private static Material _sharedUnlitMaterial;

        public static void EnsureBarHierarchy(
            Transform owner,
            string rootName,
            string bgName,
            string trackName,
            string fillName,
            Color bgColor,
            Color trackColor,
            Color initialFillColor,
            int sortingLayerId,
            int baseSortingOrder,
            ref Transform barRoot,
            ref SpriteRenderer bgRenderer,
            ref SpriteRenderer trackRenderer,
            ref SpriteRenderer fillRenderer)
        {
            Sprite unitSpr = GetOrCreateUnitSprite();
            Material unlitMat = GetOrCreateUnlitMaterial();

            if (barRoot == null)
            {
                Transform existing = owner.Find(rootName);
                if (existing != null)
                {
                    barRoot = existing;
                }
                else
                {
                    GameObject rootObj = new GameObject(rootName);
                    rootObj.transform.SetParent(owner, false);
                    barRoot = rootObj.transform;
                }
            }

            bgRenderer = EnsureChildRenderer(barRoot, bgName, unitSpr, unlitMat, bgColor, sortingLayerId, baseSortingOrder);
            trackRenderer = EnsureChildRenderer(barRoot, trackName, unitSpr, unlitMat, trackColor, sortingLayerId, baseSortingOrder + 1);
            fillRenderer = EnsureChildRenderer(barRoot, fillName, unitSpr, unlitMat, initialFillColor, sortingLayerId, baseSortingOrder + 2);
        }

        public static void ApplyFillLayout(
            SpriteRenderer bgRenderer,
            SpriteRenderer trackRenderer,
            SpriteRenderer fillRenderer,
            Vector2 innerSize,
            float borderPadding,
            float normalizedRatio,
            Color fillColor)
        {
            if (fillRenderer == null) return;

            float clamped = Mathf.Clamp01(normalizedRatio);
            float innerW = Mathf.Max(0.2f, innerSize.x);
            float innerH = Mathf.Max(0.04f, innerSize.y);

            if (bgRenderer != null)
            {
                bgRenderer.transform.localPosition = Vector3.zero;
                bgRenderer.transform.localScale = new Vector3(innerW + borderPadding, innerH + borderPadding, 1f);
            }

            if (trackRenderer != null)
            {
                trackRenderer.transform.localPosition = Vector3.zero;
                trackRenderer.transform.localScale = new Vector3(innerW, innerH, 1f);
            }

            float fillW = innerW * clamped;
            float leftAlignedX = -innerW * 0.5f + fillW * 0.5f;
            fillRenderer.transform.localPosition = new Vector3(leftAlignedX, 0f, 0f);
            fillRenderer.transform.localScale = new Vector3(fillW, innerH, 1f);
            fillRenderer.color = fillColor;
        }

        public static void SyncUprightWorldPose(Transform owner, Transform barRoot, Vector3 worldOffset)
        {
            if (owner == null || barRoot == null) return;

            barRoot.position = owner.position + worldOffset;
            barRoot.rotation = Quaternion.identity;

            Vector3 parentLossy = owner.lossyScale;
            float invX = Mathf.Abs(parentLossy.x) > 0.001f ? (1f / parentLossy.x) : 1f;
            float invY = Mathf.Abs(parentLossy.y) > 0.001f ? (1f / parentLossy.y) : 1f;
            barRoot.localScale = new Vector3(invX, invY, 1f);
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
            GameObject go = child != null ? child.gameObject : new GameObject(childName);
            if (child == null)
                go.transform.SetParent(parent, false);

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
                name = "Runtime_WorldBarUnit",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color32 white = new Color32(255, 255, 255, 255);
            Color32[] pixels =
            {
                white, white, white, white,
                white, white, white, white,
                white, white, white, white,
                white, white, white, white
            };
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
                _sharedUnlitMaterial = new Material(unlitShader) { name = "Mat_WorldBar2D_Unlit" };

            return _sharedUnlitMaterial;
        }
    }
}

