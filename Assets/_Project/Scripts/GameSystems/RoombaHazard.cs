using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Sweeping floor patrol hazard: moves collider + mesh along local X with the red front
    /// visor (+Z travel dir) always leading forward, flinging Pip smoothly with physics knockback,
    /// spin recoil, and optional exhaust dust puff trail.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class RoombaHazard : MonoBehaviour
    {
        [SerializeField] private float _amplitude = 2.0f;
        [SerializeField] private float _cycleSeconds = 4.5f;
        [SerializeField] private float _knockbackForce = 7.4f;
        [SerializeField] private float _knockbackLift = 3.2f;
        [SerializeField] private float _bumpCooldown = 0.6f;
        [SerializeField] private AudioClip _bonkClip;
        [SerializeField] private Transform _bumpLight;
        [SerializeField] private ParticleSystem _exhaustDust;

        private Vector3 _baseLocalPos;
        private Vector3 _baseLocalScale = Vector3.one;
        private Quaternion _baseLocalRot = Quaternion.identity;
        private float _cooldownUntil;
        private float _recoilTimer;
        private float _exhaustTimer;
        private SqueakCameraRig _cam;
        private GoreVfxPool _vfx;

        public void Configure(float amplitude = 2.0f, float cycleSeconds = 4.5f, AudioClip bonkClip = null, ParticleSystem exhaustDust = null)
        {
            _amplitude = amplitude;
            _cycleSeconds = Mathf.Max(1.0f, cycleSeconds);
            _bonkClip = bonkClip;
            if (exhaustDust != null) _exhaustDust = exhaustDust;
            _baseLocalPos = transform.localPosition;
            _baseLocalScale = transform.localScale;
            _baseLocalRot = transform.localRotation;
        }

        private void Awake()
        {
            _baseLocalPos = transform.localPosition;
            _baseLocalScale = transform.localScale;
            _baseLocalRot = transform.localRotation;
            GetComponent<Collider>().isTrigger = true;
            _cam = FindAnyObjectByType<SqueakCameraRig>();
            _vfx = FindAnyObjectByType<GoreVfxPool>();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (Time.timeScale <= 0f || dt <= 0f) return;

            float t = Mathf.Repeat(Time.time / Mathf.Max(1.0f, _cycleSeconds), 1f);
            float wave = Mathf.Sin(t * Mathf.PI * 2f);
            float dir = Mathf.Cos(t * Mathf.PI * 2f);
            transform.localPosition = _baseLocalPos + Vector3.right * (wave * _amplitude);

            float recoilSpin = 0f;
            float bumpSquash = 0f;
            if (_recoilTimer > 0f)
            {
                _recoilTimer = Mathf.Max(0f, _recoilTimer - dt);
                float k = _recoilTimer / 0.28f;
                recoilSpin = Mathf.Sin(k * Mathf.PI * 3f) * 28f * k;
                bumpSquash = Mathf.Sin(k * Mathf.PI) * 0.14f;
            }

            // Pre-multiply Y yaw so SM_Roomba_Bot's crimson visor (+Z) leads forward even on raw -90 deg X FBX roots.
            Quaternion targetRot = Quaternion.Euler(0f, (dir >= 0f ? 90f : -90f) + recoilSpin, 0f) * _baseLocalRot;
            transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRot, dt * 10f);
            transform.localScale = new Vector3(
                _baseLocalScale.x * (1f + bumpSquash),
                _baseLocalScale.y * (1f - bumpSquash * 0.65f),
                _baseLocalScale.z * (1f + bumpSquash));

            if (_exhaustDust != null)
            {
                _exhaustTimer -= dt;
                if (_exhaustTimer <= 0f)
                {
                    _exhaustTimer = 0.12f;
                    _exhaustDust.Emit(1);
                }
            }

            if (_bumpLight != null)
            {
                _bumpLight.Rotate(0f, 240f * dt, 0f, Space.Self);
            }
        }

        private void OnTriggerEnter(Collider other) => TryBump(other);
        private void OnTriggerStay(Collider other) => TryBump(other);

        private void TryBump(Collider other)
        {
            if (Time.time < _cooldownUntil || Time.timeScale <= 0f) return;
            if (!other.TryGetComponent(out SqueakPlayer player) || player.IsLocked) return;

            _cooldownUntil = Time.time + _bumpCooldown;
            _recoilTimer = 0.28f;
            Vector3 push = player.transform.position - transform.position;
            push.y = 0f;
            if (push.sqrMagnitude < 0.01f) push = Vector3.back;
            push.Normalize();

            player.ApplyKnockback(push * _knockbackForce + Vector3.up * _knockbackLift);
            if (_bonkClip != null) AudioSource.PlayClipAtPoint(_bonkClip, transform.position, 0.9f);
            if (_exhaustDust != null) _exhaustDust.Emit(8);
            _cam?.AddShake(0.24f, 0.28f);
            _vfx?.SpawnSparks(player.transform.position + Vector3.up * 0.2f, 8);
            Core.MobilePerformanceBootstrap.TriggerHaptic(true);
        }
    }
}
