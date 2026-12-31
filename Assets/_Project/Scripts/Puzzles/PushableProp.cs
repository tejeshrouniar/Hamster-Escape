using UnityEngine;

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// Smooth, tactile hamster-scale pushable prop (Cork, Glass Marble, Soda Cap, Eraser,
    /// Sunflower Seed, Jam-Jar Lid, Foam Sponge, Sugar Cube) with momentum glide, friction damping,
    /// wobble tilt (preserving raw -90 deg X FBX roots), dust trail &amp; slide audio cooldown.
    /// Snaps &amp; locks cleanly inside SocketTrigger.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class PushableProp : MonoBehaviour
    {
        [SerializeField] private string _propTag = "Cork";
        [SerializeField] private float _pushSpeed = 2.65f;
        [SerializeField] private float _frictionDamping = 6.8f;
        [SerializeField] private bool _lockWhenSocketed = true;
        [SerializeField] private GameObject _glowIndicator;
        [SerializeField] private ParticleSystem _pushDust;
        [SerializeField] private AudioClip _slideClip;

        private readonly RaycastHit[] _hits = new RaycastHit[12];
        private Collider _collider;
        private bool _isLocked;
        private Vector3 _spawnPos;
        private Quaternion _baseLocalRot = Quaternion.identity;
        private bool _baseRotCached;
        private Vector3 _velocity;
        private Vector3 _wobbleAxis = Vector3.right;
        private float _wobbleTilt;
        private float _dustCooldown;
        private float _slideCooldown;

        public string PropTag => _propTag;
        public bool IsLocked => _isLocked;

        public void Configure(
            string propTag, float pushSpeed = 2.65f, GameObject glowIndicator = null,
            bool lockWhenSocketed = true, ParticleSystem pushDust = null, AudioClip slideClip = null)
        {
            _propTag = propTag;
            _pushSpeed = pushSpeed;
            _glowIndicator = glowIndicator;
            _lockWhenSocketed = lockWhenSocketed;
            if (pushDust != null) _pushDust = pushDust;
            if (slideClip != null) _slideClip = slideClip;
            _spawnPos = transform.position;
            if (_collider == null) TryGetComponent(out _collider);
            CacheBaseRot();
        }

        public void ConfigureVfx(ParticleSystem pushDust = null, AudioClip slideClip = null)
        {
            _pushDust = pushDust;
            _slideClip = slideClip;
        }

        private void Awake()
        {
            _spawnPos = transform.position;
            TryGetComponent(out _collider);
            CacheBaseRot();
        }

        private void CacheBaseRot()
        {
            if (_baseRotCached) return;
            _baseLocalRot = transform.localRotation;
            _baseRotCached = true;
        }

        public void TryPush(Vector3 moveDir, float dt)
        {
            if (_isLocked || dt <= 0f) return;
            moveDir.y = 0f;
            if (moveDir.sqrMagnitude < 0.01f) return;
            moveDir.Normalize();

            Vector3 targetVel = moveDir * _pushSpeed;
            _velocity = Vector3.Lerp(_velocity, targetVel, 1f - Mathf.Exp(-14f * dt));
            _wobbleAxis = Vector3.Cross(Vector3.up, moveDir).normalized;
            if (_wobbleAxis.sqrMagnitude < 0.01f) _wobbleAxis = Vector3.right;
            _wobbleTilt = Mathf.Lerp(_wobbleTilt, 5.0f, 1f - Mathf.Exp(-12f * dt));

            if (_pushDust != null && _dustCooldown <= 0f)
            {
                _dustCooldown = 0.09f;
                _pushDust.Emit(2);
            }

            if (_slideClip != null && _slideCooldown <= 0f)
            {
                _slideCooldown = 0.28f;
                AudioSource.PlayClipAtPoint(_slideClip, transform.position, 0.34f);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || Time.timeScale <= 0f) return;

            if (_dustCooldown > 0f) _dustCooldown -= dt;
            if (_slideCooldown > 0f) _slideCooldown -= dt;

            if (!_isLocked && _velocity.sqrMagnitude > 0.0004f)
            {
                Vector3 step = _velocity * dt;
                if (CanMoveStep(step))
                {
                    transform.position += step;
                }
                else
                {
                    _velocity = Vector3.zero;
                }

                _velocity *= Mathf.Exp(-_frictionDamping * dt);
                if (_velocity.sqrMagnitude < 0.0004f) _velocity = Vector3.zero;
            }

            if (_baseRotCached && (_wobbleTilt > 0.05f || _velocity.sqrMagnitude > 0.0004f))
            {
                float wobble = _wobbleTilt * Mathf.Sin(Time.time * 16f);
                transform.localRotation = Quaternion.AngleAxis(wobble, _wobbleAxis) * _baseLocalRot;
                _wobbleTilt = Mathf.Lerp(_wobbleTilt, 0f, 1f - Mathf.Exp(-10f * dt));
                if (_wobbleTilt <= 0.05f)
                {
                    _wobbleTilt = 0f;
                    transform.localRotation = _baseLocalRot;
                }
            }
        }

        private bool CanMoveStep(Vector3 step)
        {
            float dist = step.magnitude;
            if (dist < 0.0001f) return false;
            Vector3 moveDir = step / dist;

            if (_collider == null) TryGetComponent(out _collider);
            if (_collider == null) return true;

            Bounds b = _collider.bounds;
            Vector3 half = new Vector3(
                Mathf.Max(0.10f, b.extents.x * 0.85f),
                Mathf.Max(0.06f, b.extents.y * 0.55f),
                Mathf.Max(0.10f, b.extents.z * 0.85f));
            Vector3 origin = b.center + Vector3.up * 0.06f;

            int n = Physics.BoxCastNonAlloc(origin, half, moveDir, _hits, Quaternion.identity, dist + 0.06f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider hc = _hits[i].collider;
                if (hc == null) continue;
                Transform ht = hc.transform;
                if (ht == transform || ht.IsChildOf(transform)) continue;
                if (ht.GetComponent<GameSystems.SqueakPlayer>() != null) continue;
                // Ignore very flat floor decals / steps < 0.08m high
                if (hc.bounds.max.y <= b.min.y + 0.08f) continue;
                return false;
            }

            return true;
        }

        public void SnapAndLock(Vector3 worldPos)
        {
            transform.position = worldPos;
            _velocity = Vector3.zero;
            _wobbleTilt = 0f;
            if (_baseRotCached) transform.localRotation = _baseLocalRot;
            if (_lockWhenSocketed) _isLocked = true;
            if (_glowIndicator != null) _glowIndicator.SetActive(false);
            if (_pushDust != null) _pushDust.Emit(8);
            Core.MobilePerformanceBootstrap.TriggerHaptic(false);
        }

        public void ResetToSpawn()
        {
            _isLocked = false;
            _velocity = Vector3.zero;
            _wobbleTilt = 0f;
            if (_baseRotCached) transform.localRotation = _baseLocalRot;
            transform.position = _spawnPos;
            if (_glowIndicator != null) _glowIndicator.SetActive(true);
        }
    }
}
