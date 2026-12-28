using UnityEngine;
using UnityEngine.InputSystem;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Clean, self-contained 3D controller for Nugget in Squeak Out.
    /// Pairs exclusively with SqueakCameraRig so camera never detaches or fights input!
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

        [Header("Chewing")]
        [SerializeField] private float _chewReach = 1.15f;
        [SerializeField] private float _chewRadius = 0.36f;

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

        // Touch bridge (driven by Android UI buttons)
        private Vector2 _touchMove;
        private bool _touchJump;
        private bool _touchChew;
        private bool _touchSneak;

        public bool IsLocked => _controlsLocked;
        public bool IsSneaking => _isSneaking;
        public bool IsChewing => _isChewing;
        public bool IsGrounded => _cc != null && _cc.isGrounded;
        public Transform VisualRoot => _visualRoot;

        public void Configure(SqueakCameraRig camRig, Transform visualRoot)
        {
            _cameraRig = camRig;
            _visualRoot = visualRoot;
            CacheVisualBase();
        }

        public void SetLocked(bool locked)
        {
            _controlsLocked = locked;
            if (locked) _isChewing = false;
        }

        public void SetCheckpoint(Vector3 worldPos)
        {
            _checkpointPos = worldPos;
        }

        public void SetTouchInput(Vector2 move, bool jump, bool chew, bool sneak)
        {
            _touchMove = move;
            _touchJump = jump;
            _touchChew = chew;
            _touchSneak = sneak;
        }

        public void Respawn()
        {
            if (_cc != null) _cc.enabled = false;
            transform.position = _checkpointPos;
            _verticalVel = 0f;
            _controlsLocked = false;
            _isChewing = false;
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

        private void Update()
        {
            if (Time.timeScale <= 0f || _controlsLocked)
            {
                AnimateVisual(0f, false);
                return;
            }

            Vector2 move = _touchMove;
            bool jump = _touchJump;
            bool chew = _touchChew;
            bool sneak = _touchSneak;
            bool sprint = false;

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

            if (!chew && Mouse.current != null && Mouse.current.leftButton.isPressed)
            {
                chew = true;
            }

            _isSneaking = sneak;
            _touchJump = false;

            // Check chewing right in front of Nugget!
            _isChewing = false;
            if (chew && _cc.isGrounded)
            {
                Vector3 origin = transform.position + Vector3.up * 0.28f;
                if (Physics.SphereCast(origin, _chewRadius, transform.forward, out RaycastHit hit, _chewReach, ~0, QueryTriggerInteraction.Ignore))
                {
                    CardboardChewSystem wall = hit.collider.GetComponentInParent<CardboardChewSystem>();
                    if (wall != null && !wall.IsChewedOpen)
                    {
                        _isChewing = true;
                        bool decoyTriggered = wall.ApplyChew(Time.deltaTime, hit.point);
                        if (decoyTriggered && wall.TryGetComponent(out SoggyCardboardTrap decoyTrap))
                        {
                            decoyTrap.TriggerIfDecoy(this);
                        }
                    }
                }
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
            Vector3 horiz = dir * speed;

            if (_cc.isGrounded && _verticalVel < 0f) _verticalVel = -2f;
            if (jump && _cc.isGrounded && !_isChewing)
            {
                _verticalVel = Mathf.Sqrt(2f * _gravity * _jumpHeight);
            }

            _verticalVel -= _gravity * Time.deltaTime;
            _cc.Move((horiz + Vector3.up * _verticalVel) * Time.deltaTime);

            if (dir.sqrMagnitude > 0.02f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, _turnSpeed * Time.deltaTime);
            }

            AnimateVisual(dir.magnitude, sprint);
        }

        private void AnimateVisual(float moveMag, bool sprint)
        {
            if (_visualRoot == null) return;
            Vector3 pos = _baseVisPos;
            Vector3 scl = _baseVisScale;
            Quaternion rot = _baseVisRot;

            if (_isChewing)
            {
                _animPhase += 26f * Time.deltaTime;
                float n = Mathf.Sin(_animPhase) * 0.5f + 0.5f;
                pos.z += n * 0.06f;
                rot *= Quaternion.Euler(n * 10f, 0f, 0f);
            }
            else if (_isSneaking)
            {
                scl.y *= 0.72f;
                scl.x *= 1.14f;
                scl.z *= 1.14f;
                if (moveMag > 0.1f)
                {
                    _animPhase += 9f * Time.deltaTime;
                    rot *= Quaternion.Euler(0f, 0f, Mathf.Sin(_animPhase) * 4f);
                }
            }
            else if (_cc != null && _cc.isGrounded && moveMag > 0.1f)
            {
                _animPhase += (sprint ? 21f : 15f) * Time.deltaTime;
                pos.y += Mathf.Abs(Mathf.Sin(_animPhase)) * (sprint ? 0.055f : 0.032f);
                rot *= Quaternion.Euler(0f, 0f, Mathf.Sin(_animPhase) * (sprint ? 9f : 6f));
            }
            else
            {
                _animPhase += 2.4f * Time.deltaTime;
                scl.y *= 1f + Mathf.Sin(_animPhase) * 0.025f;
            }

            _visualRoot.localPosition = pos;
            _visualRoot.localScale = scl;
            _visualRoot.localRotation = rot;
        }
    }
}
