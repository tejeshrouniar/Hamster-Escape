using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Clean, tactile 3D controller for Pip/Kittu with snappy acceleration/deceleration,
    /// coyote time, jump buffering, squash-and-stretch, turn banking, speed-matched waddle,
    /// smooth knockback velocity decay, particle/audio hooks, and safe mobile haptics.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class SqueakPlayer : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float _walkSpeed = 3.2f;
        [SerializeField] private float _sneakSpeed = 1.6f;
        [SerializeField] private float _sprintSpeed = 4.9f;
        [SerializeField] private float _groundAccel = 26f;
        [SerializeField] private float _groundDecel = 22f;
        [SerializeField] private float _airAccel = 11f;
        [SerializeField] private float _airDecel = 4.5f;
        [SerializeField] private float _turnSpeed = 14f;
        [SerializeField] private float _jumpHeight = 1.2f;
        [SerializeField] private float _gravity = 20f;
        [SerializeField] private float _fallGravityMultiplier = 1.22f;
        [SerializeField] private float _coyoteTime = 0.12f;
        [SerializeField] private float _jumpBufferTime = 0.14f;
        [SerializeField] private float _groundKnockbackDrag = 7.5f;
        [SerializeField] private float _airKnockbackDrag = 2.8f;

        [Header("Chewing & Accessibility")]
        [SerializeField] private float _chewReach = 1.35f;
        [SerializeField] private float _chewRadius = 0.40f;
        [SerializeField] private GameObject _chewUiRoot;
        [SerializeField] private Image _chewFill;
        [SerializeField] private Text _chewPromptText;

        [Header("VFX & Foley (Optional)")]
        [SerializeField] private ParticleSystem _footstepDust;
        [SerializeField] private ParticleSystem _landDust;
        [SerializeField] private ParticleSystem _chewCrumbs;
        [SerializeField] private AudioSource _footSource;
        [SerializeField] private AudioClip _stepClip;
        [SerializeField] private AudioClip _jumpClip;
        [SerializeField] private AudioClip _landClip;

        [Header("References")]
        [SerializeField] private SqueakCameraRig _cameraRig;
        [SerializeField] private Transform _visualRoot;

        private CharacterController _cc;
        private Vector3 _checkpointPos;
        private Vector3 _horizVelocity;
        private Vector3 _knockbackVel;
        private float _verticalVel;
        private float _lastAirVelY;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private bool _wasGrounded = true;
        private float _animPhase;
        private float _lastStepSign = 1f;
        private float _stepAudioCooldown;
        private float _crumbVfxCooldown;
        private float _squashAmount;
        private float _squashVel;
        private float _bankAngle;
        private float _sneakBlend;
        private bool _controlsLocked;
        private bool _isSneaking;
        private bool _isChewing;
        private Vector3 _baseVisPos;
        private Vector3 _baseVisScale = Vector3.one;
        private Quaternion _baseVisRot = Quaternion.identity;
        private CardboardChewSystem _hoveredWall;
        private Puzzles.ChewableProp _hoveredProp;
        private CardboardChewSystem _lastPromptWall;
        private Puzzles.ChewableProp _lastPromptProp;
        private bool _lastPromptChewing;
        private bool _lastPromptTouch;
        private string _activePrompt = string.Empty;

        private Vector2 _touchMove;
        private bool _touchJump;
        private bool _touchJumpQueued;
        private bool _touchChew;
        private bool _touchSneak;
        private bool _touchSprint;
        private bool _touchPromptsActive;

        public bool IsLocked => _controlsLocked;
        public bool IsSneaking => _isSneaking;
        public bool IsChewing => _isChewing;
        public bool IsGrounded => _cc != null && _cc.isGrounded;
        public float HorizontalSpeed => _horizVelocity.magnitude;
        public Transform VisualRoot => _visualRoot;

        public Vector2 TouchMove => _touchMove;
        public bool TouchJumpHeld => _touchJump;
        public bool TouchChewHeld => _touchChew;
        public bool TouchSneakHeld => _touchSneak;
        public bool TouchSprintHeld => _touchSprint;
        public bool HasChewTarget => _hoveredWall != null || _hoveredProp != null;
        public string ActivePrompt => _activePrompt;

        public void Configure(SqueakCameraRig camRig, Transform visualRoot, GameObject chewUiRoot = null, Image chewFill = null, Text chewPromptText = null)
        {
            _cameraRig = camRig;
            _visualRoot = visualRoot;
            _chewUiRoot = chewUiRoot;
            _chewFill = chewFill;
            _chewPromptText = chewPromptText;
            CacheVisualBase();
        }

        public void ConfigureVfx(
            ParticleSystem footstepDust = null,
            ParticleSystem landDust = null,
            ParticleSystem chewCrumbs = null,
            AudioSource footSource = null,
            AudioClip stepClip = null,
            AudioClip jumpClip = null,
            AudioClip landClip = null)
        {
            _footstepDust = footstepDust;
            _landDust = landDust;
            _chewCrumbs = chewCrumbs;
            _footSource = footSource;
            _stepClip = stepClip;
            _jumpClip = jumpClip;
            _landClip = landClip;
        }

        public void TriggerHaptic(bool strong = false)
        {
            Core.MobilePerformanceBootstrap.TriggerHaptic(strong);
        }

        public void ApplyKnockback(Vector3 impulse)
        {
            if (_controlsLocked) return;
            _isChewing = false;
            Vector3 horiz = new Vector3(impulse.x, 0f, impulse.z);
            _knockbackVel += horiz;
            float maxMag = 16f;
            if (_knockbackVel.sqrMagnitude > maxMag * maxMag)
            {
                _knockbackVel = _knockbackVel.normalized * maxMag;
            }

            if (impulse.y > 0f)
            {
                _verticalVel = Mathf.Max(_verticalVel, impulse.y);
                _coyoteTimer = 0f;
                _wasGrounded = false;
            }

            _squashAmount = Mathf.Max(_squashAmount, 0.28f);
            EmitBurst(_footstepDust, 6);
            TriggerHaptic(false);
        }

        public void TriggerLandImpact(float intensity = 0.85f)
        {
            float clamped = Mathf.Clamp01(intensity);
            _squashAmount = -Mathf.Lerp(0.11f, 0.22f, clamped);
            _squashVel = 0f;
            EmitBurst(_landDust, Mathf.RoundToInt(Mathf.Lerp(5f, 14f, clamped)));
            PlayFoley(_landClip, Mathf.Lerp(0.32f, 0.72f, clamped), Random.Range(0.92f, 1.06f));
            if (clamped >= 0.45f)
            {
                TriggerHaptic(false);
            }
        }

        public void SetLocked(bool locked)
        {
            _controlsLocked = locked;
            if (locked)
            {
                _isChewing = false;
                _touchJumpQueued = false;
                _jumpBufferTimer = 0f;
                _horizVelocity = Vector3.zero;
                _knockbackVel = Vector3.zero;
                ClearHover();
            }
        }

        public void SetCheckpoint(Vector3 worldPos) => _checkpointPos = worldPos;

        public void SetTouchPromptsActive(bool active)
        {
            _touchPromptsActive = active;
        }

        public void SetTouchInput(Vector2 move, bool jump, bool chew, bool sneak, bool sprint = false)
        {
            if (jump && !_touchJump)
            {
                _touchJumpQueued = true;
            }

            _touchMove = move;
            _touchJump = jump;
            _touchChew = chew;
            _touchSneak = sneak;
            _touchSprint = sprint;
        }

        public void Respawn()
        {
            if (_cc != null) _cc.enabled = false;
            transform.position = _checkpointPos;
            _horizVelocity = Vector3.zero;
            _knockbackVel = Vector3.zero;
            _verticalVel = 0f;
            _lastAirVelY = 0f;
            _coyoteTimer = _coyoteTime;
            _jumpBufferTimer = 0f;
            _wasGrounded = true;
            _squashAmount = 0f;
            _squashVel = 0f;
            _bankAngle = 0f;
            _sneakBlend = 0f;
            _controlsLocked = false;
            _isChewing = false;
            _touchJumpQueued = false;
            ClearHover();
            if (_cc != null) _cc.enabled = true;
            _cameraRig?.SnapBehindTarget();
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _checkpointPos = transform.position;
            CacheVisualBase();
        }

        private void CacheVisualBase()
        {
            if (_visualRoot == null) return;
            _baseVisPos = _visualRoot.localPosition;
            _baseVisScale = _visualRoot.localScale;
            _baseVisRot = _visualRoot.localRotation;
        }

        private void EmitBurst(ParticleSystem ps, int count)
        {
            if (ps != null && count > 0)
            {
                ps.Emit(count);
            }
        }

        private void PlayFoley(AudioClip clip, float volume, float pitch = 1f)
        {
            if (_footSource == null || clip == null) return;
            _footSource.pitch = pitch;
            _footSource.PlayOneShot(clip, volume);
        }

        private void ClearHover()
        {
            if (_hoveredWall != null) { _hoveredWall.SetTargeted(false); _hoveredWall = null; }
            if (_hoveredProp != null) { _hoveredProp.SetTargeted(false); _hoveredProp = null; }
            _lastPromptWall = null;
            _lastPromptProp = null;
            _lastPromptChewing = false;
            _activePrompt = string.Empty;
            if (_chewPromptText != null && _chewPromptText.text.Length != 0)
            {
                _chewPromptText.text = string.Empty;
            }

            if (_chewUiRoot != null && _chewUiRoot.activeSelf)
            {
                _chewUiRoot.SetActive(false);
            }
        }

        private void RefreshHoverPrompt(bool chew, bool useTouch)
        {
            if (_hoveredWall == _lastPromptWall
                && _hoveredProp == _lastPromptProp
                && chew == _lastPromptChewing
                && useTouch == _lastPromptTouch)
            {
                return;
            }

            _lastPromptWall = _hoveredWall;
            _lastPromptProp = _hoveredProp;
            _lastPromptChewing = chew;
            _lastPromptTouch = useTouch;

            if (_hoveredWall != null)
            {
                _activePrompt = chew
                    ? "CHEWING..."
                    : (useTouch ? "HOLD CHEW" : "HOLD [J / E] TO CHEW");
            }
            else if (_hoveredProp != null)
            {
                if (_hoveredProp.IsReinforced)
                {
                    _activePrompt = useTouch ? "TOO TOUGH! (REINFORCED)" : "TOO TOUGH! (REINFORCED / TAPED)";
                }
                else if (chew)
                {
                    _activePrompt = "CHEWING...";
                }
                else
                {
                    _activePrompt = useTouch
                        ? $"HOLD CHEW: {_hoveredProp.Label}"
                        : $"HOLD [J / E]: {_hoveredProp.Label}";
                }
            }
            else
            {
                _activePrompt = string.Empty;
            }

            if (_chewPromptText != null)
            {
                _chewPromptText.text = _activePrompt;
            }
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (_controlsLocked || hit.moveDirection.y < -0.3f) return;
            if (hit.collider.TryGetComponent(out SqueakPushable pushable))
            {
                pushable.TryPush(hit.moveDirection, Time.deltaTime);
            }
            else if (hit.collider.TryGetComponent(out Puzzles.PushableProp propPush))
            {
                propPush.TryPush(hit.moveDirection, Time.deltaTime);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (Time.timeScale <= 0f || _controlsLocked)
            {
                _touchJumpQueued = false;
                _isChewing = false;
                ClearHover();
                AnimateVisual(0f, false, 0f, dt);
                return;
            }

            if (_stepAudioCooldown > 0f) _stepAudioCooldown -= dt;
            if (_crumbVfxCooldown > 0f) _crumbVfxCooldown -= dt;

            bool useTouchPrompts = _touchPromptsActive || Application.isMobilePlatform;
            Vector2 move = _touchMove;
            bool jumpPressed = _touchJumpQueued;
            bool chew = _touchChew;
            bool sneak = _touchSneak;
            bool sprint = _touchSprint;
            _touchJumpQueued = false;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (move.sqrMagnitude < 0.01f)
                {
                    if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                    if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                    if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                    if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
                }

                if (!jumpPressed && kb.spaceKey.wasPressedThisFrame) jumpPressed = true;
                if (!chew && (kb.jKey.isPressed || kb.eKey.isPressed)) chew = true;
                if (!sneak && (kb.cKey.isPressed || kb.leftCtrlKey.isPressed)) sneak = true;
                sprint = _touchSprint || kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            }

            if (!chew && !useTouchPrompts && Mouse.current != null && Mouse.current.leftButton.isPressed)
            {
                if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                {
                    chew = true;
                }
            }

            _isSneaking = sneak;
            if (jumpPressed)
            {
                _jumpBufferTimer = _jumpBufferTime;
            }
            else if (_jumpBufferTimer > 0f)
            {
                _jumpBufferTimer -= dt;
            }

            bool groundedBefore = _cc.isGrounded;
            if (groundedBefore)
            {
                _coyoteTimer = _coyoteTime;
            }
            else if (_coyoteTimer > 0f)
            {
                _coyoteTimer -= dt;
            }

            // Scan forward for ANY chewable cardboard door OR modular ChewableProp & highlight via SetTargeted().
            CardboardChewSystem found = null;
            Puzzles.ChewableProp foundProp = null;
            Vector3 bitePoint = transform.position + transform.forward * 0.6f;
            Vector3 origin = transform.position + Vector3.up * 0.30f;
            if (Physics.SphereCast(origin, _chewRadius, transform.forward, out RaycastHit hit, _chewReach, ~0, QueryTriggerInteraction.Ignore))
            {
                CardboardChewSystem w = hit.collider.GetComponentInParent<CardboardChewSystem>();
                if (w != null && !w.IsChewedOpen && w.IsChewable)
                {
                    found = w;
                    bitePoint = hit.point;
                }
                else
                {
                    Puzzles.ChewableProp cp = hit.collider.GetComponentInParent<Puzzles.ChewableProp>();
                    if (cp != null && !cp.IsChewedOpen)
                    {
                        foundProp = cp;
                        bitePoint = hit.point;
                    }
                }
            }

            if (_hoveredWall != found)
            {
                if (_hoveredWall != null) _hoveredWall.SetTargeted(false);
                _hoveredWall = found;
                if (_hoveredWall != null) _hoveredWall.SetTargeted(true);
            }

            if (_hoveredProp != foundProp)
            {
                if (_hoveredProp != null) _hoveredProp.SetTargeted(false);
                _hoveredProp = foundProp;
                if (_hoveredProp != null) _hoveredProp.SetTargeted(true);
            }

            _isChewing = false;
            if (_hoveredWall != null)
            {
                if (_chewUiRoot != null && !_chewUiRoot.activeSelf) _chewUiRoot.SetActive(true);
                if (_chewFill != null) _chewFill.fillAmount = _hoveredWall.Progress;
                RefreshHoverPrompt(chew, useTouchPrompts);

                if (chew && groundedBefore)
                {
                    _isChewing = true;
                    EmitChewCrumbs(bitePoint, 4);
                    bool decoyTriggered = _hoveredWall.ApplyChew(dt, bitePoint);
                    if (decoyTriggered && _hoveredWall.TryGetComponent(out SoggyCardboardTrap decoyTrap))
                    {
                        decoyTrap.TriggerIfDecoy(this);
                    }
                    else if (_hoveredWall.IsChewedOpen)
                    {
                        EmitChewCrumbs(bitePoint, 10, true);
                        TriggerHaptic(true);
                        ClearHover();
                    }
                }
            }
            else if (_hoveredProp != null)
            {
                if (_chewUiRoot != null && !_chewUiRoot.activeSelf) _chewUiRoot.SetActive(true);
                if (_chewFill != null) _chewFill.fillAmount = _hoveredProp.Progress;
                RefreshHoverPrompt(chew, useTouchPrompts);

                if (chew && groundedBefore)
                {
                    _isChewing = true;
                    if (!_hoveredProp.IsReinforced)
                    {
                        EmitChewCrumbs(bitePoint, 4);
                    }

                    _hoveredProp.ApplyChew(dt, bitePoint, this);
                    if (_hoveredProp.IsChewedOpen)
                    {
                        EmitChewCrumbs(bitePoint, 10, true);
                        TriggerHaptic(true);
                        ClearHover();
                    }
                }
            }
            else if (_lastPromptWall != null || _lastPromptProp != null || (_chewUiRoot != null && _chewUiRoot.activeSelf))
            {
                ClearHover();
            }

            if (move.sqrMagnitude > 1f) move.Normalize();
            Transform camT = _cameraRig != null ? _cameraRig.transform : (Camera.main != null ? Camera.main.transform : null);
            Vector3 fwd = camT != null ? camT.forward : Vector3.forward;
            Vector3 right = camT != null ? camT.right : Vector3.right;
            fwd.y = 0f; right.y = 0f;
            if (fwd.sqrMagnitude > 0.001f) fwd.Normalize();
            if (right.sqrMagnitude > 0.001f) right.Normalize();

            Vector3 dir = _isChewing ? Vector3.zero : (fwd * move.y + right * move.x);
            if (dir.sqrMagnitude > 1f) dir.Normalize();

            float targetSpeed = _isSneaking ? _sneakSpeed : (sprint ? _sprintSpeed : _walkSpeed);
            Vector3 targetHoriz = dir * targetSpeed;
            bool accelerating = targetHoriz.sqrMagnitude > 0.01f;
            bool reversing = accelerating && _horizVelocity.sqrMagnitude > 0.25f && Vector3.Dot(_horizVelocity.normalized, dir) < -0.35f;
            float rate = groundedBefore
                ? (accelerating ? (reversing ? _groundAccel * 1.65f : _groundAccel) : _groundDecel)
                : (accelerating ? _airAccel : _airDecel);
            _horizVelocity = Vector3.MoveTowards(_horizVelocity, targetHoriz, rate * dt);

            float knockDrag = groundedBefore ? _groundKnockbackDrag : _airKnockbackDrag;
            _knockbackVel *= Mathf.Exp(-knockDrag * dt);
            if (_knockbackVel.sqrMagnitude < 0.0004f) _knockbackVel = Vector3.zero;

            if (groundedBefore && _verticalVel < 0f) _verticalVel = -2f;

            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f && !_isChewing)
            {
                _verticalVel = Mathf.Sqrt(2f * _gravity * _jumpHeight);
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                _squashAmount = 0.19f;
                _squashVel = 0f;
                EmitBurst(_footstepDust, 5);
                PlayFoley(_jumpClip, 0.55f, Random.Range(0.95f, 1.07f));
            }

            if (!groundedBefore)
            {
                _lastAirVelY = _verticalVel;
            }

            float gMult = _verticalVel < 0f ? _fallGravityMultiplier : 1f;
            _verticalVel -= _gravity * gMult * dt;

            Vector3 totalVel = _horizVelocity + _knockbackVel + Vector3.up * _verticalVel;
            _cc.Move(totalVel * dt);

            bool groundedNow = _cc.isGrounded;
            if (groundedNow && !_wasGrounded && _lastAirVelY < -2.2f)
            {
                float intensity = Mathf.Clamp01(-_lastAirVelY / 11f);
                TriggerLandImpact(intensity);
                _lastAirVelY = 0f;
            }

            _wasGrounded = groundedNow;

            float signedTurn = 0f;
            if (dir.sqrMagnitude > 0.02f)
            {
                signedTurn = Mathf.Clamp(Vector3.SignedAngle(transform.forward, dir, Vector3.up) / 45f, -1f, 1f);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), _turnSpeed * dt);
            }

            AnimateVisual(_horizVelocity.magnitude, sprint, signedTurn, dt);
        }

        private void EmitChewCrumbs(Vector3 worldPos, int count, bool force = false)
        {
            if (_chewCrumbs == null) return;
            if (!force && _crumbVfxCooldown > 0f) return;
            _crumbVfxCooldown = 0.14f;
            _chewCrumbs.transform.position = worldPos;
            _chewCrumbs.Emit(count);
        }

        private void AnimateVisual(float horizSpeed, bool sprint, float signedTurn, float dt)
        {
            if (_visualRoot == null) return;

            // Spring-damped squash/stretch return toward 0 (positive = jump stretch, negative = land squash).
            float springK = 140f;
            float damping = 16f;
            _squashVel += (-springK * _squashAmount - damping * _squashVel) * dt;
            _squashAmount = Mathf.Clamp(_squashAmount + _squashVel * dt, -0.40f, 0.42f);

            float targetSneak = _isSneaking ? 1f : 0f;
            _sneakBlend = Mathf.Lerp(_sneakBlend, targetSneak, 1f - Mathf.Exp(-14f * dt));

            float targetBank = signedTurn * (sprint ? 14f : 9f) * Mathf.Clamp01(horizSpeed / 1.5f);
            _bankAngle = Mathf.Lerp(_bankAngle, targetBank, 1f - Mathf.Exp(-12f * dt));

            float speedNorm = Mathf.Clamp01(horizSpeed / Mathf.Max(0.5f, _walkSpeed));
            float pitchLean = Mathf.Lerp(0f, sprint ? 7f : 4f, Mathf.Clamp01(horizSpeed / Mathf.Max(0.5f, _sprintSpeed)));
            float roll = -_bankAngle;
            float yaw = 0f;

            Vector3 pos = _baseVisPos;
            Vector3 scl = _baseVisScale;

            float squashY = 1f + _squashAmount;
            float squashXZ = 1f / Mathf.Sqrt(Mathf.Max(0.5f, squashY));
            scl.x *= squashXZ;
            scl.y *= squashY;
            scl.z *= squashXZ;

            scl.y *= Mathf.Lerp(1f, 0.72f, _sneakBlend);
            scl.x *= Mathf.Lerp(1f, 1.14f, _sneakBlend);
            scl.z *= Mathf.Lerp(1f, 1.14f, _sneakBlend);

            if (_isChewing)
            {
                _animPhase += 26f * dt;
                float n = Mathf.Sin(_animPhase) * 0.5f + 0.5f;
                pos.z += n * 0.06f;
                pitchLean += n * 11f;
                scl.z *= 1f + n * 0.07f;
                scl.x *= 1f - n * 0.04f;
            }
            else if (_cc != null && _cc.isGrounded && horizSpeed > 0.25f)
            {
                float freq = Mathf.Lerp(8f, sprint ? 22f : 16f, speedNorm);
                _animPhase += freq * dt;
                float sin = Mathf.Sin(_animPhase);
                float bobScale = _isSneaking ? 0.015f : (sprint ? 0.055f : 0.032f);
                pos.y += Mathf.Abs(sin) * bobScale * speedNorm;
                roll += sin * (_isSneaking ? 4f : (sprint ? 9f : 6f)) * speedNorm;
                yaw += Mathf.Cos(_animPhase) * 3.5f * speedNorm;

                float sign = sin >= 0f ? 1f : -1f;
                if (sign != _lastStepSign)
                {
                    _lastStepSign = sign;
                    if (_stepAudioCooldown <= 0f)
                    {
                        // sfx_footstep_patter.wav is 0.32s (4 tiny paw taps); gate cleanly to prevent muddy overlap.
                        _stepAudioCooldown = sprint ? 0.22f : (_isSneaking ? 0.42f : 0.31f);
                        EmitBurst(_footstepDust, sprint ? 3 : 1);
                        PlayFoley(_stepClip, sprint ? 0.38f : (_isSneaking ? 0.14f : 0.26f), Random.Range(0.92f, 1.10f));
                    }
                }
            }
            else if (_cc != null && !_cc.isGrounded)
            {
                pitchLean = Mathf.Clamp(-_verticalVel * 2.2f, -14f, 16f);
            }
            else
            {
                _animPhase += 2.4f * dt;
                scl.y *= 1f + Mathf.Sin(_animPhase) * 0.025f;
            }

            _visualRoot.localPosition = pos;
            _visualRoot.localScale = scl;
            _visualRoot.localRotation = Quaternion.Euler(pitchLean, yaw, roll) * _baseVisRot;
        }
    }
}
