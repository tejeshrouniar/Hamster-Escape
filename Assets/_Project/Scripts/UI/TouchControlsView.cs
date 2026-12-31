using HamsterEscape.Core;
using HamsterEscape.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HamsterEscape.UI
{
    /// <summary>
    /// Controls visibility of the Android/iOS landscape touch controls overlay.
    /// Shows on mobile platforms, touch-capable devices, when ActiveDevice == Touch,
    /// or when ForceShowInEditor preview is enabled during Playing state.
    /// Automatically hides and releases all held inputs during pause, menus, or completion.
    /// </summary>
    public sealed class TouchControlsView : MonoBehaviour
    {
        [SerializeField] private GameObject _controlsGroup;
        [SerializeField] private VirtualJoystick _joystick;
        [SerializeField] private TouchActionButton[] _buttons;
        [SerializeField] private bool _alwaysShowInEditorForPreview;

        private GameManager _gameManager;

        public bool ForceShowInEditor
        {
            get => _alwaysShowInEditorForPreview;
            set => SetForceShowTouch(value);
        }

        public bool IsVisible => _controlsGroup != null && _controlsGroup.activeSelf;

        public void SetForceShowTouch(bool forceShow)
        {
            _alwaysShowInEditorForPreview = forceShow;
            RefreshVisibility();
        }

        public void Configure(GameObject controlsGroup, VirtualJoystick joystick, TouchActionButton[] buttons)
        {
            _controlsGroup = controlsGroup;
            _joystick = joystick;
            _buttons = buttons;
            RefreshVisibility();
        }

        private void OnEnable()
        {
            _gameManager = GameManager.Instance;
            if (_gameManager != null)
            {
                _gameManager.StateChanged += HandleStateChanged;
                if (_gameManager.Input != null)
                {
                    _gameManager.Input.ActiveDeviceChanged += HandleDeviceChanged;
                }
            }

            RefreshVisibility();
        }

        private void OnDisable()
        {
            ReleaseAll();
            if (_gameManager != null)
            {
                _gameManager.StateChanged -= HandleStateChanged;
                if (_gameManager.Input != null)
                {
                    _gameManager.Input.ActiveDeviceChanged -= HandleDeviceChanged;
                }
            }

            _gameManager = null;
        }

        private void Start()
        {
            if (_gameManager == null && GameManager.Instance != null)
            {
                _gameManager = GameManager.Instance;
                _gameManager.StateChanged += HandleStateChanged;
                if (_gameManager.Input != null)
                {
                    _gameManager.Input.ActiveDeviceChanged += HandleDeviceChanged;
                }
            }

            RefreshVisibility();
        }

        private void HandleStateChanged(GameState state)
        {
            RefreshVisibility();
        }

        private void HandleDeviceChanged(InputDeviceKind device)
        {
            RefreshVisibility();
        }

        public void RefreshVisibility()
        {
            if (_controlsGroup == null)
            {
                return;
            }

            bool isPlaying = _gameManager == null || _gameManager.State == GameState.Playing;
            bool isTouchPlatform = Application.isMobilePlatform ||
                                   Touchscreen.current != null ||
                                   (_gameManager != null && _gameManager.Input != null && _gameManager.Input.ActiveDevice == InputDeviceKind.Touch) ||
                                   _alwaysShowInEditorForPreview;

            bool shouldShow = isPlaying && isTouchPlatform;
            if (_controlsGroup.activeSelf != shouldShow)
            {
                if (!shouldShow)
                {
                    ReleaseAll();
                }

                _controlsGroup.SetActive(shouldShow);
            }
        }

        public void ReleaseAll()
        {
            if (_joystick != null)
            {
                _joystick.ResetStick();
            }

            if (_buttons != null)
            {
                for (int i = 0; i < _buttons.Length; i++)
                {
                    if (_buttons[i] != null)
                    {
                        _buttons[i].Release();
                    }
                }
            }

            if (_gameManager != null && _gameManager.Input != null)
            {
                _gameManager.Input.ClearTouchState();
            }
        }
    }
}
