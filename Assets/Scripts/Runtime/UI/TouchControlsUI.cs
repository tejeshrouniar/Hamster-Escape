using UnityEngine;
using UnityEngine.InputSystem;

namespace HamsterEscape
{
    /// <summary>
    /// Shows the on-screen joystick + Jump + Interact controls only on touch-capable devices
    /// (mobile platforms or when a Touchscreen is present) or while forced with F2 for desktop testing.
    /// Forwards control state to InputReader's virtual touch device.
    /// </summary>
    public class TouchControlsUI : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private GameObject controlsRoot;
        [SerializeField] private VirtualJoystick joystick;
        [SerializeField] private TouchHoldButton jumpButton;
        [SerializeField] private TouchHoldButton interactButton;

        private bool _wired;
        private bool _wasPlaying = true;

        public bool ForceVisible { get; private set; }
        public bool IsRootActive => controlsRoot != null && controlsRoot.activeSelf;

        public void Configure(InputReader reader, GameManager manager, GameObject root, VirtualJoystick stick, TouchHoldButton jump, TouchHoldButton interact)
        {
            input = reader;
            gameManager = manager;
            controlsRoot = root;
            joystick = stick;
            jumpButton = jump;
            interactButton = interact;
        }

        public void SetForcedVisible(bool visible)
        {
            ForceVisible = visible;
        }

        private void Awake()
        {
            ResolveReferences();
            Wire();
        }

        private void OnEnable()
        {
            ResolveReferences();
            Wire();
        }

        private void ResolveReferences()
        {
            if (input == null) input = FindFirstObjectByType<InputReader>();
            if (gameManager == null) gameManager = GameManager.Instance;
        }

        private void Wire()
        {
            if (_wired) return;
            _wired = true;
            if (joystick != null) joystick.ValueChanged += OnJoystickChanged;
            if (jumpButton != null)
            {
                jumpButton.Pressed += OnJumpPressed;
                jumpButton.Released += OnJumpReleased;
            }
            if (interactButton != null)
            {
                interactButton.Pressed += OnInteractPressed;
                interactButton.Released += OnInteractReleased;
            }
        }

        private void OnDestroy()
        {
            if (joystick != null) joystick.ValueChanged -= OnJoystickChanged;
            if (jumpButton != null)
            {
                jumpButton.Pressed -= OnJumpPressed;
                jumpButton.Released -= OnJumpReleased;
            }
            if (interactButton != null)
            {
                interactButton.Pressed -= OnInteractPressed;
                interactButton.Released -= OnInteractReleased;
            }
        }

        private void Update()
        {
            if (input == null) return;
            if (gameManager == null) gameManager = GameManager.Instance;

            if (Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame)
                ForceVisible = !ForceVisible;

            bool playing = gameManager == null || gameManager.IsPlaying;
            bool touchAvailable = Application.isMobilePlatform || Touchscreen.current != null || ForceVisible;
            bool show = playing && touchAvailable && controlsRoot != null;

            if (controlsRoot != null && controlsRoot.activeSelf != show)
            {
                controlsRoot.SetActive(show);
                if (!show) input.ResetTouchInputs();
            }

            if (playing && !_wasPlaying)
                input.ResetTouchInputs();
            _wasPlaying = playing;
        }

        private void OnJoystickChanged(Vector2 value)
        {
            if (input != null) input.SetTouchMove(value);
        }

        private void OnJumpPressed()
        {
            if (input != null) input.SetTouchJump(true);
        }

        private void OnJumpReleased()
        {
            if (input != null) input.SetTouchJump(false);
        }

        private void OnInteractPressed()
        {
            if (input != null) input.SetTouchInteract(true);
        }

        private void OnInteractReleased()
        {
            if (input != null) input.SetTouchInteract(false);
        }
    }
}
