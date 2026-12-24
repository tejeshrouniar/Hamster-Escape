using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HamsterEscape
{
    /// <summary>
    /// Pointer-driven virtual joystick (touch or mouse). Outputs a dead-zoned Vector2 in [-1, 1];
    /// the hamster uses the X component. Implements pointer handlers directly so it works with
    /// InputSystemUIInputModule multi-touch pointers.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField, Range(0.01f, 0.9f)] private float deadZone = 0.12f;

        private int _pointerId = int.MinValue;

        public event Action<Vector2> ValueChanged;
        public Vector2 Value { get; private set; } = Vector2.zero;
        public bool IsHeld => _pointerId != int.MinValue;

        public void Configure(RectTransform baseRect, RectTransform handleRect, float deadZoneValue = 0.12f)
        {
            background = baseRect;
            handle = handleRect;
            deadZone = deadZoneValue;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId != int.MinValue) return;
            _pointerId = eventData.pointerId;
            UpdateFromPointer(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            UpdateFromPointer(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            ResetStick();
        }

        private void UpdateFromPointer(PointerEventData eventData)
        {
            RectTransform baseRect = background != null ? background : (RectTransform)transform;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(baseRect, eventData.position, eventData.pressEventCamera, out local))
                return;

            float baseRadius = Mathf.Min(baseRect.rect.width, baseRect.rect.height) * 0.5f;
            float handleRadius = handle != null ? Mathf.Min(handle.rect.width, handle.rect.height) * 0.5f : 0f;
            float maxRadius = Mathf.Max(1f, baseRadius - handleRadius * 0.55f);

            Vector2 offset = Vector2.ClampMagnitude(local, maxRadius);
            if (handle != null)
                handle.anchoredPosition = offset;

            Vector2 raw = offset / maxRadius;
            float magnitude = raw.magnitude;
            Vector2 output = magnitude < deadZone
                ? Vector2.zero
                : raw.normalized * Mathf.InverseLerp(deadZone, 1f, magnitude);

            if ((output - Value).sqrMagnitude > 0.000001f)
            {
                Value = output;
                ValueChanged?.Invoke(Value);
            }
        }

        public void ResetStick()
        {
            _pointerId = int.MinValue;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
            if (Value != Vector2.zero)
            {
                Value = Vector2.zero;
                ValueChanged?.Invoke(Value);
            }
        }

        private void OnDisable()
        {
            ResetStick();
        }
    }
}
