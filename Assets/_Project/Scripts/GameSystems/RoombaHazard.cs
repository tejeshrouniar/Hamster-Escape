using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Sweeping floor patrol hazard: moves collider + mesh along local X with the red front
    /// visor (+Z travel dir) always leading forward, knocking Kittu away reliably with cooldown.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class RoombaHazard : MonoBehaviour
    {
        [SerializeField] private float _amplitude = 2.0f;
        [SerializeField] private float _cycleSeconds = 4.5f;
        [SerializeField] private float _knockbackDist = 1.6f;
        [SerializeField] private float _bumpCooldown = 0.6f;
        [SerializeField] private AudioClip _bonkClip;
        [SerializeField] private Transform _bumpLight;

        private Vector3 _baseLocalPos;
        private Quaternion _baseLocalRot = Quaternion.identity;
        private float _cooldownUntil;
        private SqueakCameraRig _cam;
        private GoreVfxPool _vfx;

        public void Configure(float amplitude = 2.0f, float cycleSeconds = 4.5f, AudioClip bonkClip = null)
        {
            _amplitude = amplitude;
            _cycleSeconds = Mathf.Max(1.0f, cycleSeconds);
            _bonkClip = bonkClip;
            _baseLocalPos = transform.localPosition;
            _baseLocalRot = transform.localRotation;
        }

        private void Awake()
        {
            _baseLocalPos = transform.localPosition;
            _baseLocalRot = transform.localRotation;
            GetComponent<Collider>().isTrigger = true;
            _cam = FindAnyObjectByType<SqueakCameraRig>();
            _vfx = FindAnyObjectByType<GoreVfxPool>();
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            float t = Mathf.Repeat(Time.time / Mathf.Max(1.0f, _cycleSeconds), 1f);
            float wave = Mathf.Sin(t * Mathf.PI * 2f);
            float dir = Mathf.Cos(t * Mathf.PI * 2f);
            transform.localPosition = _baseLocalPos + Vector3.right * (wave * _amplitude);

            // Pre-multiply Y yaw so SM_Roomba_Bot's crimson visor (+Z) leads forward even on raw -90 deg X FBX roots.
            Quaternion targetRot = Quaternion.Euler(0f, dir >= 0f ? 90f : -90f, 0f) * _baseLocalRot;
            transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRot, Time.deltaTime * 10f);

            if (_bumpLight != null)
            {
                _bumpLight.Rotate(0f, 240f * Time.deltaTime, 0f, Space.Self);
            }
        }

        private void OnTriggerEnter(Collider other) => TryBump(other);
        private void OnTriggerStay(Collider other) => TryBump(other);

        private void TryBump(Collider other)
        {
            if (Time.time < _cooldownUntil || Time.timeScale <= 0f) return;
            if (!other.TryGetComponent(out SqueakPlayer player) || player.IsLocked) return;

            _cooldownUntil = Time.time + _bumpCooldown;
            Vector3 push = player.transform.position - transform.position;
            push.y = 0f;
            if (push.sqrMagnitude < 0.01f) push = Vector3.back;
            push.Normalize();

            if (player.TryGetComponent(out CharacterController cc))
            {
                cc.Move((push * _knockbackDist) + Vector3.up * 0.25f);
            }

            if (_bonkClip != null) AudioSource.PlayClipAtPoint(_bonkClip, transform.position, 0.9f);
            _cam?.AddShake(0.24f, 0.28f);
            _vfx?.SpawnSparks(player.transform.position + Vector3.up * 0.2f, 8);
        }
    }
}
