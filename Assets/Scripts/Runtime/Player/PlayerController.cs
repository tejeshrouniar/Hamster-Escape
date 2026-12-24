using UnityEngine;

namespace HamsterEscape
{
    /// <summary>
    /// Side-scrolling hamster controller: manual horizontal acceleration + variable-height jump,
    /// coyote time, jump buffering, ground check, interaction lookup, fall-out check.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private InputReader input;
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private BoxCollider2D bodyCollider;
        [SerializeField] private PlayerVisuals visuals;
        [SerializeField] private LayerMask groundMask;

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 6.2f;
        [SerializeField] private float groundAcceleration = 85f;
        [SerializeField] private float airAcceleration = 48f;
        [SerializeField] private float groundDeceleration = 95f;
        [SerializeField] private float airDeceleration = 22f;
        [SerializeField] private float jumpVelocity = 14f;
        [SerializeField] private float gravityScale = 3.3f;
        [SerializeField] private float fallGravityMultiplier = 1.25f;
        [SerializeField] private float jumpCutMultiplier = 0.5f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.13f;
        [SerializeField] private float groundCheckDistance = 0.09f;

        [Header("Interaction & Bounds")]
        [SerializeField] private float interactionRadius = 1.25f;
        [SerializeField] private Vector2 interactionOffset = new Vector2(0f, 0.45f);
        [SerializeField] private float fallLimitY = -4f;

        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private bool _isJumping;
        private bool _canCutJump;
        private bool _isGrounded;
        private bool _hasLeftGround;
        private float _airTime;
        private float _lastAirVelocityY;
        private int _facing = 1;
        private bool _frozen;
        private string _prompt = "";
        private Vector3 _initialPosition;

        public bool IsGrounded => _isGrounded;
        public Vector2 Velocity => body != null ? body.linearVelocity : Vector2.zero;
        public int Facing => _facing;
        public bool IsFrozen => _frozen;
        public Vector3 InitialPosition => _initialPosition;
        public string CurrentPrompt => _prompt;
        public float MoveSpeed => moveSpeed;
        public float JumpVelocity => jumpVelocity;

