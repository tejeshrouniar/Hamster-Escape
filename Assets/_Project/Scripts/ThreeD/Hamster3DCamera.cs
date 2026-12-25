using UnityEngine;
using UnityEngine.InputSystem;

namespace HamsterEscape.ThreeD
{
    /// <summary>
    /// Claustrophobic low over-the-shoulder 3D third-person horror camera.
    /// Supports mouse orbit, anti-clip wall collision, and impact screen shake (from the giant hand!).
    /// </summary>
    public sealed class Hamster3DCamera : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private float _distance = 2.65f;
        [SerializeField] private float _height = 0.72f;
        [SerializeField] private float _lookAtHeight = 0.28f;
        [SerializeField] private float _mouseSensitivity = 0.16f;
        [SerializeField] private float _minPitch = -18f;
        [SerializeField] private float _maxPitch = 42f;
        [SerializeField] private float _smoothFollow = 14f;

        private float _yaw;
        private float _pitch = 16f;
        private float _shakeTimer;
        private float _shakeIntensity;
        private bool _cursorLocked;

        public void Configure(Transform target, float initialYaw = 0f)
        {
            _target = target;
            _yaw = initialYaw;
        }

        public void AddShake(float intensity, float duration)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        private void Start()
        {
            if (_target != null)
            {
                _yaw = _target.eulerAngles.y;
            }

            SetCursorLock(true);
        }

        private void OnDisable()
        {
            SetCursorLock(false);
        }

        private void SetCursorLock(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void LateUpdate()
        {
            if (_target == null || Time.timeScale <= 0f)
            {
                return;
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                SetCursorLock(false);
            }
            else if (!_cursorLocked && Mouse.current != null &&
                     (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame))
            {
                SetCursorLock(true);
            }

            // Force lock when active in Editor so GameManager's Confined mode never swallows mouse delta.
            bool lookActive = _cursorLocked || (Mouse.current != null && Mouse.current.rightButton.isPressed);
            if (lookActive && Mouse.current != null)
            {
                if (_cursorLocked && Cursor.lockState != CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }

                Vector2 delta = Mouse.current.delta.ReadValue();
                _yaw += delta.x * _mouseSensitivity;
                _pitch = Mathf.Clamp(_pitch - delta.y * _mouseSensitivity, _minPitch, _maxPitch);
            }

            Vector3 pivot = _target.position + Vector3.up * _lookAtHeight;
            Quaternion orbitRot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 desiredOffset = orbitRot * new Vector3(0f, _height * 0.35f, -_distance);
            Vector3 desiredPos = pivot + desiredOffset;

            // Keep camera from clipping inside cardboard walls!
            Vector3 dir = desiredPos - pivot;
            float dist = dir.magnitude;
            if (dist > 0.05f && Physics.SphereCast(pivot, 0.14f, dir.normalized, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform != _target && !hit.transform.IsChildOf(_target))
                {
                    desiredPos = pivot + dir.normalized * Mathf.Max(0.45f, hit.distance - 0.1f);
                }
            }

            transform.position = Vector3.Lerp(transform.position, desiredPos, Mathf.Clamp01(_smoothFollow * Time.deltaTime));

            Vector3 shakeOffset = Vector3.zero;
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                shakeOffset = Random.insideUnitSphere * _shakeIntensity * Mathf.Clamp01(_shakeTimer * 4f);
                if (_shakeTimer <= 0f) _shakeIntensity = 0f;
            }

            transform.position += shakeOffset;
            transform.LookAt(pivot + Vector3.up * 0.05f);
        }
    }
}
