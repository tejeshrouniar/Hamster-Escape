using UnityEngine;

namespace HamsterEscape.ThreeD
{
    /// <summary>
    /// Chewable 3D cardboard wall block for the third-person horror prototype.
    /// Shakes &amp; shrinks slightly as Kittu chews through it, then pops open cleanly!
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class CardboardWall3D : MonoBehaviour
    {
        [SerializeField] private float _chewDuration = 0.75f;
        [SerializeField] private bool _unchewable;
        [SerializeField] private Renderer _renderer;

        private BoxCollider _col;
        private Vector3 _baseLocalPos;
        private Vector3 _baseLocalScale;
        private bool _isBroken;
        private float _progress;

        public bool IsBroken => _isBroken;
        public bool Unchewable => _unchewable;
        public float ChewDuration => _chewDuration;
        public float Progress => _progress;

        public void Configure(float chewDuration, bool unchewable)
        {
            _chewDuration = Mathf.Max(0.15f, chewDuration);
            _unchewable = unchewable;
        }

        private void Awake()
        {
            _col = GetComponent<BoxCollider>();
            if (_renderer == null) TryGetComponent(out _renderer);
            _baseLocalPos = transform.localPosition;
            _baseLocalScale = transform.localScale;
        }

        public void SetProgress(float normalized)
        {
            if (_isBroken) return;
            _progress = Mathf.Clamp01(normalized);

            if (_progress > 0.01f)
            {
                float shake = Mathf.Sin(Time.time * 48f) * 0.025f * _progress;
                transform.localPosition = _baseLocalPos + new Vector3(shake, 0f, shake * 0.5f);
                transform.localScale = Vector3.Lerp(_baseLocalScale, _baseLocalScale * 0.84f, _progress);
            }
            else
            {
                transform.localPosition = _baseLocalPos;
                transform.localScale = _baseLocalScale;
            }
        }

        public void BreakOpen()
        {
            if (_isBroken) return;
            _isBroken = true;
            if (_col != null) _col.enabled = false;
            gameObject.SetActive(false);
        }
    }
}
