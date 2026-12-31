using HamsterEscape.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HamsterEscape.UI
{
    /// <summary>
    /// Multi-touch virtual joystick for Android/iOS landscape play.
    /// Tracks a single pointerId so the right thumb can simultaneously press Jump/Chew/Interact.
    /// Feeds InputReader.SetTouchMove without touching gameplay scripts.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform _handle;
        [SerializeField] private float _maxRadius = 86f;
        [SerializeField] private float _deadzone = 0.12f;

        private RectTransform _baseRect;
        private int _activePointerId = -1;
        private bool _hasPointer;
        private InputReader _input;

        public Vector2 Value { get; private set; }
        public bool IsActive => _hasPointer;

        public void Configure(RectTransform handle, float maxRadius = 86f, float deadzone = 0.12f)
        {
            _handle = handle;
            _maxRadius = maxRadius;
            _deadzone = deadzone;
        }

        private void Awake()
        {
            _baseRect = GetComponent<RectTransform>();
        }

        private void OnDisable()
        {
            ResetStick();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ResetStick();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_hasPointer)
            {
                return;
            }

            _hasPointer = true;
            _activePointerId = eventData.pointerId;
            ResolveInput();
            UpdateStick(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_hasPointer || eventData.pointerId != _activePointerId)
            {
                return;
            }

            UpdateStick(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_hasPointer || eventData.pointerId != _activePointerId)
            {
                return;
            }

            ResetStick();
        }

        public void ResetStick()
        {
            _hasPointer = false;
            _activePointerId = -1;
            Value = Vector2.zero;

            if (_handle != null)
            {
                _handle.anchoredPosition = Vector2.zero;
            }

            if (_input != null)
            {
                _input.SetTouchMove(Vector2.zero);
            }
            else if (GameManager.Instance != null && GameManager.Instance.Input != null)
            {
                GameManager.Instance.Input.SetTouchMove(Vector2.zero);
            }
        }

        private void UpdateStick(PointerEventData eventData)
        {
            if (_baseRect == null && !TryGetComponent(out _baseRect))
            {
                return;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _baseRect, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            {
                return;
            }

            float radius = Mathf.Max(16f, _maxRadius);
            Vector2 clamped = Vector2.ClampMagnitude(localPoint, radius);
            if (_handle != null)
            {
                _handle.anchoredPosition = clamped;
            }

            Vector2 normalized = clamped / radius;
            if (normalized.magnitude < _deadzone)
            {
                normalized = Vector2.zero;
            }

            Value = normalized;
            ResolveInput();
            if (_input != null)
            {
                _input.SetTouchMove(normalized);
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
