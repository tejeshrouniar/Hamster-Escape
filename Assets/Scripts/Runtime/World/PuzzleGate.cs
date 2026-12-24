using UnityEngine;

namespace HamsterEscape
{
    /// <summary>
    /// Gate that slides upward into a wall block while its linked pressure plate(s) are pressed.
    /// Blocking collider is enabled only while logically closed and fully lowered.
    /// </summary>
    public class PuzzleGate : MonoBehaviour
    {
        [SerializeField] private PressurePlate[] plates;
        [SerializeField] private bool requireAll = true;
        [SerializeField] private Transform movingPart;
        [SerializeField] private BoxCollider2D blockingCollider;
        [SerializeField] private float openDistance = 3.35f;
        [SerializeField] private float moveDuration = 0.42f;
        [SerializeField] private bool startsOpen = false;

        private Vector3 _closedLocalPosition;
        private float _t;
        private bool _isOpen;
        private bool _initialized;

        public bool IsOpen => _isOpen;
        public float OpenProgress => _t;
        public bool IsColliderEnabled => blockingCollider != null && blockingCollider.enabled;

        public void Configure(PressurePlate[] plateList, bool allRequired, Transform mover, BoxCollider2D collider, float distance = 3.35f, float duration = 0.42f)
        {
            plates = plateList;
            requireAll = allRequired;
            movingPart = mover;
            blockingCollider = collider;
            openDistance = distance;
            moveDuration = duration;
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            if (movingPart == null) movingPart = transform;
            _closedLocalPosition = movingPart.localPosition;
            _isOpen = startsOpen;
            _t = startsOpen ? 1f : 0f;
            ApplyPose();
            UpdateCollider();
        }

        private void Start()
        {
            RefreshFromPlates(true);
        }

        public void RefreshFromPlates(bool instant = false)
        {
            EnsureInitialized();
            if (plates == null || plates.Length == 0) return;
            bool any = false;
            bool all = true;
            for (int i = 0; i < plates.Length; i++)
            {
                bool pressed = plates[i] != null && plates[i].IsPressed;
                any |= pressed;
                all &= pressed;
            }
            SetOpen(requireAll ? all : any, instant);
        }

        public void SetOpen(bool open, bool instant = false)
        {
            EnsureInitialized();
            bool changed = open != _isOpen;
            _isOpen = open;
            if (instant)
                _t = open ? 1f : 0f;
            if (changed && !instant)
                AudioManager.Play(SfxId.Gate, 0.85f);
            if (instant)
            {
                ApplyPose();
                UpdateCollider();
            }
        }

        private void Update()
        {
            if (!_initialized) return;
            float target = _isOpen ? 1f : 0f;
            if (!Mathf.Approximately(_t, target))
            {
                _t = Mathf.MoveTowards(_t, target, Time.deltaTime / Mathf.Max(0.01f, moveDuration));
                ApplyPose();
                UpdateCollider();
            }
        }

        private void ApplyPose()
        {
            if (movingPart == null) return;
            float eased = Mathf.SmoothStep(0f, 1f, _t);
            movingPart.localPosition = _closedLocalPosition + Vector3.up * (openDistance * eased);
        }

        private void UpdateCollider()
        {
            if (blockingCollider == null) return;
            bool shouldBlock = !_isOpen && _t <= 0.001f;
            if (blockingCollider.enabled != shouldBlock)
                blockingCollider.enabled = shouldBlock;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * openDistance);
        }
    }
}
