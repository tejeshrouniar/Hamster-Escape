using System;
using HamsterEscape.Core;
using HamsterEscape.Data;
using UnityEngine;

namespace HamsterEscape.Player
{
    /// <summary>
    /// Side-view 2D locomotion controller for Kittu (PRD 6.3, Architecture 8.1).
    /// Velocity-driven with coyote time, jump buffer, variable jump cut, and zero-GC FixedUpdate.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private PlayerConfig _config;
        [SerializeField] private LayerMask _groundMask;
        [SerializeField] private Transform _visualRoot;
        [SerializeField] private bool _topDownMode = true;

        private Rigidbody2D _body;
        private BoxCollider2D _collider;
        private IGameInput _input;

        private readonly RaycastHit2D[] _groundHits = new RaycastHit2D[4];
        private ContactFilter2D _groundFilter;

        private Vector2 _moveInput;
        private Vector2 _facingDirection = Vector2.right;
        private bool _jumpHeld;
        private bool _jumpPressedQueued;
        private bool _jumpCutRequested;

        private bool _isGrounded;
        private bool _isRooted;
        private bool _isMounted;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _hopVisualTimer;
        private int _facing = 1; // 1 = right, -1 = left

        public bool IsTopDown => _topDownMode;
        public bool IsGrounded => _topDownMode || _isGrounded;
        public bool IsRooted => _isRooted;
        public bool IsMounted => _isMounted;
        public int Facing => _facing;
        public Vector2 FacingDirection => _facingDirection;
        public float HopOffsetZ => _hopVisualTimer > 0f ? -Mathf.Sin((_hopVisualTimer / 0.28f) * Mathf.PI) * 0.22f : 0f;
        public Vector2 MoveInput => _moveInput;
        public Vector2 Velocity => _body != null ? _body.linearVelocity : Vector2.zero;
        public PlayerConfig Config => _config;
        public Transform VisualRoot => _visualRoot;

        public event Action Jumped;
        public event Action Landed;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _collider = GetComponent<BoxCollider2D>();

            _body.gravityScale = 0f;
            _body.freezeRotation = true;
            _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _body.interpolation = RigidbodyInterpolation2D.Interpolate;

            if (_groundMask.value == 0)
            {
                _groundMask = LayerMask.GetMask("Ground", "Cardboard", "Pushable");
            }

