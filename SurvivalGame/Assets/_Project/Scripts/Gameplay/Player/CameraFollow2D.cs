using UnityEngine;
using SurvivalGame.Core;

namespace SurvivalGame.Gameplay.Player
{
    public class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private float _smoothTime = 0.12f;
        [SerializeField] private Vector3 _offset = new Vector3(0f, 0f, -10f);

        private Vector3 _velocity;
        private float _shakeTimer;
        private float _shakeDuration = 0.14f;
        private float _shakeMagnitude;

        public Transform Target => _target;

        private void OnEnable()
        {
            GameEvents.OnPlayerDamaged += HandlePlayerDamaged;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerDamaged -= HandlePlayerDamaged;
        }

        public void SetTarget(Transform newTarget)
        {
            _target = newTarget;
        }

        private void HandlePlayerDamaged(float damageAmount, Vector3 sourcePos, bool isCombatHit)
        {
            if (!isCombatHit || damageAmount <= 0f) return;
            _shakeDuration = 0.14f;
            _shakeTimer = _shakeDuration;
            _shakeMagnitude = Mathf.Clamp(0.06f + damageAmount * 0.0035f, 0.07f, 0.16f);
        }

        private void LateUpdate()
        {
            if (_target == null) return;
            Vector3 desiredPos = _target.position + _offset;
            Vector3 basePos = Vector3.SmoothDamp(transform.position, desiredPos, ref _velocity, _smoothTime);

            if (_shakeTimer > 0f)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - Time.deltaTime);
                float damper = Mathf.Clamp01(_shakeTimer / Mathf.Max(0.01f, _shakeDuration));
                Vector2 jitter = Random.insideUnitCircle * (_shakeMagnitude * damper);
                basePos.x += jitter.x;
                basePos.y += jitter.y;
            }

            transform.position = basePos;
        }
    }
}