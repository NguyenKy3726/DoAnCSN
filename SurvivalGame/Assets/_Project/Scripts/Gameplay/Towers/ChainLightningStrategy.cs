using System.Collections.Generic;
using UnityEngine;
using SurvivalGame.Core;

namespace SurvivalGame.Gameplay.Towers
{
    /// <summary>
    /// Strategy Pattern (Tesla Tower):
    /// Phóng tia sét từ đầu nòng trúng mục tiêu chính, sau đó giật lan sang các kẻ địch gần nhất
    /// trong bán kính aoeRadius (tối đa maxChainTargets mục tiêu, đọc 100% từ BuildingDataSO).
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class ChainLightningStrategy : MonoBehaviour, ITowerAttackStrategy
    {
        [Header("Hiệu ứng hiển thị Tia Sét (LineRenderer)")]
        [SerializeField] private LineRenderer _lineRenderer;
        [SerializeField] private float _boltDuration = 0.15f;     // Thời gian tia sét sáng lên rồi tắt
        [SerializeField] private int _segmentsPerJump = 4;        // Số khúc gãy trên mỗi đoạn sét
        [SerializeField] private float _jaggedOffset = 0.18f;     // Độ zíc-zắc của tia sét

        private BaseTower _ownerTower;
        private float _boltTimer;

        private void Awake()
        {
            _ownerTower = GetComponent<BaseTower>();

            if (_lineRenderer == null)
                _lineRenderer = GetComponent<LineRenderer>();

            SetupLineRenderer();
        }

        private void SetupLineRenderer()
        {
            if (_lineRenderer == null) return;

            _lineRenderer.useWorldSpace = true;
            _lineRenderer.enabled = false;

            // Tự cấp Material mặc định tránh lỗi tia sét bị hồng tím trong URP 2D
            if (_lineRenderer.sharedMaterial == null)
            {
                Shader spriteShader = Shader.Find("Sprites/Default");
                if (spriteShader != null)
                    _lineRenderer.material = new Material(spriteShader);
            }
        }

        private void Update()
        {
            // Tự tắt tia sét sau khi chớp đủ thời gian
            if (_boltTimer > 0f)
            {
                _boltTimer -= Time.deltaTime;
                if (_boltTimer <= 0f && _lineRenderer != null)
                {
                    _lineRenderer.enabled = false;
                }
            }
        }

        public void ExecuteAttack(Transform origin, Transform target, float damage, float rangeOrRadius)
        {
            if (target == null) return;

            int maxTargets = _ownerTower != null ? Mathf.Max(1, _ownerTower.MaxChainTargets) : 2;
            LayerMask enemyMask = _ownerTower != null ? _ownerTower.EnemyLayerMask : ~0;

            HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
            List<Vector3> chainPoints = new List<Vector3> { origin.position };

            // 1. Gây sát thương lên mục tiêu chính đầu tiên
            Vector3 currentPos = target.position;
            IDamageable firstTarget = FindDamageable(target);
            if (firstTarget != null && firstTarget.CurrentHP > 0f)
            {
                hitTargets.Add(firstTarget);
                chainPoints.Add(currentPos);
                firstTarget.TakeDamage(new DamageInfo { Amount = damage, IsPlayerAttack = false });
            }

            // 2. Giật lan sang các mục tiêu tiếp theo trong bán kính rangeOrRadius (= aoeRadius trong SO)
            for (int i = 1; i < maxTargets; i++)
            {
                if (rangeOrRadius <= 0f) break;

                Transform nextTransform = FindNextChainTarget(currentPos, rangeOrRadius, enemyMask, hitTargets, out IDamageable nextDamageable);
                if (nextTransform == null || nextDamageable == null) break;

                currentPos = nextTransform.position;
                hitTargets.Add(nextDamageable);
                chainPoints.Add(currentPos);

                nextDamageable.TakeDamage(new DamageInfo { Amount = damage, IsPlayerAttack = false });
            }

            // 3. Vẽ đường tia sét zíc-zắc nối qua tất cả mục tiêu vừa bị giật
            RenderLightningBolt(chainPoints);
        }

        /// <summary>
        /// Tìm kẻ địch gần nhất chưa bị giật trong bán kính lan.
        /// </summary>
        private Transform FindNextChainTarget(
            Vector3 fromPos,
            float chainRadius,
            LayerMask enemyMask,
            HashSet<IDamageable> alreadyHit,
            out IDamageable bestDamageable)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(fromPos, chainRadius, enemyMask);

            Transform bestTransform = null;
            bestDamageable = null;
            float shortestSqrDist = float.MaxValue;

            foreach (Collider2D col in hits)
            {
                IDamageable dmg = FindDamageable(col.transform);
                if (dmg == null || dmg.CurrentHP <= 0f || alreadyHit.Contains(dmg)) continue;

                float sqrDist = (col.transform.position - fromPos).sqrMagnitude;
                if (sqrDist < shortestSqrDist)
                {
                    shortestSqrDist = sqrDist;
                    bestTransform = col.transform;
                    bestDamageable = dmg;
                }
            }

            return bestTransform;
        }

        private IDamageable FindDamageable(Transform t)
        {
            return t.GetComponent<IDamageable>()
                ?? t.GetComponentInParent<IDamageable>()
                ?? t.GetComponentInChildren<IDamageable>();
        }

        /// <summary>
        /// Tạo các điểm gấp khúc ngẫu nhiên dọc theo đường nối để tia sét trông sống động trong Game View.
        /// </summary>
        private void RenderLightningBolt(List<Vector3> anchorPoints)
        {
            if (_lineRenderer == null || anchorPoints.Count < 2) return;

            List<Vector3> visualPoints = new List<Vector3>();

            for (int i = 0; i < anchorPoints.Count - 1; i++)
            {
                Vector3 start = anchorPoints[i];
                Vector3 end = anchorPoints[i + 1];
                Vector3 dir = (end - start).normalized;
                Vector3 perpendicular = new Vector3(-dir.y, dir.x, 0f);

                visualPoints.Add(start);

                for (int seg = 1; seg < _segmentsPerJump; seg++)
                {
                    float t = (float)seg / _segmentsPerJump;
                    Vector3 basePoint = Vector3.Lerp(start, end, t);
                    float jitter = Random.Range(-_jaggedOffset, _jaggedOffset);
                    visualPoints.Add(basePoint + perpendicular * jitter);
                }
            }

            visualPoints.Add(anchorPoints[anchorPoints.Count - 1]);

            _lineRenderer.positionCount = visualPoints.Count;
            _lineRenderer.SetPositions(visualPoints.ToArray());
            _lineRenderer.enabled = true;
            _boltTimer = _boltDuration;
        }
    }
}