            _groundFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = _groundMask,
                useTriggers = false
            };

            if (_config != null)
            {
                _collider.size = _config.ColliderSize;
            }
        }

        private void Start()
        {
            if (_input == null && GameManager.Instance != null)
            {
                _input = GameManager.Instance.Input;
            }

            if (_input == null)
            {
                Debug.LogWarning("[PlayerController] No IGameInput bound — Kittu cannot receive input.", this);
            }

            if (_config == null)
            {
                Debug.LogWarning("[PlayerController] No PlayerConfig assigned — Kittu movement is disabled.", this);
            }
        }

        public void SetInput(IGameInput input)
        {
            _input = input;
        }

        public void SetTopDownMode(bool topDown)
        {
            _topDownMode = topDown;
        }

        public void SetConfig(PlayerConfig config)
        {
            _config = config;
            if (_collider != null && _config != null)
            {
                _collider.size = _config.ColliderSize;
            }
        }

        public void SetRooted(bool rooted)
        {
            _isRooted = rooted;
            if (rooted && _body != null)
            {
                Vector2 v = _body.linearVelocity;
                v.x = 0f;
                _body.linearVelocity = v;
            }
        }

        public void SetMounted(bool mounted)
        {
            _isMounted = mounted;
            if (mounted && _body != null)
            {
                _body.linearVelocity = Vector2.zero;
            }
        }

        public void ResetMotion()
        {
            _jumpPressedQueued = false;
            _jumpCutRequested = false;
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            _isRooted = false;
            _isMounted = false;

            if (_body != null)
            {
                _body.linearVelocity = Vector2.zero;
            }
        }

        private void Update()
        {
            if (_input == null)
            {
                if (GameManager.Instance != null)
                {
                    _input = GameManager.Instance.Input;
                }

                if (_input == null)
                {
                    return;
                }
            }

            _moveInput = _input.Move;
            bool wasJumpHeld = _jumpHeld;
            _jumpHeld = _input.JumpHeld;

            if (_input.JumpPressed)
            {
                _jumpPressedQueued = true;
            }

            if (wasJumpHeld && !_jumpHeld)
            {
                _jumpCutRequested = true;
            }

            if (!_isRooted && !_isMounted)
            {
                if (_moveInput.sqrMagnitude > 0.04f)
                {
                    _facingDirection = _moveInput.normalized;
                }

                if (_moveInput.x > 0.1f)
                {
                    _facing = 1;
                }
                else if (_moveInput.x < -0.1f)
                {
                    _facing = -1;
                }
            }

            if (_hopVisualTimer > 0f)
            {
                _hopVisualTimer = Mathf.Max(0f, _hopVisualTimer - Time.deltaTime);
            }
            else if (_topDownMode && _input.JumpPressed && !_isMounted)
            {
                // Cute decorative hamster hop in top-down mode (no gravity fall).
                _hopVisualTimer = 0.28f;
                Jumped?.Invoke();
            }
        }

        private void FixedUpdate()
        {
            if (_config == null || _isMounted)
            {
                return;
            }

            float dt = Time.fixedDeltaTime;

            if (_topDownMode)
            {
                _isGrounded = true;
                Vector2 targetVel = _isRooted
                    ? Vector2.zero
                    : Vector2.ClampMagnitude(_moveInput, 1f) * _config.RunSpeed;
                float accel = targetVel.sqrMagnitude > 0.01f ? _config.GroundAcceleration : _config.GroundDeceleration;
                _body.linearVelocity = Vector2.MoveTowards(_body.linearVelocity, targetVel, accel * dt);

                Vector3 tdPos = transform.position;
                if (Mathf.Abs(tdPos.z) > 0.0001f)
                {
                    tdPos.z = 0f;
                    transform.position = tdPos;
                }

                return;
            }
            bool wasGrounded = _isGrounded;
            _isGrounded = CheckGrounded();

            if (_isGrounded)
            {
                _coyoteTimer = _config.CoyoteTime;
                if (!wasGrounded)
                {
                    Landed?.Invoke();
                }
            }
            else
            {
                _coyoteTimer = Mathf.Max(0f, _coyoteTimer - dt);
            }

            if (_jumpPressedQueued)
            {
                _jumpBufferTimer = _config.JumpBufferTime;
                _jumpPressedQueued = false;
            }
            else
            {
                _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - dt);
            }

            Vector2 velocity = _body.linearVelocity;

            // Horizontal velocity.
            if (_isRooted)
            {
                velocity.x = 0f;
            }
            else
            {
                float targetX = Mathf.Abs(_moveInput.x) > 0.08f ? Mathf.Sign(_moveInput.x) * _config.RunSpeed : 0f;
                float accel;
                if (!_isGrounded)
                {
                    accel = _config.AirAcceleration;
                }
                else
                {
                    accel = Mathf.Abs(targetX) > 0.01f ? _config.GroundAcceleration : _config.GroundDeceleration;
                }

                velocity.x = Mathf.MoveTowards(velocity.x, targetX, accel * dt);
            }

            // Jump execution (coyote + buffer).
            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                velocity.y = _config.JumpVelocity;
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                _isGrounded = false;
                _isRooted = false;
                Jumped?.Invoke();
            }

            // Variable jump cut.
            if (_jumpCutRequested)
            {
                _jumpCutRequested = false;
                if (velocity.y > 0f)
                {
                    velocity.y *= _config.JumpCutMultiplier;
                }
            }

            // Custom gravity.
            float gravityScale = velocity.y < 0f ? _config.FallGravityMultiplier : 1f;
            velocity.y -= _config.Gravity * gravityScale * dt;

            if (velocity.y < -_config.MaxFallSpeed)
            {
                velocity.y = -_config.MaxFallSpeed;
            }

            // Snap slight downward stickiness when grounded so slopes/seams stay solid.
            if (_isGrounded && velocity.y < -0.5f)
            {
                velocity.y = -0.5f;
            }

            _body.linearVelocity = velocity;

            // Lock Z to 0.
            Vector3 pos = transform.position;
            if (Mathf.Abs(pos.z) > 0.0001f)
            {
                pos.z = 0f;
                transform.position = pos;
            }
        }

        private bool CheckGrounded()
        {
            if (_body.linearVelocity.y > 1.5f)
            {
                return false;
            }

            int hitCount = _collider.Cast(Vector2.down, _groundFilter, _groundHits, 0.06f);
            for (int i = 0; i < hitCount; i++)
            {
                if (_groundHits[i].normal.y > 0.55f)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
