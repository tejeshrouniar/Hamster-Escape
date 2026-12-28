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
        [SerializeField] private float _pushSpeed = 2.8f;
        [SerializeField] private GlueTrap[] _nearbyGlueTraps;
        [SerializeField] private GameObject _pushGlowRim;
        [SerializeField] private AudioClip _snapClip;
        private readonly RaycastHit[] _hits = new RaycastHit[12];
        private bool _lockedAsBridge;

        public void Configure(GlueTrap[] traps, GameObject pushGlowRim = null, AudioClip snapClip = null)
        {
            _nearbyGlueTraps = traps;
            _pushGlowRim = pushGlowRim;
            _snapClip = snapClip;
        }

        public void TryPush(Vector3 moveDir, float dt)
        {
            if (_lockedAsBridge) return;
            moveDir.y = 0f;
            if (moveDir.sqrMagnitude < 0.01f) return;
            moveDir.Normalize();

            Vector3 step = moveDir * (_pushSpeed * dt);
            Vector3 center = transform.position + Vector3.up * 0.05f;
            Vector3 half = new Vector3(transform.localScale.x * 0.45f, 0.08f, transform.localScale.z * 0.45f);
            int n = Physics.BoxCastNonAlloc(center, half, moveDir, _hits, Quaternion.identity, step.magnitude + 0.06f, ~0, QueryTriggerInteraction.Ignore);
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
                GlueTrap gt = _nearbyGlueTraps[i];
                if (gt == null || gt.IsBridged) continue;
                if (Mathf.Abs(transform.position.z - gt.transform.position.z) < 0.95f)
                {
                    gt.SetBridged(true);
                    transform.position = new Vector3(transform.position.x, transform.position.y, gt.transform.position.z);
                    _lockedAsBridge = true;
                    if (_pushGlowRim != null) _pushGlowRim.SetActive(false);
                    if (_snapClip != null) AudioSource.PlayClipAtPoint(_snapClip, transform.position, 0.85f);
                    break;
                }
            }
        }
    }
}