        private void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (bodyCollider == null) bodyCollider = GetComponent<BoxCollider2D>();
            if (visuals == null) visuals = GetComponentInChildren<PlayerVisuals>();
            if (input == null) input = FindFirstObjectByType<InputReader>();
            if (groundMask.value == 0)
            {
                int layer = LayerMask.NameToLayer("Ground");
                if (layer >= 0) groundMask = 1 << layer;
            }
            _initialPosition = transform.position;
            _facing = 1;
        }

        /// <summary>Editor/builder configuration.</summary>
        public void Configure(InputReader reader, Rigidbody2D rb, BoxCollider2D collider, PlayerVisuals playerVisuals, LayerMask groundLayers)
        {
            input = reader;
            body = rb;
            bodyCollider = collider;
            visuals = playerVisuals;
            groundMask = groundLayers;
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying || _frozen)
            {
                SetPrompt("");
                _jumpBufferTimer = 0f;
                return;
            }

            if (input == null) return;

            if (input.JumpPressedThisFrame)
                _jumpBufferTimer = jumpBufferTime;

            if (input.InteractPressedThisFrame)
                TryInteract();

            UpdatePrompt();

            if (transform.position.y < fallLimitY)
                gm.PlayerFell();
        }

        private void FixedUpdate()
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying || _frozen || body == null || !body.simulated)
                return;
            if (Time.timeScale <= 0f)
                return;

            float dt = Time.fixedDeltaTime;
            bool wasGrounded = _isGrounded;
            _isGrounded = CheckGrounded();

            if (_isGrounded)
            {
                _coyoteTimer = coyoteTime;
                if (!wasGrounded && _hasLeftGround && _airTime > 0.06f)
                {
                    visuals?.NotifyLand(_lastAirVelocityY);
                    AudioManager.Play(SfxId.Land, Mathf.Clamp01(0.5f + Mathf.Abs(_lastAirVelocityY) * 0.03f));
                }
                _airTime = 0f;
                _hasLeftGround = false;
            }
            else
            {
                _coyoteTimer -= dt;
                _airTime += dt;
                _hasLeftGround = true;
                if (body.linearVelocity.y < -0.1f)
                    _lastAirVelocityY = body.linearVelocity.y;
            }

            float axis = input != null ? input.MoveInput.x : 0f;
            if (Mathf.Abs(axis) < 0.12f) axis = 0f;
            if (Mathf.Abs(axis) > 0f) _facing = axis > 0f ? 1 : -1;

            float targetSpeed = axis * moveSpeed;
            float accel = _isGrounded
                ? (Mathf.Abs(axis) > 0f ? groundAcceleration : groundDeceleration)
                : (Mathf.Abs(axis) > 0f ? airAcceleration : airDeceleration);

            Vector2 velocity = body.linearVelocity;
            velocity.x = Mathf.MoveTowards(velocity.x, targetSpeed, accel * dt);

            if (_jumpBufferTimer > 0f)
                _jumpBufferTimer -= dt;

            // Jump when buffered and either grounded or within coyote time.
            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                velocity.y = jumpVelocity;
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                _isJumping = true;
                _canCutJump = true;
                _isGrounded = false;
                _hasLeftGround = true;
                _airTime = 0f;
                visuals?.NotifyJump();
                AudioManager.Play(SfxId.Jump, 0.75f);
            }
            else if (_isJumping && _canCutJump && velocity.y > 0f && (input == null || !input.JumpHeld))
            {
                velocity.y *= jumpCutMultiplier;
                _canCutJump = false;
            }

            if (velocity.y <= 0f)
                _isJumping = false;

            body.gravityScale = velocity.y < 0f ? gravityScale * fallGravityMultiplier : gravityScale;
            body.linearVelocity = velocity;

            if (visuals != null)
                visuals.SetFacing(_facing);
        }

        private bool CheckGrounded()
        {
            if (bodyCollider == null || !bodyCollider.enabled) return false;
            Bounds bounds = bodyCollider.bounds;
            Vector2 origin = new Vector2(bounds.center.x, bounds.min.y + 0.03f);
            Vector2 size = new Vector2(Mathf.Max(0.05f, bounds.size.x * 0.82f), 0.05f);
            RaycastHit2D hit = Physics2D.BoxCast(origin, size, 0f, Vector2.down, groundCheckDistance, groundMask);
            return hit.collider != null && hit.collider != bodyCollider && hit.normal.y > 0.45f;
        }

        // ---- Interaction --------------------------------------------------------------

        private IInteractable FindNearestInteractable(PlayerController player)
        {
            Vector2 center = (Vector2)transform.position + interactionOffset;
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, interactionRadius);
            IInteractable best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i];
                if (col == null || col == bodyCollider) continue;
                var interactable = col.GetComponentInParent<IInteractable>();
                if (interactable == null) continue;
                if (!interactable.CanInteract(player)) continue;
                float distance = ((Vector2)interactable.InteractionPoint - center).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = interactable;
                }
            }
            return best;
        }

        private void UpdatePrompt()
        {
            var interactable = FindNearestInteractable(this);
            SetPrompt(interactable != null ? interactable.GetPrompt(this) : "");
        }

        private void SetPrompt(string prompt)
        {
            if (prompt == null) prompt = "";
            if (_prompt == prompt) return;
            _prompt = prompt;
            if (GameManager.Instance != null)
                GameManager.Instance.SetInteractionPrompt(prompt);
        }

        private void TryInteract()
        {
            var interactable = FindNearestInteractable(this);
            if (interactable != null)
                interactable.Interact(this);
        }

        /// <summary>Called by GameManager while pausing/respawning/completing so stale prompts vanish.</summary>
        public void ClearPrompt()
        {
            _prompt = "";
        }

        // ---- GameManager hooks --------------------------------------------------------

        public void SetFrozen(bool frozen)
        {
            _frozen = frozen;
            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;
            _isJumping = false;
            _canCutJump = false;
            SetPrompt("");
            if (body == null) return;

            if (frozen)
            {
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
                body.simulated = false;
            }
            else
            {
                body.simulated = true;
                body.gravityScale = gravityScale;
            }
        }

        /// <summary>Teleports the hamster to a checkpoint and restores normal physics.</summary>
        public void RespawnAt(Vector3 position)
        {
            if (body == null) return;
            body.simulated = false;
            transform.position = position;
            body.position = position;
            _frozen = false;
            _isGrounded = false;
            _hasLeftGround = false;
            _airTime = 0f;
            _lastAirVelocityY = 0f;
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            _isJumping = false;
            _canCutJump = false;
            _prompt = "";
            _facing = 1;

            body.simulated = true;
            body.gravityScale = gravityScale;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            visuals?.NotifyRespawn();
            visuals?.SetFacing(_facing);
        }
    }
}
