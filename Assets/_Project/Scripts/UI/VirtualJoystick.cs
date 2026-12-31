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
        [SerializeField] private Image _baseRing;
        [SerializeField] private float _maxRadius = 86f;
        [SerializeField] private float _deadzone = 0.12f;

        private RectTransform _baseRect;
        private Color _baseRingColor = Color.white;
        private bool _ringColorCached;
        private int _activePointerId = -1;
        private bool _hasPointer;
        private Vector2 _targetHandlePos;
        private InputReader _input;

        public Vector2 Value { get; private set; }
        public bool IsActive => _hasPointer;

        public void Configure(RectTransform handle, float maxRadius = 86f, float deadzone = 0.12f, Image baseRing = null)
        {
            _handle = handle;
            _maxRadius = maxRadius;
            _deadzone = deadzone;
            if (baseRing != null)
            {
                _baseRing = baseRing;
                _baseRingColor = _baseRing.color;
                _ringColorCached = true;
            }
        }

        private void Awake()
        {
            _baseRect = GetComponent<RectTransform>();
            if (_baseRing == null) TryGetComponent(out _baseRing);
            if (_baseRing != null && !_ringColorCached)
            {
                _baseRingColor = _baseRing.color;
                _ringColorCached = true;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            if (!_hasPointer && _handle != null && _handle.anchoredPosition.sqrMagnitude > 0.25f)
            {
                _handle.anchoredPosition = Vector2.Lerp(_handle.anchoredPosition, Vector2.zero, 1f - Mathf.Exp(-22f * dt));
                if (_handle.anchoredPosition.sqrMagnitude <= 0.25f)
                {
                    _handle.anchoredPosition = Vector2.zero;
                }
            }

            if (_baseRing != null && _ringColorCached)
            {
                Color targetCol = _hasPointer
                    ? new Color(
                        Mathf.Min(1f, _baseRingColor.r * 1.25f + 0.08f),
                        Mathf.Min(1f, _baseRingColor.g * 1.25f + 0.08f),
                        Mathf.Min(1f, _baseRingColor.b * 1.25f + 0.08f),
                        Mathf.Clamp01(_baseRingColor.a + 0.24f))
                    : _baseRingColor;
                _baseRing.color = Color.Lerp(_baseRing.color, targetCol, 1f - Mathf.Exp(-14f * dt));
            }

            float targetRingScale = _hasPointer ? 1.055f : 1f;
            float nextScale = Mathf.Lerp(transform.localScale.x, targetRingScale, 1f - Mathf.Exp(-14f * dt));
            transform.localScale = Vector3.one * nextScale;
        }

        private void OnDisable()
        {
            ResetStick();
            if (_handle != null) _handle.anchoredPosition = Vector2.zero;
            transform.localScale = Vector3.one;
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
            _targetHandlePos = Vector2.zero;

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
            _targetHandlePos = clamped;
            if (_handle != null)
            {
                _handle.anchoredPosition = _targetHandlePos;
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
