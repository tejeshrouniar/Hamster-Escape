using System;
using HamsterEscape.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HamsterEscape.UI
{
    /// <summary>
    /// Multi-touch on-screen button wired to InputReader's touch bridge and direct HUD polling.
    /// Supports hold semantics for Chew/Jump/Sprint/Launch, optional Toggle mode (e.g. Sneak),
    /// and single-frame pulse consumption via ConsumePress().
    /// </summary>
    public sealed class TouchActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public enum ActionKind
        {
            Jump = 0,
            Chew = 1,
            Interact = 2,
            Pause = 3,
            Sneak = 4,
            Sprint = 5,
            Launch = 6
        }

        [SerializeField] private ActionKind _action = ActionKind.Chew;
        [SerializeField] private Image _background;
        [SerializeField] private Color _normalColor = new Color(0.96f, 0.77f, 0.27f, 0.88f);
        [SerializeField] private Color _pressedColor = new Color(0.78f, 0.58f, 0.10f, 0.98f);
        [SerializeField] private Color _toggledColor = new Color(0.28f, 0.85f, 0.42f, 0.96f);
        [SerializeField] private float _pressedScale = 0.90f;
        [SerializeField] private bool _toggleMode;
        [SerializeField] private bool _releaseOnExit;
        [SerializeField] private AudioClip _tapClip;
        [SerializeField] private AudioSource _tapSource;

        private InputReader _input;
        private int _activePointerId = -1;
        private bool _isPressed;
        private bool _isToggled;
        private bool _pressQueued;
        private bool _highlightPulse;
        private float _scaleValue = 1f;
        private float _scaleVel;

        public event Action<TouchActionButton> Pressed;
        public event Action<TouchActionButton> Released;

        public ActionKind Kind => _action;
        public bool IsHeld => _isPressed;
        public bool IsToggled => _isToggled;
        public bool IsActive => _toggleMode ? _isToggled : _isPressed;
        public bool ToggleMode
        {
            get => _toggleMode;
            set
            {
                _toggleMode = value;
                ApplyVisual(_isPressed);
            }
        }

        public void Configure(
            ActionKind action,
            Image background,
            Color normalColor,
            Color pressedColor,
            bool toggleMode = false,
            Color? toggledColor = null,
            AudioClip tapClip = null,
            AudioSource tapSource = null)
        {
            _action = action;
            _background = background;
            _normalColor = normalColor;
            _pressedColor = pressedColor;
            _toggleMode = toggleMode;
            if (toggledColor.HasValue)
            {
                _toggledColor = toggledColor.Value;
            }

            if (tapClip != null) _tapClip = tapClip;
            if (tapSource != null) _tapSource = tapSource;

            ApplyVisual(false);
        }

        public void SetTapClip(AudioClip tapClip, AudioSource tapSource = null)
        {
            _tapClip = tapClip;
            if (tapSource != null) _tapSource = tapSource;
        }

        public void SetHighlightPulse(bool active)
        {
            _highlightPulse = active;
        }

        public bool ConsumePress()
        {
            if (!_pressQueued)
            {
                return false;
            }

            _pressQueued = false;
            return true;
        }

        public void SetToggled(bool toggled)
        {
            _isToggled = toggled;
            ApplyVisual(_isPressed);
        }

        public void ResetState()
        {
            _isToggled = false;
            _highlightPulse = false;
            _pressQueued = false;
            _scaleValue = 1f;
            _scaleVel = 0f;
            transform.localScale = Vector3.one;
            Release();
            ApplyVisual(false);
        }

        private void OnDisable()
        {
            _pressQueued = false;
            _highlightPulse = false;
            _scaleValue = 1f;
            _scaleVel = 0f;
            transform.localScale = Vector3.one;
            Release();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                _pressQueued = false;
                Release();
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;
            if (dt > 0.05f) dt = 0.05f;

            float pulse = (_highlightPulse && !_isPressed) ? (1f + Mathf.Sin(Time.unscaledTime * 8.5f) * 0.065f) : 1f;
            float targetScale = _isPressed ? _pressedScale : pulse;

            // Snappy spring-damped scale animation (~100ms bounce back!).
            const float stiffness = 320f;
            const float damping = 24f;
            _scaleVel += (-stiffness * (_scaleValue - targetScale) - damping * _scaleVel) * dt;
            _scaleValue = Mathf.Clamp(_scaleValue + _scaleVel * dt, 0.78f, 1.18f);
            transform.localScale = Vector3.one * _scaleValue;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_isPressed)
            {
                return;
            }

            _isPressed = true;
            _activePointerId = eventData.pointerId;
            _pressQueued = true;
            _scaleVel = -2.2f;

            if (_toggleMode)
            {
                _isToggled = !_isToggled;
            }

            ApplyVisual(true);
            PlayTapSound();
            Core.MobilePerformanceBootstrap.TriggerHaptic(false);
            Pressed?.Invoke(this);
            ResolveInput();

            if (_input == null)
            {
                return;
            }

            switch (_action)
            {
                case ActionKind.Jump:
                    _input.SetTouchJump(true);
                    break;
                case ActionKind.Chew:
                    _input.SetTouchChew(true);
                    break;
                case ActionKind.Interact:
                case ActionKind.Launch:
                    _input.SetTouchInteract();
                    break;
                case ActionKind.Pause:
                    _input.SetTouchPause();
                    break;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_isPressed || eventData.pointerId != _activePointerId)
            {
                return;
            }

            Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!_releaseOnExit || !_isPressed || eventData.pointerId != _activePointerId)
            {
                return;
            }

            Release();
        }

        public void Release()
        {
            if (!_isPressed)
            {
                return;
            }

            _isPressed = false;
            _activePointerId = -1;
            ApplyVisual(false);
            Released?.Invoke(this);

            ResolveInput();
            if (_input != null)
            {
                if (_action == ActionKind.Jump)
                {
                    _input.SetTouchJump(false);
                }
                else if (_action == ActionKind.Chew)
                {
                    _input.SetTouchChew(false);
                }
            }
        }

        private void ApplyVisual(bool pressed)
        {
            if (_background != null)
            {
                if (pressed)
                {
                    _background.color = _pressedColor;
                }
                else if (_toggleMode && _isToggled)
                {
                    _background.color = _toggledColor;
                }
                else
                {
                    _background.color = _normalColor;
                }
            }
        }

        private void PlayTapSound()
        {
            if (_tapSource != null && _tapClip != null)
            {
                _tapSource.PlayOneShot(_tapClip, 0.55f);
            }
        }

        private void ResolveInput()
        {
            if (_input == null && GameManager.Instance != null)
            {
                _input = GameManager.Instance.Input;
            }
        }
    }
}
