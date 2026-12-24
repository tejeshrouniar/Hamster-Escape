using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HamsterEscape.Core
{
    /// <summary>
    /// Owns the HamsterControls InputActionAsset, enables only the Gameplay map,
    /// tracks the active device kind, and exposes zero-allocation polled properties.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class InputReader : MonoBehaviour, IGameInput
    {
        private const string GameplayMapName = "Gameplay";
        private const string UiMapName = "UI";
        private const string MoveActionName = "Move";
        private const string JumpActionName = "Jump";
        private const string ChewActionName = "Chew";
        private const string InteractActionName = "Interact";
        private const string PauseActionName = "Pause";

        [SerializeField] private InputActionAsset _actionsAsset;

        private InputActionMap _gameplayMap;
        private InputActionMap _uiMap;
        private InputAction _moveAction;
        private InputAction _jumpAction;
        private InputAction _chewAction;
        private InputAction _interactAction;
        private InputAction _pauseAction;

        private bool _gameplayEnabled;
        private bool _callbacksBound;
        private InputDeviceKind _activeDevice = InputDeviceKind.KeyboardMouse;

        // Touch bridge state (driven by TouchControlsView without touching gameplay code).
        private Vector2 _touchMove;
        private bool _touchJumpHeld;
        private bool _touchJumpPressed;
        private bool _touchChewHeld;
        private bool _touchInteractPressed;
        private bool _touchPausePressed;

        /// <summary>Raised only when <see cref="ActiveDevice"/> changes.</summary>
        public event Action<InputDeviceKind> ActiveDeviceChanged;

        public InputActionAsset ActionsAsset => _actionsAsset;
        public bool HasBoundAsset => _gameplayMap != null;
        public bool IsGameplayEnabled => _gameplayEnabled;
        public InputDeviceKind ActiveDevice => _activeDevice;

        public Vector2 Move
        {
            get
            {
                if (!_gameplayEnabled)
                {
                    return Vector2.zero;
                }

                if (_touchMove.sqrMagnitude > 0f)
                {
                    return Vector2.ClampMagnitude(_touchMove, 1f);
                }

                return _moveAction != null ? Vector2.ClampMagnitude(_moveAction.ReadValue<Vector2>(), 1f) : Vector2.zero;
            }
        }

        public bool JumpHeld
        {
            get
            {
                if (!_gameplayEnabled)
                {
                    return false;
                }

                return _touchJumpHeld || (_jumpAction != null && _jumpAction.IsPressed());
            }
        }

        public bool JumpPressed
        {
            get
            {
                if (!_gameplayEnabled)
                {
                    return false;
                }

                return _touchJumpPressed || (_jumpAction != null && _jumpAction.WasPressedThisFrame());
            }
        }

        public bool JumpReleased
        {
            get
            {
                if (!_gameplayEnabled)
                {
                    return false;
                }

                return _jumpAction != null && _jumpAction.WasReleasedThisFrame();
            }
        }

        public bool ChewHeld
        {
            get
            {
                if (!_gameplayEnabled)
                {
                    return false;
                }

                return _touchChewHeld || (_chewAction != null && _chewAction.IsPressed());
            }
        }

        public bool InteractPressed
        {
            get
            {
                if (!_gameplayEnabled)
                {
                    return false;
                }

                return _touchInteractPressed || (_interactAction != null && _interactAction.WasPressedThisFrame());
            }
        }

        public bool PausePressed
        {
            get
            {
                if (!_gameplayEnabled)
                {
                    return false;
                }

                return _touchPausePressed || (_pauseAction != null && _pauseAction.WasPressedThisFrame());
            }
        }

        public void SetActionsAsset(InputActionAsset asset)
        {
            _actionsAsset = asset;
        }

        private void Awake()
        {
            if (_actionsAsset == null)
            {
                _actionsAsset = CreateDefaultGameplayAsset();
            }

            Initialize(_actionsAsset);
        }

        private static InputActionAsset CreateDefaultGameplayAsset()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "HamsterControls_RuntimeFallback";

            var gameplay = asset.AddActionMap(GameplayMapName);

            var move = gameplay.AddAction(MoveActionName, InputActionType.Value);
            move.expectedControlType = "Vector2";
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");
            move.AddBinding("<Gamepad>/dpad");

            var jump = gameplay.AddAction(JumpActionName, InputActionType.Button);
            jump.AddBinding("<Keyboard>/space");
            jump.AddBinding("<Gamepad>/buttonSouth");

            var chew = gameplay.AddAction(ChewActionName, InputActionType.Button);
            chew.AddBinding("<Keyboard>/j");
            chew.AddBinding("<Mouse>/leftButton");
            chew.AddBinding("<Gamepad>/buttonWest");

            var interact = gameplay.AddAction(InteractActionName, InputActionType.Button);
            interact.AddBinding("<Keyboard>/e");
            interact.AddBinding("<Gamepad>/buttonNorth");

            var pause = gameplay.AddAction(PauseActionName, InputActionType.Button);
            pause.AddBinding("<Keyboard>/escape");
            pause.AddBinding("<Gamepad>/start");

            return asset;
        }

        private void OnEnable()
        {
            BindCallbacks();
            if (_gameplayEnabled && _gameplayMap != null && !_gameplayMap.enabled)
            {
                _gameplayMap.Enable();
            }
        }

        private void OnDisable()
        {
            UnbindCallbacks();
            DisableGameplay();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ClearTouchState();
            }
        }

        private void LateUpdate()
        {
            // Consume single-frame touch button pulses at the end of the frame.
            _touchJumpPressed = false;
            _touchInteractPressed = false;
            _touchPausePressed = false;
        }

        /// <summary>Binds an InputActionAsset (used at startup and by tests).</summary>
        public void Initialize(InputActionAsset asset)
        {
            UnbindCallbacks();
            DisableGameplay();

            _actionsAsset = asset;
            _gameplayMap = null;
            _uiMap = null;
            _moveAction = null;
            _jumpAction = null;
            _chewAction = null;
            _interactAction = null;
            _pauseAction = null;

            if (asset == null)
            {
                return;
            }

            _gameplayMap = asset.FindActionMap(GameplayMapName, throwIfNotFound: false);
            _uiMap = asset.FindActionMap(UiMapName, throwIfNotFound: false);

            if (_gameplayMap != null)
            {
                _moveAction = _gameplayMap.FindAction(MoveActionName, throwIfNotFound: false);
                _jumpAction = _gameplayMap.FindAction(JumpActionName, throwIfNotFound: false);
                _chewAction = _gameplayMap.FindAction(ChewActionName, throwIfNotFound: false);
                _interactAction = _gameplayMap.FindAction(InteractActionName, throwIfNotFound: false);
                _pauseAction = _gameplayMap.FindAction(PauseActionName, throwIfNotFound: false);
            }
            else
            {
                Debug.LogWarning("[InputReader] Gameplay action map not found on supplied asset.", this);
            }

            BindCallbacks();
            EnableGameplay();
        }

        /// <summary>Enables gameplay input polling and the Gameplay action map.</summary>
        public void EnableGameplay()
        {
            _gameplayEnabled = true;
            if (_gameplayMap != null && !_gameplayMap.enabled)
            {
                _gameplayMap.Enable();
            }
        }

        /// <summary>Disables gameplay input so all getters return neutral values and releases touch holds.</summary>
        public void DisableGameplay()
        {
            _gameplayEnabled = false;
            ClearTouchState();
            if (_gameplayMap != null && _gameplayMap.enabled)
            {
                _gameplayMap.Disable();
            }
        }

        /// <summary>Forces the active device kind (used by touch UI and tests).</summary>
        public void SetActiveDevice(InputDeviceKind device)
        {
            if (_activeDevice == device)
            {
                return;
            }

            _activeDevice = device;
            ActiveDeviceChanged?.Invoke(_activeDevice);
        }

        public void SetTouchMove(Vector2 value)
        {
            _touchMove = value;
            if (value.sqrMagnitude > 0.0001f)
            {
                SetActiveDevice(InputDeviceKind.Touch);
            }
        }

        public void SetTouchJump(bool held)
        {
            if (held && !_touchJumpHeld)
            {
                _touchJumpPressed = true;
                SetActiveDevice(InputDeviceKind.Touch);
            }

            _touchJumpHeld = held;
        }

        public void SetTouchChew(bool held)
        {
            if (held)
            {
                SetActiveDevice(InputDeviceKind.Touch);
            }

            _touchChewHeld = held;
        }

        public void SetTouchInteract()
        {
            _touchInteractPressed = true;
            SetActiveDevice(InputDeviceKind.Touch);
        }

        public void SetTouchPause()
        {
            _touchPausePressed = true;
            SetActiveDevice(InputDeviceKind.Touch);
        }

        public void ClearTouchState()
        {
            _touchMove = Vector2.zero;
            _touchJumpHeld = false;
            _touchJumpPressed = false;
            _touchChewHeld = false;
            _touchInteractPressed = false;
            _touchPausePressed = false;
        }

        private void BindCallbacks()
        {
            if (_callbacksBound)
            {
                return;
            }

            BindAction(_moveAction);
            BindAction(_jumpAction);
            BindAction(_chewAction);
            BindAction(_interactAction);
            BindAction(_pauseAction);

            if (_uiMap != null)
            {
                for (int i = 0; i < _uiMap.actions.Count; i++)
                {
                    InputAction uiAction = _uiMap.actions[i];
                    // Skip passive Point so minor mouse jitter doesn't hijack Gamepad/Touch prompts.
                    if (uiAction != null && uiAction.name == "Point")
                    {
                        continue;
                    }

                    BindAction(uiAction);
                }
            }

            _callbacksBound = true;
        }

        private void UnbindCallbacks()
        {
            if (!_callbacksBound)
            {
                return;
            }

            UnbindAction(_moveAction);
            UnbindAction(_jumpAction);
            UnbindAction(_chewAction);
            UnbindAction(_interactAction);
            UnbindAction(_pauseAction);

            if (_uiMap != null)
            {
                for (int i = 0; i < _uiMap.actions.Count; i++)
                {
                    InputAction uiAction = _uiMap.actions[i];
                    if (uiAction != null && uiAction.name == "Point")
                    {
                        continue;
                    }

                    UnbindAction(uiAction);
                }
            }

            _callbacksBound = false;
        }

        private void BindAction(InputAction action)
        {
            if (action == null)
            {
                return;
            }

            action.performed += HandleActionTriggered;
            action.started += HandleActionTriggered;
        }

        private void UnbindAction(InputAction action)
        {
            if (action == null)
            {
                return;
            }

            action.performed -= HandleActionTriggered;
            action.started -= HandleActionTriggered;
        }

        private void HandleActionTriggered(InputAction.CallbackContext context)
        {
            InputDevice device = context.control != null ? context.control.device : null;
            if (device == null)
            {
                return;
            }

            if (device is Gamepad)
            {
                SetActiveDevice(InputDeviceKind.Gamepad);
            }
            else if (device is Touchscreen)
            {
                SetActiveDevice(InputDeviceKind.Touch);
            }
            else if (device is Keyboard || device is Mouse)
            {
                SetActiveDevice(InputDeviceKind.KeyboardMouse);
            }
        }
    }
}
