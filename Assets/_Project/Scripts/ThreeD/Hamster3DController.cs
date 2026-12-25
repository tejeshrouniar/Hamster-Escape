using HamsterEscape.Core;
using UnityEngine;

namespace HamsterEscape.ThreeD
{
    /// <summary>
    /// 3D third-person hamster controller for the short horror prototype.
    /// Uses Unity CharacterController with camera-relative WASD movement, jump, sprint,
    /// rooting while chewing, and cute procedural waddle/bob on the visual root.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class Hamster3DController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float _walkSpeed = 2.8f;
        [SerializeField] private float _sprintSpeed = 4.4f;
        [SerializeField] private float _turnSpeed = 12f;
        [SerializeField] private float _jumpHeight = 1.05f;
        [SerializeField] private float _gravity = 18f;

        [Header("References")]
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private Transform _visualRoot;

        private CharacterController _cc;
        private HamsterNeeds3D _needs;
        private InputReader _input;
        private Vector3 _checkpointPos;
        private float _verticalVelocity;
        private bool _isRooted;
        private float _phase;
        private Vector3 _baseVisLocalPos;
        private Quaternion _baseVisLocalRot;

        public bool IsGrounded => _cc != null && _cc.isGrounded;
        public bool IsRooted => _isRooted;
        public bool IsSprinting { get; private set; }
        public Transform VisualRoot => _visualRoot;
        public Vector3 MoveVelocity { get; private set; }

        public void Configure(Transform cameraTransform, Transform visualRoot)
        {
            _cameraTransform = cameraTransform;
            _visualRoot = visualRoot;
            if (_visualRoot != null)
            {
                _baseVisLocalPos = _visualRoot.localPosition;
                _baseVisLocalRot = _visualRoot.localRotation;
            }
        }

        public void SetRooted(bool rooted)
        {
            _isRooted = rooted;
        }

        public void SetCheckpoint(Vector3 worldPos)
        {
            _checkpointPos = worldPos;
        }

        public void Respawn()
        {
            if (_cc != null)
            {
                _cc.enabled = false;
            }

            transform.position = _checkpointPos;
            _verticalVelocity = 0f;
            _isRooted = false;

            if (_cc != null)
            {
                _cc.enabled = true;
            }
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            TryGetComponent(out _needs);
            _checkpointPos = transform.position;

            if (_visualRoot != null)
            {
                _baseVisLocalPos = _visualRoot.localPosition;
                _baseVisLocalRot = _visualRoot.localRotation;
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                _input = GameManager.Instance.Input;
                if (GameManager.Instance.State == HamsterEscape.Data.GameState.Boot ||
                    GameManager.Instance.State == HamsterEscape.Data.GameState.LevelIntro)
                {
                    GameManager.Instance.SetState(HamsterEscape.Data.GameState.Playing);
                }

                _input?.EnableGameplay();
            }

            if (_cameraTransform == null && Camera.main != null)
            {
                _cameraTransform = Camera.main.transform;
            }
        }

        private void Update()
        {
            if (_input == null && GameManager.Instance != null)
            {
                _input = GameManager.Instance.Input;
            }

            if (Time.timeScale <= 0f)
            {
                return;
            }

            Vector2 moveInput = _input != null && _input.IsGameplayEnabled ? _input.Move : Vector2.zero;
            bool jumpPressed = _input != null && _input.IsGameplayEnabled && _input.JumpPressed;
            // Fallback so WASD / Space work immediately even if InputReader wasn't bound yet.
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && moveInput.sqrMagnitude < 0.001f)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveInput.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveInput.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveInput.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveInput.x -= 1f;
                if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();
            }

            if (!jumpPressed && kb != null && kb.spaceKey.wasPressedThisFrame)
            {
                jumpPressed = true;
            }

            bool sprintHeld = kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);

            Vector3 camForward = _cameraTransform != null ? _cameraTransform.forward : Vector3.forward;
            Vector3 camRight = _cameraTransform != null ? _cameraTransform.right : Vector3.right;
            camForward.y = 0f;
            camRight.y = 0f;
            if (camForward.sqrMagnitude > 0.001f) camForward.Normalize();
            if (camRight.sqrMagnitude > 0.001f) camRight.Normalize();

            Vector3 desiredDir = _isRooted ? Vector3.zero : (camForward * moveInput.y + camRight * moveInput.x);
            if (desiredDir.sqrMagnitude > 1f) desiredDir.Normalize();

            bool canSprint = _needs == null || _needs.HasSprintEnergy;
            IsSprinting = sprintHeld && canSprint && desiredDir.sqrMagnitude > 0.04f && !_isRooted;
            if (IsSprinting && _needs != null)
            {
                _needs.ConsumeSprint(Time.deltaTime);
            }

            float speed = IsSprinting ? _sprintSpeed : _walkSpeed;
            Vector3 horizVel = desiredDir * speed;
            MoveVelocity = horizVel;

            if (_cc.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }

            if (jumpPressed && _cc.isGrounded && !_isRooted)
            {
                _verticalVelocity = Mathf.Sqrt(2f * _gravity * _jumpHeight);
            }

            _verticalVelocity -= _gravity * Time.deltaTime;
            Vector3 motion = (horizVel + Vector3.up * _verticalVelocity) * Time.deltaTime;
            _cc.Move(motion);

            if (desiredDir.sqrMagnitude > 0.02f)
            {
                Quaternion targetRot = Quaternion.LookRotation(desiredDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, _turnSpeed * Time.deltaTime);
            }

            AnimateVisual(desiredDir.magnitude, _cc.isGrounded);
        }

        private void AnimateVisual(float moveMag, bool grounded)
        {
            if (_visualRoot == null)
            {
                return;
            }

            Vector3 pos = _baseVisLocalPos;
            Quaternion rot = _baseVisLocalRot;

            if (_isRooted)
            {
                _phase += 24f * Time.deltaTime;
                float nibble = Mathf.Sin(_phase) * 0.5f + 0.5f;
                pos.z += nibble * 0.05f;
                rot *= Quaternion.Euler(nibble * 8f, 0f, 0f);
            }
            else if (grounded && moveMag > 0.1f)
            {
                float rate = IsSprinting ? 20f : 14f;
                _phase += rate * Time.deltaTime;
                pos.y += Mathf.Abs(Mathf.Sin(_phase)) * (IsSprinting ? 0.045f : 0.028f);
                rot *= Quaternion.Euler(0f, 0f, Mathf.Sin(_phase) * (IsSprinting ? 9f : 6f));
            }
            else
            {
                _phase += 2.2f * Time.deltaTime;
                pos.y += Mathf.Sin(_phase) * 0.008f;
            }

            _visualRoot.localPosition = pos;
            _visualRoot.localRotation = rot;
        }
    }
}
