using UnityEngine;

namespace HamsterEscape.Data
{
    [CreateAssetMenu(fileName = "CameraConfig", menuName = "Hamster Escape/Data/Camera Config")]
    public sealed class CameraConfig : ScriptableObject
    {
        [Header("3D Overhead Pet-Box Camera")]
        [SerializeField] private bool _usePerspective25D = true;
        [SerializeField] private float _fieldOfView = 38f;
        [SerializeField] private float _orthographicSize = 3.6f;
        [SerializeField] private float _lookAheadDistance = 0.65f;
        [SerializeField] private float _lookAheadSmoothTime = 0.22f;
        [SerializeField] private float _horizontalSmoothTime = 0.14f;
        [SerializeField] private float _verticalSmoothTime = 0.14f;
        [SerializeField] private float _cameraYOffset = -3.6f;
        [SerializeField] private float _cameraZ = -6.2f;
        [SerializeField] private float _lookPitchDegrees = -30f;
        [SerializeField] private float _defaultShakeIntensity = 0.12f;
        [SerializeField] private float _defaultShakeDuration = 0.14f;

        public bool UsePerspective25D => _usePerspective25D;
        public float FieldOfView => _fieldOfView;
        public float OrthographicSize => _orthographicSize;
        public float LookAheadDistance => _lookAheadDistance;
        public float LookAheadSmoothTime => _lookAheadSmoothTime;
        public float HorizontalSmoothTime => _horizontalSmoothTime;
        public float VerticalSmoothTime => _verticalSmoothTime;
        public float CameraYOffset => _cameraYOffset;
        public float CameraZ => _cameraZ;
        public float LookPitchDegrees => _lookPitchDegrees;
        public float DefaultShakeIntensity => _defaultShakeIntensity;
        public float DefaultShakeDuration => _defaultShakeDuration;
    }
}
