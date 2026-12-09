using UnityEngine;
using SurvivalGame.Core;

namespace SurvivalGame.Gameplay.Towers
{
    /// <summary>
    /// Strategy Pattern + Object Pooling tập trung (Cannon Tower):
    /// Gọi ObjectPoolManager.Instance.Spawn để lấy đạn CannonProjectile và phóng vòng cung tới mục tiêu.
    /// </summary>
    public class ArcAoEStrategy : MonoBehaviour, ITowerAttackStrategy
    {
        [Header("Cấu hình Đạn Pháo & Pool")]
        [SerializeField] private CannonProjectile _projectilePrefab; // Kéo Prefab CannonBall vào đây
        [SerializeField] private string _poolKey = "CannonBall";     // Khóa định danh trong ObjectPoolManager
        [SerializeField] private float _flightDuration = 0.55f;      // Thời gian đạn bay trên không (giây)
        [SerializeField] private float _arcHeight = 1.4f;            // Độ cao đỉnh vòng cung parabol

        private BaseTower _ownerTower;

        private void Awake()
        {
            _ownerTower = GetComponent<BaseTower>();
        }

        public void ExecuteAttack(Transform origin, Transform target, float damage, float rangeOrRadius)
        {
            if (target == null) return;

            if (_projectilePrefab == null)
            {
                Debug.LogWarning($"[ArcAoEStrategy] {name} chưa gán Projectile Prefab!");
                return;
            }

            LayerMask enemyMask = _ownerTower != null ? _ownerTower.EnemyLayerMask : ~0;
            string key = string.IsNullOrEmpty(_poolKey) ? _projectilePrefab.name : _poolKey;

            // Lấy đạn từ ObjectPoolManager dùng chung toàn Scene (tự sinh mới nếu bể đang rỗng)
            GameObject projObj = ObjectPoolManager.Instance != null
                ? ObjectPoolManager.Instance.Spawn(key, _projectilePrefab.gameObject, origin.position, Quaternion.identity)
                : Instantiate(_projectilePrefab.gameObject, origin.position, Quaternion.identity);

            CannonProjectile projectile = projObj.GetComponent<CannonProjectile>();
            if (projectile != null)
            {
                projectile.Launch(
                    key,
                    origin.position,
                    target.position,
                    damage,
                    rangeOrRadius,
                    enemyMask,
                    _flightDuration,
                    _arcHeight);
            }
        }
    }
}