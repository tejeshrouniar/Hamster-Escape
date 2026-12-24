using UnityEngine;

namespace HamsterEscape.Level
{
    /// <summary>
    /// Subtle horizontal/vertical parallax relative to the main camera for 2.5D diorama depth (T-201).
    /// </summary>
    public sealed class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private Vector2 _factor = new Vector2(0.15f, 0.05f);

        private Vector3 _originPosition;
        private Vector3 _originCameraPosition;

        private void Start()
        {
            if (_cameraTransform == null && Camera.main != null)
            {
                _cameraTransform = Camera.main.transform;
            }

            _originPosition = transform.position;
            _originCameraPosition = _cameraTransform != null ? _cameraTransform.position : Vector3.zero;
        }

        private void LateUpdate()
        {
            if (_cameraTransform == null)
            {
                return;
            }

            Vector3 delta = _cameraTransform.position - _originCameraPosition;
            transform.position = new Vector3(
                _originPosition.x + delta.x * _factor.x,
                _originPosition.y + delta.y * _factor.y,
                _originPosition.z);
        }
    }
}
