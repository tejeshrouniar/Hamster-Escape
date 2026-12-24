using UnityEngine;

namespace HamsterEscape.Puzzle
{
    /// <summary>
    /// Roll-up gate that slides open and latches permanently when triggered (PRD 6.5, Level 3).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class PuzzleGate : MonoBehaviour
    {
        [SerializeField] private Vector3 _openOffset = new Vector3(0f, 1.6f, 0f);
        [SerializeField] private float _openSpeed = 3.5f;

        private Collider2D _collider;
        private Vector3 _closedPosition;
        private Vector3 _openPosition;
        private bool _isOpen;

        public bool IsOpen => _isOpen;

        private void Awake()
        {
            _collider = GetComponent<Collider2D>();
            _closedPosition = transform.localPosition;
            _openPosition = _closedPosition + _openOffset;
        }

        public void OpenAndLatch()
        {
            if (_isOpen)
            {
                return;
            }

            _isOpen = true;
            if (_collider != null)
            {
                _collider.enabled = false;
            }
        }

        private void Update()
        {
            if (!_isOpen)
            {
                return;
            }

            transform.localPosition = Vector3.MoveTowards(transform.localPosition, _openPosition, _openSpeed * Time.deltaTime);
        }
    }
}
