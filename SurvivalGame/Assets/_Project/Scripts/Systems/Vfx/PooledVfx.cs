using UnityEngine;
using SurvivalGame.Core;

namespace SurvivalGame.Systems.Vfx
{
    /// <summary>
    /// Quản lý vòng đời 1 hiệu ứng ParticleSystem lấy từ ObjectPoolManager.
    /// Tự reset hạt khi Spawn và tự gọi Despawn khi chạy xong.
    /// </summary>
    public class PooledVfx : MonoBehaviour
    {
        private ParticleSystem[] _particles;
        private Vector3 _baseScale;
        private string _poolKey;
        private float _despawnTimer;
        private bool _isPlaying;

        private void Awake()
        {
            _particles = GetComponentsInChildren<ParticleSystem>(true);
            _baseScale = transform.localScale;
        }

        public void Play(string poolKey, float scaleMultiplier, float fallbackLifetime)
        {
            _poolKey = poolKey;
            float clampedScale = Mathf.Max(0.1f, scaleMultiplier);
            transform.localScale = _baseScale * clampedScale;

            float maxDuration = fallbackLifetime;

            if (_particles != null && _particles.Length > 0)
            {
                float computedMax = 0f;
                for (int i = 0; i < _particles.Length; i++)
                {
                    ParticleSystem ps = _particles[i];
                    if (ps == null) continue;

                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.Play(true);

                    var main = ps.main;
                    float total = main.duration + main.startLifetime.constantMax;
                    if (total > computedMax) computedMax = total;
                }

                if (computedMax > 0.05f)
                    maxDuration = Mathf.Max(computedMax, fallbackLifetime * 0.5f);
            }

            _despawnTimer = Mathf.Max(0.15f, maxDuration + 0.05f);
            _isPlaying = true;
        }

        private void Update()
        {
            if (!_isPlaying) return;

            _despawnTimer -= UnityEngine.Time.deltaTime;
            if (_despawnTimer <= 0f)
            {
                ReturnToPool();
            }
        }

        private void ReturnToPool()
        {
            _isPlaying = false;
            transform.localScale = _baseScale;

            if (_particles != null)
            {
                for (int i = 0; i < _particles.Length; i++)
                {
                    if (_particles[i] != null)
                        _particles[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            if (ObjectPoolManager.Instance != null && !string.IsNullOrEmpty(_poolKey))
            {
                ObjectPoolManager.Instance.Despawn(_poolKey, gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}