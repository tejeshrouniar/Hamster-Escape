using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HamsterEscape
{
    /// <summary>
    /// Reads the project-owned InputActions asset (Gameplay + UI maps). Only the Gameplay map is
    /// enabled here; the UI map is enabled by InputSystemUIInputModule on the EventSystem.
    /// Touch UI controls write into the static <see cref="HamsterTouchControls" /> state, which
    /// <see cref="InputReader" /> reports as overrides so touch input flows through the same
    /// <c>Gameplay</c> actions as keyboard/gamepad — without needing a custom <see cref="InputDevice" />.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class InputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actionsAsset;

        private InputActionMap _gameplayMap;
        private InputAction _moveAction;
        private InputAction _jumpAction;
        private InputAction _interactAction;
        private InputAction _pauseAction;

        /// <summary>Raised once per Pause press (keyboard Escape, gamepad Start, or touch pause).</summary>
        public event Action PausePressedEvent;

        public InputActionAsset ActionsAsset => actionsAsset;
        public bool IsBound => _moveAction != null && _jumpAction != null && _interactAction != null && _pauseAction != null;

        public Vector2 MoveInput
        {
            get
            {
                if (HamsterTouchControls.Move.sqrMagnitude > 0f)
                    return HamsterTouchControls.Move;
                return IsBound ? Vector2.ClampMagnitude(_moveAction.ReadValue<Vector2>(), 1f) : Vector2.zero;
            }
        }

        public bool JumpHeld
        {
            get
            {
                if (HamsterTouchControls.Jump) return true;
                return _jumpAction != null && _jumpAction.IsPressed();
            }
        }

        public bool JumpPressedThisFrame
        {
            get
            {
                // Touch jump is level-triggered (held); treat transition from false to true as press.
                return _jumpAction != null && _jumpAction.WasPressedThisFrame();
            }
        }

        public bool JumpReleasedThisFrame => _jumpAction != null && _jumpAction.WasReleasedThisFrame();

        public bool InteractPressedThisFrame => _interactAction != null && _interactAction.WasPressedThisFrame();

        public bool PausePressedThisFrame => _pauseAction != null && _pauseAction.WasPressedThisFrame();

        private void Awake()
        {
            if (actionsAsset == null)
                actionsAsset = Resources.Load<InputActionAsset>("HamsterEscape");
            if (actionsAsset != null)
                Initialize(actionsAsset);
        }

        private void OnEnable()
        {
            EnableGameplay();
        }

        private void OnDisable()
        {
            DisableGameplay();
            HamsterTouchControls.ResetAll();
        }

        private void OnDestroy()
        {
            HamsterTouchControls.ResetAll();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                HamsterTouchControls.ResetAll();
        }

        /// <summary>Binds the supplied asset (also used by tests to inject an asset at runtime).</summary>
        public void Initialize(InputActionAsset asset)
        {
            DisableGameplay();
            actionsAsset = asset;
            _gameplayMap = null;
            _moveAction = _jumpAction = _interactAction = _pauseAction = null;
            if (asset == null) return;

            _gameplayMap = asset.FindActionMap("Gameplay", true);
            _moveAction = _gameplayMap.FindAction("Move", true);
            _jumpAction = _gameplayMap.FindAction("Jump", true);
            _interactAction = _gameplayMap.FindAction("Interact", true);
            _pauseAction = _gameplayMap.FindAction("Pause", true);
            EnableGameplay();
        }

        private void EnableGameplay()
        {
            if (_gameplayMap != null && !_gameplayMap.enabled)
                _gameplayMap.Enable();
        }

        private void DisableGameplay()
        {
            if (_gameplayMap != null && _gameplayMap.enabled)
                _gameplayMap.Disable();
        }

        private void Update()
        {
            if (_pauseAction != null && _pauseAction.WasPressedThisFrame())
                PausePressedEvent?.Invoke();
        }

        // ---- Touch bridge -------------------------------------------------------------

        public void SetTouchMove(Vector2 value)
        {
            HamsterTouchControls.SetMove(value);
        }

        public void SetTouchJump(bool held)
        {
            HamsterTouchControls.SetJump(held);
        }

        public void SetTouchInteract(bool held)
        {
            HamsterTouchControls.SetInteract(held);
        }

        /// <summary>Emits a short Pause button press through the virtual touch controls.</summary>
        public void PulseTouchPause()
        {
            HamsterTouchControls.SetPause(true);
        }

        /// <summary>Clears every held touch input (pause, respawn, focus loss, respawn freeze).</summary>
        public void ResetTouchInputs()
        {
            HamsterTouchControls.ResetAll();
        }
    }
}
