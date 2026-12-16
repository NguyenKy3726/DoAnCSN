using UnityEngine;

namespace SurvivalGame.Gameplay.Player
{
    public class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private float _smoothTime = 0.12f;
        [SerializeField] private Vector3 _offset = new Vector3(0f, 0f, -10f);

        private Vector3 _velocity;

        public Transform Target => _target;

        public void SetTarget(Transform newTarget)
        {
            _target = newTarget;
        }

        private void LateUpdate()
        {
            if (_target == null) return;
            Vector3 desiredPos = _target.position + _offset;
            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _velocity, _smoothTime);
        }
    }
}