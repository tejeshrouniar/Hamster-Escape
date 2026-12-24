using UnityEngine;

namespace HamsterEscape
{
    /// <summary>
    /// Lightweight 2D side-scroller follow camera (no Cinemachine dependency).
    /// Smoothly tracks the hamster with look-ahead, clamped to the level bounds and a fixed height.
    /// </summary>
    public class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float followSmoothTime = 0.18f;
        [SerializeField] private float lookAhead = 1.0f;
        [SerializeField] private float fixedY = 3.15f;
        [SerializeField] private float minX = -1.5f;
        [SerializeField] private float maxX = 65.6f;

        private Camera _camera;
        private PlayerController _player;
        private Vector3 _velocity;

        public float FixedY => fixedY;

        public void Configure(Transform followTarget, Camera cam, float levelMinX, float levelMaxX, float cameraY = 3.15f)
        {
            target = followTarget;
            _camera = cam;
            minX = levelMinX;
            maxX = levelMaxX;
            fixedY = cameraY;
            _player = followTarget != null ? followTarget.GetComponent<PlayerController>() : null;
        }

        private void Awake()
        {
            if (_camera == null) _camera = GetComponent<Camera>();
            if (_player == null && target != null) _player = target.GetComponent<PlayerController>();
        }

        private void Start()
        {
            SnapToTarget();
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            transform.position = new Vector3(ClampCenterX(DesiredX()), fixedY, transform.position.z);
            _velocity = Vector3.zero;
        }

        private float DesiredX()
        {
            float facing = _player != null ? _player.Facing : 1;
            return target.position.x + facing * lookAhead;
        }

        private float ClampCenterX(float desiredX)
        {
            if (_camera == null) return desiredX;
            float halfWidth = _camera.orthographicSize * _camera.aspect;
            float minCenter = minX + halfWidth;
            float maxCenter = maxX - halfWidth;
            if (minCenter > maxCenter) return (minCenter + maxCenter) * 0.5f;
            return Mathf.Clamp(desiredX, minCenter, maxCenter);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            float desired = ClampCenterX(DesiredX());
            float x = Mathf.SmoothDamp(transform.position.x, desired, ref _velocity.x, followSmoothTime);
            transform.position = new Vector3(x, fixedY, transform.position.z);
        }
    }
}
