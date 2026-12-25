using HamsterEscape.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HamsterEscape.UI
{
    /// <summary>
    /// Multi-touch on-screen button wired to InputReader's touch bridge.
    /// Supports hold semantics for Chew and Jump, and single-press pulses for Interact and Pause.
    /// </summary>
    public sealed class TouchActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public enum ActionKind
        {
            Jump = 0,
            Chew = 1,
            Interact = 2,
            Pause = 3
        }

        [SerializeField] private ActionKind _action = ActionKind.Chew;
        [SerializeField] private Image _background;
        [SerializeField] private Color _normalColor = new Color(0.96f, 0.77f, 0.27f, 0.88f);
        [SerializeField] private Color _pressedColor = new Color(0.78f, 0.58f, 0.10f, 0.98f);
        [SerializeField] private float _pressedScale = 0.92f;

        private InputReader _input;
        private int _activePointerId = -1;
        private bool _isPressed;

        public void Configure(ActionKind action, Image background, Color normalColor, Color pressedColor)
        {
            _action = action;
            _background = background;
            _normalColor = normalColor;
            _pressedColor = pressedColor;
            ApplyVisual(false);
        }

        private void OnDisable()
        {
            Release();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_isPressed)
            {
                return;
            }

            _isPressed = true;
            _activePointerId = eventData.pointerId;
            ApplyVisual(true);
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
            if (!_isPressed || eventData.pointerId != _activePointerId)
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
            transform.localScale = pressed ? Vector3.one * _pressedScale : Vector3.one;
            if (_background != null)
            {
                _background.color = pressed ? _pressedColor : _normalColor;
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
