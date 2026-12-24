using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HamsterEscape
{
    /// <summary>Press-and-hold pointer button for Jump / Interact touch controls (supports mouse for editor testing).</summary>
    public class TouchHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private bool _held;
        private int _pointerId = int.MinValue;

        public event Action Pressed;
        public event Action Released;
        public bool IsHeld => _held;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_held) return;
            _held = true;
            _pointerId = eventData.pointerId;
            Pressed?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_held || eventData.pointerId != _pointerId) return;
            ReleaseInternal();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_held && eventData.pointerId == _pointerId)
                ReleaseInternal();
        }

        public void ForceRelease()
        {
            if (_held) ReleaseInternal();
        }

        private void OnDisable()
        {
            if (_held) ReleaseInternal();
        }

        private void ReleaseInternal()
        {
            _held = false;
            _pointerId = int.MinValue;
            Released?.Invoke();
        }
    }
}
