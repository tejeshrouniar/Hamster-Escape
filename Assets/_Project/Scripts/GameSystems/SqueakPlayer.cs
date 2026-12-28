using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Clean 3D controller for Kittu with accessible chew-target highlight outline,
    /// diegetic bite progress bar + prompt, and deterministic box pushing!
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class SqueakPlayer : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float _walkSpeed = 3.2f;
        [SerializeField] private float _sneakSpeed = 1.6f;
        [SerializeField] private float _sprintSpeed = 4.9f;
        [SerializeField] private float _turnSpeed = 14f;
        [SerializeField] private float _jumpHeight = 1.2f;
        [SerializeField] private float _gravity = 20f;

        [Header("Chewing & Accessibility")]
        [SerializeField] private float _chewReach = 1.35f;
        [SerializeField] private float _chewRadius = 0.40f;
        [SerializeField] private GameObject _chewUiRoot;
        [SerializeField] private Image _chewFill;
        [SerializeField] private Text _chewPromptText;

        [Header("References")]
        [SerializeField] private SqueakCameraRig _cameraRig;
        [SerializeField] private Transform _visualRoot;

        private CharacterController _cc;
        private Vector3 _checkpointPos;
        private float _verticalVel;
        private float _animPhase;
        private bool _controlsLocked;
        private bool _isSneaking;
        private bool _isChewing;
        private Vector3 _baseVisPos;
        private Vector3 _baseVisScale = Vector3.one;
        private Quaternion _baseVisRot = Quaternion.identity;
        private CardboardChewSystem _hoveredWall;
        private Puzzles.ChewableProp _hoveredProp;

        private Vector2 _touchMove;
        private bool _touchJump;
        private bool _touchChew;
        private bool _touchSneak;

        public bool IsLocked => _controlsLocked;
        public bool IsSneaking => _isSneaking;
        public bool IsChewing => _isChewing;
        public bool IsGrounded => _cc != null && _cc.isGrounded;
        public Transform VisualRoot => _visualRoot;

        public void Configure(SqueakCameraRig camRig, Transform visualRoot, GameObject chewUiRoot = null, Image chewFill = null, Text chewPromptText = null)
        {
            _cameraRig = camRig;
            _visualRoot = visualRoot;
            _chewUiRoot = chewUiRoot;
            _chewFill = chewFill;
            _chewPromptText = chewPromptText;
            CacheVisualBase();
        }

        public void SetLocked(bool locked)
        {
            _controlsLocked = locked;
            if (locked)
            {
                _isChewing = false;
                ClearHover();
            }
        }

        public void SetCheckpoint(Vector3 worldPos) => _checkpointPos = worldPos;

        public void SetTouchInput(Vector2 move, bool jump, bool chew, bool sneak)
        {
            _touchMove = move; _touchJump = jump; _touchChew = chew; _touchSneak = sneak;
        }

        public void Respawn()
        {
            if (_cc != null) _cc.enabled = false;
            transform.position = _checkpointPos;
            _verticalVel = 0f; _controlsLocked = false; _isChewing = false;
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

        private void ClearHover()
        {
            if (_hoveredWall != null) { _hoveredWall.SetTargeted(false); _hoveredWall = null; }
            if (_hoveredProp != null) { _hoveredProp.SetTargeted(false); _hoveredProp = null; }
            if (_chewUiRoot != null) _chewUiRoot.SetActive(false);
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
            if (Time.timeScale <= 0f || _controlsLocked)
            {
                ClearHover();
                AnimateVisual(0f, false);
                return;
            }

            Vector2 move = _touchMove; bool jump = _touchJump; bool chew = _touchChew; bool sneak = _touchSneak; bool sprint = false;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (move.sqrMagnitude < 0.01f)
                {
                    if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                    if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                    if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                    if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
                }
                if (!jump && kb.spaceKey.wasPressedThisFrame) jump = true;
                if (!chew && (kb.jKey.isPressed || kb.eKey.isPressed)) chew = true;
                if (!sneak && (kb.cKey.isPressed || kb.leftCtrlKey.isPressed)) sneak = true;
                sprint = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            }
            if (!chew && Mouse.current != null && Mouse.current.leftButton.isPressed) chew = true;
            _isSneaking = sneak; _touchJump = false;

            // Scan forward for ANY chewable cardboard door OR modular ChewableProp & HIGHLIGHT it accessibly!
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
                if (_chewUiRoot != null) _chewUiRoot.SetActive(true);
                if (_chewFill != null) _chewFill.fillAmount = _hoveredWall.Progress;
                if (_chewPromptText != null) _chewPromptText.text = chew ? "CHEWING..." : "HOLD [J / CLICK] TO CHEW";

                if (chew && _cc.isGrounded)
                {
                    _isChewing = true;
                    bool decoyTriggered = _hoveredWall.ApplyChew(Time.deltaTime, bitePoint);
                    if (decoyTriggered && _hoveredWall.TryGetComponent(out SoggyCardboardTrap decoyTrap))
                    {
                        decoyTrap.TriggerIfDecoy(this);
                    }
                    else if (_hoveredWall.IsChewedOpen)
                    {
                        ClearHover();
                    }
                }
            }
            else if (_hoveredProp != null)
            {
                if (_chewUiRoot != null) _chewUiRoot.SetActive(true);
                if (_chewFill != null) _chewFill.fillAmount = _hoveredProp.Progress;
                if (_chewPromptText != null)
                {
                    _chewPromptText.text = _hoveredProp.IsReinforced
                        ? "TOO TOUGH! (REINFORCED / TAPED)"
                        : (chew ? "CHEWING..." : $"HOLD [J / CLICK]: {_hoveredProp.Label}");
                }

                if (chew && _cc.isGrounded)
                {
                    _isChewing = true;
                    _hoveredProp.ApplyChew(Time.deltaTime, bitePoint, this);
                    if (_hoveredProp.IsChewedOpen) ClearHover();
                }
            }
            else if (_chewUiRoot != null && _chewUiRoot.activeSelf)
            {
                _chewUiRoot.SetActive(false);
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

            float speed = _isSneaking ? _sneakSpeed : (sprint ? _sprintSpeed : _walkSpeed);
            if (_cc.isGrounded && _verticalVel < 0f) _verticalVel = -2f;
            if (jump && _cc.isGrounded && !_isChewing) _verticalVel = Mathf.Sqrt(2f * _gravity * _jumpHeight);

            _verticalVel -= _gravity * Time.deltaTime;
            _cc.Move((dir * speed + Vector3.up * _verticalVel) * Time.deltaTime);

            if (dir.sqrMagnitude > 0.02f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), _turnSpeed * Time.deltaTime);
            }

            AnimateVisual(dir.magnitude, sprint);
        }

        private void AnimateVisual(float moveMag, bool sprint)
        {
            if (_visualRoot == null) return;
            Vector3 pos = _baseVisPos; Vector3 scl = _baseVisScale; Quaternion rot = _baseVisRot;
            if (_isChewing)
            {
                _animPhase += 26f * Time.deltaTime;
                float n = Mathf.Sin(_animPhase) * 0.5f + 0.5f;
                pos.z += n * 0.06f; rot *= Quaternion.Euler(n * 10f, 0f, 0f);
            }
            else if (_isSneaking)
            {
                scl.y *= 0.72f; scl.x *= 1.14f; scl.z *= 1.14f;
                if (moveMag > 0.1f) { _animPhase += 9f * Time.deltaTime; rot *= Quaternion.Euler(0f, 0f, Mathf.Sin(_animPhase) * 4f); }
            }
            else if (_cc != null && _cc.isGrounded && moveMag > 0.1f)
            {
                _animPhase += (sprint ? 21f : 15f) * Time.deltaTime;
                pos.y += Mathf.Abs(Mathf.Sin(_animPhase)) * (sprint ? 0.055f : 0.032f);
                rot *= Quaternion.Euler(0f, 0f, Mathf.Sin(_animPhase) * (sprint ? 9f : 6f));
            }
            else
            {
                _animPhase += 2.4f * Time.deltaTime; scl.y *= 1f + Mathf.Sin(_animPhase) * 0.025f;
            }
            _visualRoot.localPosition = pos; _visualRoot.localScale = scl; _visualRoot.localRotation = rot;
        }
    }
}
