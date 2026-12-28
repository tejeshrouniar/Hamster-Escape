using UnityEngine;

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// Smooth, jitter-free hamster-scale pushable prop (Cork, Glass Marble, Soda Cap, Eraser,
    /// Sunflower Seed, Jam-Jar Lid, Foam Sponge, Sugar Cube). Snaps &amp; locks cleanly inside SocketTrigger.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class PushableProp : MonoBehaviour
    {
        [SerializeField] private string _propTag = "Cork";
        [SerializeField] private float _pushSpeed = 2.65f;
        [SerializeField] private bool _lockWhenSocketed = true;
        [SerializeField] private GameObject _glowIndicator;
        private readonly RaycastHit[] _hits = new RaycastHit[12];
        private bool _isLocked;
        private Vector3 _spawnPos;

        public string PropTag => _propTag;
        public bool IsLocked => _isLocked;

        public void Configure(string propTag, float pushSpeed = 2.65f, GameObject glowIndicator = null, bool lockWhenSocketed = true)
        {
            _propTag = propTag;
            _pushSpeed = pushSpeed;
            _glowIndicator = glowIndicator;
            _lockWhenSocketed = lockWhenSocketed;
            _spawnPos = transform.position;
        }

        private void Awake()
        {
            _spawnPos = transform.position;
        }

        public void TryPush(Vector3 moveDir, float dt)
        {
            if (_isLocked) return;
            moveDir.y = 0f;
            if (moveDir.sqrMagnitude < 0.01f) return;
            moveDir.Normalize();

            Bounds b = GetComponent<Collider>().bounds;
            Vector3 half = new Vector3(Mathf.Max(0.15f, b.extents.x * 0.85f), Mathf.Max(0.08f, b.extents.y * 0.55f), Mathf.Max(0.15f, b.extents.z * 0.85f));
            Vector3 origin = b.center + Vector3.up * 0.06f;
            float dist = _pushSpeed * dt;

            int n = Physics.BoxCastNonAlloc(origin, half, moveDir, _hits, Quaternion.identity, dist + 0.06f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Transform ht = _hits[i].transform;
                if (ht == null || ht == transform || ht.IsChildOf(transform)) continue;
                if (ht.GetComponent<GameSystems.SqueakPlayer>() != null) continue;
                // Ignore very flat floor decals / steps < 0.08m high
                if (_hits[i].collider.bounds.max.y <= b.min.y + 0.08f) continue;
                return;
            }

            transform.position += moveDir * dist;
        }

        public void SnapAndLock(Vector3 worldPos)
        {
            transform.position = worldPos;
            if (_lockWhenSocketed) _isLocked = true;
            if (_glowIndicator != null) _glowIndicator.SetActive(false);
        }

        public void ResetToSpawn()
        {
            _isLocked = false;
            transform.position = _spawnPos;
            if (_glowIndicator != null) _glowIndicator.SetActive(true);
        }
    }
}
