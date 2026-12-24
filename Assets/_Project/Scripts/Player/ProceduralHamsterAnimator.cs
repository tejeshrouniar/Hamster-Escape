using UnityEngine;

namespace HamsterEscape.Player
{
    /// <summary>
    /// Procedural fallback animation backend for Kittu.
    /// In top-down mode, Kittu rotates smoothly on Z to face their scurry direction,
    /// waddles left/right while moving, nibbles forward while chewing, and hops toward the camera (-Z).
    /// </summary>
    public sealed class ProceduralHamsterAnimator : MonoBehaviour
    {
        [SerializeField] private PlayerController _controller;
        [SerializeField] private Transform _visualRoot;
        [SerializeField] private float _baseYawOffset;
        [SerializeField] private float _runWaddleSpeed = 16f;
        [SerializeField] private float _runWaddleAngle = 8f;
        [SerializeField] private float _runBobHeight = 0.03f;
        [SerializeField] private float _chewBobSpeed = 26f;
        [SerializeField] private float _turnSpeed = 16f;

        private Vector3 _baseLocalPos;
        private Vector3 _baseLocalScale = Vector3.one;
        private float _currentYaw;
        private float _currentAngleZ;
        private float _phase;
        private bool _isChewing;
        private Vector2 _chewDirection = Vector2.right;
        private bool _hasChewDirection;

        private void Awake()
        {
            if (_controller == null)
            {
                TryGetComponent(out _controller);
            }

            if (_visualRoot == null && _controller != null)
            {
                _visualRoot = _controller.VisualRoot;
            }

            if (_visualRoot != null)
            {
                _baseLocalPos = _visualRoot.localPosition;
                _baseLocalScale = _visualRoot.localScale;
                _currentYaw = _baseYawOffset;
            }
        }

        public void SetTarget(PlayerController controller, Transform visualRoot, float baseYawOffset = 0f)
        {
            _controller = controller;
            _visualRoot = visualRoot;
            _baseYawOffset = baseYawOffset;
            if (_visualRoot != null)
            {
                _baseLocalPos = _visualRoot.localPosition;
                _baseLocalScale = _visualRoot.localScale;
                _currentYaw = _baseYawOffset;
            }
        }

        public void SetChewing(bool isChewing)
        {
            _isChewing = isChewing;
            if (!isChewing)
            {
                _hasChewDirection = false;
            }
        }

        public void SetChewing(bool isChewing, Vector2 towardTarget)
        {
            _isChewing = isChewing;
            if (isChewing && towardTarget.sqrMagnitude > 0.001f)
            {
                _chewDirection = towardTarget.normalized;
                _hasChewDirection = true;
            }
            else if (!isChewing)
            {
                _hasChewDirection = false;
            }
        }

        private void LateUpdate()
        {
            if (_controller == null || _visualRoot == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            Vector3 localPos = _baseLocalPos;
            Vector3 localScale = _baseLocalScale;

            if (_controller.IsTopDown)
            {
                Vector2 dir = _isChewing && _hasChewDirection ? _chewDirection : _controller.FacingDirection;
                float targetAngleZ = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                _currentAngleZ = Mathf.LerpAngle(_currentAngleZ, targetAngleZ, Mathf.Clamp01((_isChewing ? 28f : _turnSpeed) * dt));

                float speed = _controller.Velocity.magnitude;
                bool moving = speed > 0.2f && !_isChewing;
                float waddle = 0f;

                if (_isChewing)
                {
                    // Press Kittu's mouth right onto the cardboard wall with quick nibble chomps.
                    _phase += _chewBobSpeed * dt;
                    float nibble = Mathf.Sin(_phase) * 0.5f + 0.5f;
                    float lunge = 0.14f + nibble * 0.045f;
                    localPos.x = _baseLocalPos.x + dir.x * lunge;
                    localPos.y = _baseLocalPos.y + dir.y * lunge;
                    localScale.x = _baseLocalScale.x * (1f + nibble * 0.12f);
                    localScale.y = _baseLocalScale.y * (1f - nibble * 0.08f);
                }
                else if (moving)
                {
                    _phase += _runWaddleSpeed * dt;
                    waddle = Mathf.Sin(_phase) * _runWaddleAngle;
                    localPos.z = _baseLocalPos.z - Mathf.Abs(Mathf.Sin(_phase)) * _runBobHeight;
                }
                else
                {
                    _phase += 2.4f * dt;
                    float breath = Mathf.Sin(_phase) * 0.025f;
                    localScale.x = _baseLocalScale.x * (1f + breath);
                    localScale.y = _baseLocalScale.y * (1f + breath);
                }

                // Add cute hop bounce along -Z (toward overhead camera).
                localPos.z += _controller.HopOffsetZ;

                _visualRoot.localPosition = localPos;
                _visualRoot.localScale = localScale;
                _visualRoot.localRotation = Quaternion.Euler(0f, 0f, _currentAngleZ + waddle);
                return;
            }

            // Side-view fallback.
            float speedX = Mathf.Abs(_controller.Velocity.x);
            bool sideMoving = _controller.IsGrounded && speedX > 0.25f && !_isChewing;

            float targetYaw = _controller.Facing >= 0 ? _baseYawOffset : _baseYawOffset + 180f;
            _currentYaw = Mathf.LerpAngle(_currentYaw, targetYaw, Mathf.Clamp01(_turnSpeed * dt));

            float roll = 0f;
            if (_isChewing)
            {
                _phase += _chewBobSpeed * dt;
                float nibble = Mathf.Sin(_phase) * 0.5f + 0.5f;
                localScale.x = _baseLocalScale.x * (1f + nibble * 0.12f);
                localScale.y = _baseLocalScale.y * (1f - nibble * 0.08f);
                localPos.x = _baseLocalPos.x + _controller.Facing * nibble * 0.04f;
            }
            else if (sideMoving)
            {
                _phase += _runWaddleSpeed * dt;
                roll = Mathf.Sin(_phase) * _runWaddleAngle;
                localPos.y = _baseLocalPos.y + Mathf.Abs(Mathf.Sin(_phase)) * _runBobHeight;
            }

            _visualRoot.localPosition = localPos;
            _visualRoot.localScale = localScale;
            _visualRoot.localRotation = Quaternion.Euler(0f, _currentYaw, roll);
        }
    }
}
