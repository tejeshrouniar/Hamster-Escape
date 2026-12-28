using UnityEngine;
using UnityEngine.Events;

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// Target slot for a matching PushableProp. Snaps the prop into place, turns marker green,
    /// plays chime/snap SFX, and invokes OnPuzzleStepComplete.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class SocketTrigger : MonoBehaviour
    {
        [SerializeField] private string _acceptedTag = "Cork";
        [SerializeField] private float _snapRadius = 1.15f;
        [SerializeField] private bool _useExactY = true;
        [SerializeField] private Renderer _markerRenderer;
        [SerializeField] private Material _solvedMat;
        [SerializeField] private AudioClip _snapClip;
        [SerializeField] private GameObject _enableWhenSolved;
        [SerializeField] private GameObject _disableWhenSolved;

        public UnityEvent OnPuzzleStepComplete = new UnityEvent();
        private bool _solved;

        public bool IsSolved => _solved;

        public void Configure(
            string acceptedTag, Renderer markerRenderer = null, Material solvedMat = null,
            AudioClip snapClip = null, float snapRadius = 1.15f,
            GameObject enableWhenSolved = null, GameObject disableWhenSolved = null)
        {
            _acceptedTag = acceptedTag;
            _markerRenderer = markerRenderer;
            _solvedMat = solvedMat;
            _snapClip = snapClip;
            _snapRadius = snapRadius;
            _enableWhenSolved = enableWhenSolved;
            _disableWhenSolved = disableWhenSolved;
        }

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void Update()
        {
            if (_solved) return;
            // Lightweight proximity check for kinematic PushableProps
            Collider[] hits = Physics.OverlapSphere(transform.position, _snapRadius, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < hits.Length; i++)
            {
                if (!hits[i].TryGetComponent(out PushableProp prop)) continue;
                if (prop.IsLocked || prop.PropTag != _acceptedTag) continue;
                CompleteSocket(prop);
                return;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_solved) return;
            if (other.TryGetComponent(out PushableProp prop) && !prop.IsLocked && prop.PropTag == _acceptedTag)
            {
                CompleteSocket(prop);
            }
        }

        private void CompleteSocket(PushableProp prop)
        {
            _solved = true;
            Vector3 snap = transform.position;
            if (!_useExactY) snap.y = prop.transform.position.y;
            else snap.y = prop.transform.position.y;
            prop.SnapAndLock(snap);
            if (_markerRenderer != null && _solvedMat != null) _markerRenderer.sharedMaterial = _solvedMat;
            if (_enableWhenSolved != null) _enableWhenSolved.SetActive(true);
            if (_disableWhenSolved != null) _disableWhenSolved.SetActive(false);
            if (_snapClip != null) AudioSource.PlayClipAtPoint(_snapClip, transform.position, 0.85f);
            OnPuzzleStepComplete?.Invoke();
        }
    }
}
