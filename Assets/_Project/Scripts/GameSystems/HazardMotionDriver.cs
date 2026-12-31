using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Deterministic zero-AI motion driver attached to reusable Hazard &amp; Prop prefabs
    /// (blender pulse spin, ceiling fan spin, Roomba patrol sweep, spark flicker, mouse trap snap, hover bob).
    /// </summary>
    public sealed class HazardMotionDriver : MonoBehaviour
    {
        public enum MotionKind
        {
            None = 0,
            FanSpinContinuous = 1,
            BlenderPulseSpin = 2,
            RoombaPatrolX = 3,
            SparkPulse = 4,
            MouseTrapSnapCycle = 5,
            HoverBob = 6
        }

        [SerializeField] private MotionKind _kind = MotionKind.FanSpinContinuous;
        [SerializeField] private float _speed = 240f;
        [SerializeField] private float _amplitude = 1.6f;
        [SerializeField] private float _cycleSeconds = 4.0f;
        [SerializeField] private GameObject _pulseVisual;
        [SerializeField] private Light _pulseLight;

        private Vector3 _baseLocalPos;
        private Quaternion _baseLocalRot;

        public void Configure(
            MotionKind kind, float speed = 240f, float amplitude = 1.6f,
            float cycleSeconds = 4.0f, GameObject pulseVisual = null, Light pulseLight = null)
        {
            _kind = kind;
            _speed = speed;
            _amplitude = amplitude;
            _cycleSeconds = Mathf.Max(0.4f, cycleSeconds);
            _pulseVisual = pulseVisual;
            _pulseLight = pulseLight;
            _baseLocalPos = transform.localPosition;
            _baseLocalRot = transform.localRotation;
        }

        private void Awake()
        {
            _baseLocalPos = transform.localPosition;
            _baseLocalRot = transform.localRotation;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            float t = Mathf.Repeat(Time.time / Mathf.Max(0.4f, _cycleSeconds), 1f);

            switch (_kind)
            {
                case MotionKind.FanSpinContinuous:
                    transform.Rotate(Vector3.up, _speed * Time.deltaTime, Space.Self);
                    break;

                case MotionKind.BlenderPulseSpin:
                {
                    bool pulsing = t >= 0.55f && t <= 0.88f;
                    transform.Rotate(Vector3.up, (pulsing ? _speed : _speed * 0.08f) * Time.deltaTime, Space.Self);
                    if (_pulseVisual != null) _pulseVisual.SetActive(pulsing);
                    if (_pulseLight != null) _pulseLight.intensity = pulsing ? 10f : 1.5f;
                    break;
                }

                case MotionKind.RoombaPatrolX:
                {
                    float wave = Mathf.Sin(t * Mathf.PI * 2f);
                    transform.localPosition = _baseLocalPos + Vector3.right * (wave * _amplitude);
                    transform.localRotation = _baseLocalRot * Quaternion.Euler(0f, Mathf.Cos(t * Mathf.PI * 2f) >= 0f ? 90f : -90f, 0f);
                    break;
                }

                case MotionKind.SparkPulse:
                {
                    bool on = Mathf.Sin(Time.time * 24f) > 0.35f && t > 0.45f;
                    if (_pulseVisual != null) _pulseVisual.SetActive(on);
                    if (_pulseLight != null) _pulseLight.intensity = on ? 14f : 0.6f;
                    break;
                }

                case MotionKind.MouseTrapSnapCycle:
                {
                    float angle = t < 0.72f ? 0f : (t < 0.78f ? Mathf.Lerp(0f, -155f, (t - 0.72f) / 0.06f) : Mathf.Lerp(-155f, 0f, (t - 0.78f) / 0.22f));
                    transform.localRotation = _baseLocalRot * Quaternion.Euler(angle, 0f, 0f);
                    break;
                }

                case MotionKind.HoverBob:
                    transform.localPosition = _baseLocalPos + Vector3.up * (Mathf.Sin(t * Mathf.PI * 2f) * _amplitude);
                    break;
            }
        }
    }
}
