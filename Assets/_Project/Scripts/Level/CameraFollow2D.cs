using HamsterEscape.Data;
using HamsterEscape.Player;
using UnityEngine;

namespace HamsterEscape.Level
{
    /// <summary>
    /// Cozy 3D overhead "human watching pet hamster from above" camera.
    /// Physics lives on the X/Y plane; camera sits above (-Z) and slightly south (-Y),
    /// tilted gently forward (-30° X) so you see Kittu's back, ears, and full 3D cardboard walls.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private PlayerController _player;
        [SerializeField] private CameraConfig _config;
        [SerializeField] private bool _usePerspective25D = true;
        [SerializeField] private float _fieldOfView = 38f;
        [SerializeField] private float _pitchDegrees = -30f;
        [SerializeField] private float _verticalOffset = -3.6f;
        [SerializeField] private float _cameraZ = -6.2f;
        [SerializeField] private bool _useBounds;
        [SerializeField] private Rect _worldBounds = new Rect(0f, 0f, 11f, 5.5f);

        private Camera _camera;
        private Vector2 _lookAhead;
        private Vector2 _lookVel;
        private float _velX;
        private float _velY;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            ApplyProjection();
        }

        public void SetTarget(Transform target, PlayerController player, CameraConfig config = null)
        {
            _target = target;
            _player = player;
            if (config != null)
            {
                _config = config;
                _usePerspective25D = config.UsePerspective25D;
                _fieldOfView = config.FieldOfView;
                _pitchDegrees = config.LookPitchDegrees;
                _verticalOffset = config.CameraYOffset;
                _cameraZ = config.CameraZ;
            }

            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
            }

            ApplyProjection();
        }

        public void SetBounds(Rect worldBounds)
        {
            _useBounds = true;
            _worldBounds = worldBounds;
        }

        public void SnapToTarget()
        {
            if (_target == null)
            {
                return;
            }

            Vector3 pos = new Vector3(_target.position.x, _target.position.y + _verticalOffset, _cameraZ);
            transform.position = pos;
            transform.rotation = Quaternion.Euler(_usePerspective25D ? _pitchDegrees : 0f, 0f, 0f);
        }

        private void ApplyProjection()
        {
            if (_camera == null)
            {
                return;
            }

            if (_usePerspective25D)
            {
                _camera.orthographic = false;
                _camera.fieldOfView = _fieldOfView;
                transform.rotation = Quaternion.Euler(_pitchDegrees, 0f, 0f);
            }
            else
            {
                _camera.orthographic = true;
                _camera.orthographicSize = _config != null ? _config.OrthographicSize : 3.2f;
                transform.rotation = Quaternion.identity;
            }
        }

        private void LateUpdate()
        {
            if (_target == null)
            {
                return;
            }

            float lookDist = _config != null ? _config.LookAheadDistance : 0.65f;
            float lookSmooth = _config != null ? _config.LookAheadSmoothTime : 0.22f;
            float smoothX = _config != null ? _config.HorizontalSmoothTime : 0.14f;
            float smoothY = _config != null ? _config.VerticalSmoothTime : 0.14f;

            Vector2 desiredLook = _player != null ? _player.MoveInput * lookDist : Vector2.zero;
            _lookAhead = Vector2.SmoothDamp(_lookAhead, desiredLook, ref _lookVel, lookSmooth);

            Vector3 targetPos = _target.position;
            if (_useBounds)
            {
                targetPos.x = Mathf.Clamp(targetPos.x, _worldBounds.xMin + 1.5f, _worldBounds.xMax - 1.5f);
                targetPos.y = Mathf.Clamp(targetPos.y, _worldBounds.yMin + 1.0f, _worldBounds.yMax - 1.0f);
            }

            float nextX = Mathf.SmoothDamp(transform.position.x, targetPos.x + _lookAhead.x, ref _velX, smoothX);
            float nextY = Mathf.SmoothDamp(transform.position.y, targetPos.y + _verticalOffset + _lookAhead.y, ref _velY, smoothY);

            transform.position = new Vector3(nextX, nextY, _cameraZ);
            transform.rotation = Quaternion.Euler(_usePerspective25D ? _pitchDegrees : 0f, 0f, 0f);
        }
    }
}
