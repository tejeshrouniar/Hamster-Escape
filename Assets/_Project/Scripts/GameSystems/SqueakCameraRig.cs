using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using EnhancedTouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using InputTouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Single unified 3D camera rig for Squeak Out.
    /// Owns BOTH gameplay orbit follow AND cutscene shots with anti-clip wall raycasts
    /// so the camera can NEVER detach from Nugget or get stuck behind a wall!
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class SqueakCameraRig : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private float _distance = 2.65f;
        [SerializeField] private float _lookAtHeight = 0.36f;
        [SerializeField] private float _pitch = 16f;
        [SerializeField] private float _yaw;
        [SerializeField] private float _minPitch = -8f;
        [SerializeField] private float _maxPitch = 44f;
        [SerializeField] private float _sensitivity = 0.16f;
        [SerializeField] private float _touchSensitivityMultiplier = 1f;
        [SerializeField] private float _touchLookZoneMinX = 0.42f;
        [SerializeField] private float _followSharpness = 18f;
        [SerializeField] private float _collisionRadius = 0.18f;

        private bool _inCutscene;
        private Vector3 _cutscenePos;
        private Vector3 _cutsceneLookAt;
        private float _cutsceneBlend = 1f;
        private bool _cutsceneAntiClip = true;
        private float _shakeTime;
        private float _shakePower;
        private bool _cursorLocked;
        private int _lookFingerId = -1;
        private Vector2 _lastLookScreenPos;
        private readonly RaycastHit[] _hitBuffer = new RaycastHit[16];

        public Transform Target => _target;
        public bool InCutscene => _inCutscene;
        public bool IsTouchLooking => _lookFingerId != -1;
        public float Yaw => _yaw;
        public float Pitch => _pitch;
        public float Sensitivity
        {
            get => _sensitivity;
            set => SetSensitivity(value);
        }

        public void Configure(Transform target, float initialYaw = 0f, float distance = 2.65f)
        {
            _target = target;
            _yaw = initialYaw;
            _distance = distance;
            SnapBehindTarget();
        }

        public void SetCutsceneShot(Vector3 worldPos, Vector3 lookAtWorld, float blend = 0.25f, bool preventWallClip = true)
        {
            _inCutscene = true;
            _lookFingerId = -1;
            _cutscenePos = worldPos;
            _cutsceneLookAt = lookAtWorld;
            _cutsceneBlend = Mathf.Clamp01(blend);
            _cutsceneAntiClip = preventWallClip;
        }

        public void ExitCutscene()
        {
            _inCutscene = false;
            SnapBehindTarget();
        }

        public void AddShake(float power, float duration)
        {
            _shakePower = Mathf.Max(_shakePower, power);
            _shakeTime = Mathf.Max(_shakeTime, duration);
        }

        public void SetSensitivity(float sens)
        {
            _sensitivity = Mathf.Clamp(sens, 0.05f, 0.6f);
        }

        public void SetCursorLocked(bool locked)
        {
            LockCursor(locked);
        }

        public void SnapBehindTarget()
        {
            if (_target == null) return;
            Vector3 pivot = _target.position + Vector3.up * _lookAtHeight;
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 desired = pivot + rot * new Vector3(0f, 0f, -_distance);
            transform.position = ClampAgainstWalls(pivot, desired, 0.72f);
            transform.LookAt(pivot);
        }

        private void OnEnable()
        {
            Core.MobilePerformanceBootstrap.EnsureEnhancedTouchEnabled();
        }

        private void Start()
        {
            if (_target != null && _yaw == 0f) _yaw = _target.eulerAngles.y;
            if (!_inCutscene) SnapBehindTarget();
            LockCursor(!Application.isMobilePlatform);
        }

        private void OnDisable()
        {
            _lookFingerId = -1;
            LockCursor(false);
        }

        private void LockCursor(bool locked)
        {
            if (Application.isMobilePlatform)
            {
                _cursorLocked = false;
                return;
            }

            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void ProcessTouchLook()
        {
            if (!EnhancedTouchSupport.enabled)
            {
                if (Application.isMobilePlatform || Touchscreen.current != null)
                {
                    EnhancedTouchSupport.Enable();
                }

                return;
            }

            var touches = EnhancedTouch.activeTouches;
            int count = touches.Count;
            if (count == 0)
            {
                _lookFingerId = -1;
                return;
            }

            float minLookX = Screen.width * _touchLookZoneMinX;
            bool trackedStillActive = false;

            for (int i = 0; i < count; i++)
            {
                EnhancedTouch touch = touches[i];
                int touchId = touch.touchId;
                InputTouchPhase phase = touch.phase;

                if (_lookFingerId == -1)
                {
                    if (phase == InputTouchPhase.Began && touch.screenPosition.x >= minLookX)
                    {
                        bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touchId);
                        if (!overUi)
                        {
                            _lookFingerId = touchId;
                            _lastLookScreenPos = touch.screenPosition;
                            trackedStillActive = true;
                        }
                    }

                    continue;
                }

                if (touchId != _lookFingerId)
                {
                    continue;
                }

                trackedStillActive = true;
                if (phase == InputTouchPhase.Ended || phase == InputTouchPhase.Canceled)
                {
                    _lookFingerId = -1;
                    break;
                }

                Vector2 pos = touch.screenPosition;
                Vector2 delta = pos - _lastLookScreenPos;
                _lastLookScreenPos = pos;

                float dx = Mathf.Clamp(delta.x, -250f, 250f);
                float dy = Mathf.Clamp(delta.y, -250f, 250f);
                float scale = _sensitivity * _touchSensitivityMultiplier * (1920f / Mathf.Max(320f, Screen.width));
                _yaw += dx * scale;
                _pitch = Mathf.Clamp(_pitch - dy * scale, _minPitch, _maxPitch);
                break;
            }

            if (!trackedStillActive)
            {
                _lookFingerId = -1;
            }
        }

        private Vector3 ClampAgainstWalls(Vector3 origin, Vector3 desired, float minDist)
        {
            Vector3 delta = desired - origin;
            float dist = delta.magnitude;
            if (dist < 0.08f) return desired;

            Vector3 dir = delta / dist;
            int count = Physics.SphereCastNonAlloc(origin, _collisionRadius, dir, _hitBuffer, dist, ~0, QueryTriggerInteraction.Ignore);
            float nearest = dist;
            for (int i = 0; i < count; i++)
            {
                Transform ht = _hitBuffer[i].transform;
                if (ht == null) continue;
                if (_target != null && (ht == _target || ht.IsChildOf(_target))) continue;
                if (_hitBuffer[i].distance < nearest) nearest = _hitBuffer[i].distance;
            }

            float clamped = Mathf.Clamp(nearest - 0.14f, minDist, dist);
            return origin + dir * clamped;
        }

        private void LateUpdate()
        {
            if (Time.timeScale <= 0f)
            {
                _lookFingerId = -1;
                return;
            }

            Vector3 shake = Vector3.zero;
            if (_shakeTime > 0f)
            {
                _shakeTime -= Time.unscaledDeltaTime;
                shake = Random.insideUnitSphere * _shakePower * Mathf.Clamp01(_shakeTime * 4f);
                if (_shakeTime <= 0f) _shakePower = 0f;
            }

            if (_inCutscene)
            {
                _lookFingerId = -1;
                Vector3 goalPos = _cutsceneAntiClip
                    ? ClampAgainstWalls(_cutsceneLookAt, _cutscenePos, 0.55f)
                    : _cutscenePos;
                float t = _cutsceneBlend >= 0.99f ? 1f : (1f - Mathf.Exp(-(_cutsceneBlend * 18f) * Time.unscaledDeltaTime));
                transform.position = Vector3.Lerp(transform.position, goalPos, t) + shake;
                Vector3 lookDir = _cutsceneLookAt - transform.position;
                if (lookDir.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir), t);
                }

                return;
            }

            if (_target == null)
            {
                _lookFingerId = -1;
                return;
            }

            ProcessTouchLook();

            if (!Application.isMobilePlatform)
            {
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    LockCursor(false);
                }
                else if (!_cursorLocked && _lookFingerId == -1 && Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
                {
                    LockCursor(true);
                }

                if (_cursorLocked && _lookFingerId == -1 && Mouse.current != null)
                {
                    Vector2 delta = Mouse.current.delta.ReadValue();
                    _yaw += delta.x * _sensitivity;
                    _pitch = Mathf.Clamp(_pitch - delta.y * _sensitivity, _minPitch, _maxPitch);
                }
            }

            Vector3 pivot = _target.position + Vector3.up * _lookAtHeight;
            Quaternion orbit = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 desired = ClampAgainstWalls(pivot, pivot + orbit * new Vector3(0f, 0f, -_distance), 0.72f);

            float followT = 1f - Mathf.Exp(-_followSharpness * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, followT) + shake;
            if ((transform.position - pivot).magnitude > _distance + 0.85f)
            {
                transform.position = desired + shake;
            }

            transform.LookAt(pivot);
        }
    }
}
