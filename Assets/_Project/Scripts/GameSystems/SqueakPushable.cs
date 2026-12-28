using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Pushable sunflower-seed / cardboard stepping block (Map 8: GlueTrap!).
    /// Walking into it slides it cleanly along X/Z; landing on a GlueTrap bridges it safely.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class SqueakPushable : MonoBehaviour
    {
        [SerializeField] private float _pushSpeed = 2.6f;
        [SerializeField] private GlueTrap[] _nearbyGlueTraps;
        private readonly RaycastHit[] _hits = new RaycastHit[12];

        public void Configure(GlueTrap[] traps)
        {
            _nearbyGlueTraps = traps;
        }

        public void TryPush(Vector3 moveDir, float dt)
        {
            moveDir.y = 0f;
            if (moveDir.sqrMagnitude < 0.01f) return;
            moveDir.Normalize();

            Vector3 step = moveDir * (_pushSpeed * dt);
            Vector3 center = transform.position + Vector3.up * 0.04f;
            int n = Physics.BoxCastNonAlloc(center, new Vector3(0.42f, 0.08f, 0.42f), moveDir, _hits, Quaternion.identity, step.magnitude + 0.06f, ~0, QueryTriggerInteraction.Ignore);
            bool blocked = false;
            for (int i = 0; i < n; i++)
            {
                Transform ht = _hits[i].transform;
                if (ht == null || ht == transform || ht.IsChildOf(transform)) continue;
                if (ht.GetComponent<SqueakPlayer>() != null) continue;
                blocked = true;
                break;
            }

            if (!blocked) transform.position += step;

            if (_nearbyGlueTraps == null) return;
            for (int i = 0; i < _nearbyGlueTraps.Length; i++)
            {
                if (_nearbyGlueTraps[i] == null || _nearbyGlueTraps[i].IsBridged) continue;
                float distXZ = Vector2.Distance(
                    new Vector2(transform.position.x, transform.position.z),
                    new Vector2(_nearbyGlueTraps[i].transform.position.x, _nearbyGlueTraps[i].transform.position.z));
                if (distXZ < 1.15f)
                {
                    _nearbyGlueTraps[i].SetBridged(true);
                }
            }
        }
    }
}
