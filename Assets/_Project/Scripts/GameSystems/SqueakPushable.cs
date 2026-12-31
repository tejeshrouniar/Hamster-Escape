using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Pushable sunflower-seed / sponge stepping block (GlueTrap bridge!).
    /// Uses actual world-scaled BoxCollider dimensions for exact obstacle collision checks.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class SqueakPushable : MonoBehaviour
    {
        [SerializeField] private float _pushSpeed = 2.8f;
        [SerializeField] private GlueTrap[] _nearbyGlueTraps;
        [SerializeField] private GameObject _pushGlowRim;
        [SerializeField] private AudioClip _snapClip;

        private readonly RaycastHit[] _hits = new RaycastHit[12];
        private BoxCollider _boxCollider;
        private MeshHighlightFX _highlightFx;
        private bool _lockedAsBridge;

        public bool IsLockedAsBridge => _lockedAsBridge;

        public void Configure(GlueTrap[] traps, GameObject pushGlowRim = null, AudioClip snapClip = null)
        {
            _nearbyGlueTraps = traps;
            _pushGlowRim = pushGlowRim;
            _snapClip = snapClip;
            if (_boxCollider == null) TryGetComponent(out _boxCollider);
            if (_pushGlowRim != null) _pushGlowRim.TryGetComponent(out _highlightFx);
            if (_highlightFx == null) TryGetComponent(out _highlightFx);
        }

        private void Awake()
        {
            TryGetComponent(out _boxCollider);
            if (_pushGlowRim != null) _pushGlowRim.TryGetComponent(out _highlightFx);
            if (_highlightFx == null) TryGetComponent(out _highlightFx);
        }

        public void TryPush(Vector3 moveDir, float dt)
        {
            if (_lockedAsBridge || dt <= 0f) return;
            moveDir.y = 0f;
            if (moveDir.sqrMagnitude < 0.01f) return;
            moveDir.Normalize();

            if (_boxCollider == null) TryGetComponent(out _boxCollider);

            Vector3 step = moveDir * (_pushSpeed * dt);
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
                transform.rotation, step.magnitude + 0.05f, ~0, QueryTriggerInteraction.Ignore);

            bool blocked = false;
            for (int i = 0; i < n; i++)
            {
                Collider hc = _hits[i].collider;
                if (hc == null) continue;
                Transform ht = hc.transform;
                if (ht == transform || ht.IsChildOf(transform)) continue;
                if (ht.GetComponent<SqueakPlayer>() != null) continue;
                if (hc.bounds.max.y <= bottomY + 0.07f) continue;
                blocked = true;
                break;
            }

            if (!blocked) transform.position += step;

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
                    _lockedAsBridge = true;
                    if (_highlightFx != null) _highlightFx.SetHighlighted(false);
                    else if (_pushGlowRim != null) _pushGlowRim.SetActive(false);
                    if (_snapClip != null) AudioSource.PlayClipAtPoint(_snapClip, transform.position, 0.85f);
                    break;
                }
            }
        }
    }
}
