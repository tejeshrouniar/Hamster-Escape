using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Pushable sunflower-seed / sponge stepping block (GlueTrap bridge!) with momentum glide,
    /// friction damping, wobble tilt (preserving raw -90 deg X FBX roots), dust trail &amp; slide audio.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class SqueakPushable : MonoBehaviour
    {
        [SerializeField] private float _pushSpeed = 2.8f;
        [SerializeField] private float _frictionDamping = 6.5f;
        [SerializeField] private GlueTrap[] _nearbyGlueTraps;
        [SerializeField] private GameObject _pushGlowRim;
        [SerializeField] private AudioClip _snapClip;
        [SerializeField] private ParticleSystem _pushDust;
        [SerializeField] private AudioClip _slideClip;

        private readonly RaycastHit[] _hits = new RaycastHit[12];
        private BoxCollider _boxCollider;
        private MeshHighlightFX _highlightFx;
        private Quaternion _baseLocalRot = Quaternion.identity;
        private Vector3 _velocity;
        private Vector3 _wobbleAxis = Vector3.right;
        private float _wobbleTilt;
        private float _dustCooldown;
        private float _slideCooldown;
        private bool _baseRotCached;
        private bool _lockedAsBridge;

        public bool IsLockedAsBridge => _lockedAsBridge;

        public void Configure(
            GlueTrap[] traps, GameObject pushGlowRim = null, AudioClip snapClip = null,
            ParticleSystem pushDust = null, AudioClip slideClip = null)
        {
            _nearbyGlueTraps = traps;
            _pushGlowRim = pushGlowRim;
            _snapClip = snapClip;
            if (pushDust != null) _pushDust = pushDust;
            if (slideClip != null) _slideClip = slideClip;
            if (_boxCollider == null) TryGetComponent(out _boxCollider);
            if (_pushGlowRim != null) _pushGlowRim.TryGetComponent(out _highlightFx);
            if (_highlightFx == null) TryGetComponent(out _highlightFx);
            CacheBaseRot();
        }

        public void ConfigureVfx(ParticleSystem pushDust = null, AudioClip slideClip = null)
        {
            _pushDust = pushDust;
            _slideClip = slideClip;
        }

        private void Awake()
        {
            TryGetComponent(out _boxCollider);
            if (_pushGlowRim != null) _pushGlowRim.TryGetComponent(out _highlightFx);
            if (_highlightFx == null) TryGetComponent(out _highlightFx);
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
            if (_lockedAsBridge || dt <= 0f) return;
            moveDir.y = 0f;
            if (moveDir.sqrMagnitude < 0.01f) return;
            moveDir.Normalize();

            Vector3 targetVel = moveDir * _pushSpeed;
            _velocity = Vector3.Lerp(_velocity, targetVel, 1f - Mathf.Exp(-14f * dt));
            _wobbleAxis = Vector3.Cross(Vector3.up, moveDir).normalized;
            if (_wobbleAxis.sqrMagnitude < 0.01f) _wobbleAxis = Vector3.right;
            _wobbleTilt = Mathf.Lerp(_wobbleTilt, 5.5f, 1f - Mathf.Exp(-12f * dt));

            if (_pushDust != null && _dustCooldown <= 0f)
            {
                _dustCooldown = 0.09f;
                _pushDust.Emit(2);
            }

            if (_slideClip != null && _slideCooldown <= 0f)
            {
                _slideCooldown = 0.28f;
                AudioSource.PlayClipAtPoint(_slideClip, transform.position, 0.35f);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || Time.timeScale <= 0f) return;

            if (_dustCooldown > 0f) _dustCooldown -= dt;
            if (_slideCooldown > 0f) _slideCooldown -= dt;

            if (!_lockedAsBridge && _velocity.sqrMagnitude > 0.0004f)
            {
                Vector3 step = _velocity * dt;
                if (TryMoveStep(step))
                {
                    transform.position += step;
                    CheckGlueSnap();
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

        private bool TryMoveStep(Vector3 step)
        {
            float dist = step.magnitude;
            if (dist < 0.0001f) return false;
            Vector3 moveDir = step / dist;

            if (_boxCollider == null) TryGetComponent(out _boxCollider);

            Vector3 lossy = transform.lossyScale;
            Vector3 absScale = new Vector3(Mathf.Abs(lossy.x), Mathf.Abs(lossy.y), Mathf.Abs(lossy.z));
            Vector3 center = _boxCollider != null
                ? transform.TransformPoint(_boxCollider.center)
                : transform.position + Vector3.up * 0.1f;
            Vector3 worldSize = _boxCollider != null
                ? Vector3.Scale(_boxCollider.size, absScale)
                : new Vector3(absScale.x, 0.2f, absScale.z);
            Vector3 half = new Vector3(
                Mathf.Max(0.05f, worldSize.x * 0.47f),
                Mathf.Max(0.04f, worldSize.y * 0.34f),
                Mathf.Max(0.05f, worldSize.z * 0.47f));
            float bottomY = center.y - worldSize.y * 0.5f;

            int n = Physics.BoxCastNonAlloc(
                center + Vector3.up * 0.04f, half, moveDir, _hits,
                transform.rotation, dist + 0.05f, ~0, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < n; i++)
            {
                Collider hc = _hits[i].collider;
                if (hc == null) continue;
                Transform ht = hc.transform;
                if (ht == transform || ht.IsChildOf(transform)) continue;
                if (ht.GetComponent<SqueakPlayer>() != null) continue;
                if (hc.bounds.max.y <= bottomY + 0.07f) continue;
                return false;
            }

            return true;
        }

        private void CheckGlueSnap()
        {
            if (_nearbyGlueTraps == null) return;
            for (int i = 0; i < _nearbyGlueTraps.Length; i++)
            {
                GlueTrap gt = _nearbyGlueTraps[i];
                if (gt == null || gt.IsBridged) continue;
                float distXZ = Vector2.Distance(
                    new Vector2(transform.position.x, transform.position.z),
                    new Vector2(gt.transform.position.x, gt.transform.position.z));
                if (distXZ <= 1.05f)
                {
                    gt.SetBridged(true);
                    transform.position = new Vector3(gt.transform.position.x, transform.position.y, gt.transform.position.z);
                    _velocity = Vector3.zero;
                    _wobbleTilt = 0f;
                    if (_baseRotCached) transform.localRotation = _baseLocalRot;
                    _lockedAsBridge = true;
                    if (_highlightFx != null) _highlightFx.SetHighlighted(false);
                    else if (_pushGlowRim != null) _pushGlowRim.SetActive(false);
                    if (_pushDust != null) _pushDust.Emit(8);
                    if (_snapClip != null) AudioSource.PlayClipAtPoint(_snapClip, transform.position, 0.85f);
                    Core.MobilePerformanceBootstrap.TriggerHaptic(false);
                    break;
                }
            }
        }
    }
}
