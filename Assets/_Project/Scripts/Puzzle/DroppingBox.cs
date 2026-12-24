using System.Collections;
using System.Collections.Generic;
using HamsterEscape.Interaction;
using UnityEngine;

namespace HamsterEscape.Puzzle
{
    /// <summary>
    /// Deterministic tweened dropping box triggered when linked CardboardGrid support cells
    /// are chewed away (T-302, PRD 7.2). Idempotent and keeps its solid collider active.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class DroppingBox : MonoBehaviour
    {
        public enum SupportMode
        {
            AllRemoved = 0,
            AnyRemoved = 1
        }

        [SerializeField] private CardboardGrid _supportGrid;
        [SerializeField] private List<Vector2Int> _supportCells = new List<Vector2Int>();
        [SerializeField] private SupportMode _supportMode = SupportMode.AllRemoved;
        [SerializeField] private Vector3 _dropOffset = new Vector3(0f, -1.0f, 0f);
        [SerializeField] private float _dropDurationSeconds = 0.35f;

        private readonly HashSet<Vector2Int> _remainingSupports = new HashSet<Vector2Int>();
        private Vector3 _startPosition;
        private bool _hasDropped;

        public bool HasDropped => _hasDropped;

        private void Awake()
        {
            _startPosition = transform.position;
            RebuildRemainingSupports();
        }

        private void OnEnable()
        {
            if (_supportGrid != null)
            {
                _supportGrid.TileRemoved += HandleTileRemoved;
            }
        }

        private void OnDisable()
        {
            if (_supportGrid != null)
            {
                _supportGrid.TileRemoved -= HandleTileRemoved;
            }
        }

        public void Configure(CardboardGrid grid, IEnumerable<Vector2Int> cells, SupportMode mode, Vector3 dropOffset, float durationSeconds = 0.35f)
        {
            if (_supportGrid != null)
            {
                _supportGrid.TileRemoved -= HandleTileRemoved;
            }

            _supportGrid = grid;
            _supportCells.Clear();
            if (cells != null)
            {
                _supportCells.AddRange(cells);
            }

            _supportMode = mode;
            _dropOffset = dropOffset;
            _dropDurationSeconds = Mathf.Max(0.05f, durationSeconds);
            _startPosition = transform.position;
            RebuildRemainingSupports();

            if (isActiveAndEnabled && _supportGrid != null)
            {
                _supportGrid.TileRemoved += HandleTileRemoved;
            }
        }

        public void TriggerDrop()
        {
            if (_hasDropped)
            {
                return;
            }

            _hasDropped = true;
            if (isActiveAndEnabled)
            {
                StartCoroutine(DropRoutine());
            }
            else
            {
                transform.position = _startPosition + _dropOffset;
            }
        }

        private void RebuildRemainingSupports()
        {
            _remainingSupports.Clear();
            for (int i = 0; i < _supportCells.Count; i++)
            {
                _remainingSupports.Add(_supportCells[i]);
            }
        }

        private void HandleTileRemoved(int x, int y)
        {
            if (_hasDropped)
            {
                return;
            }

            var cell = new Vector2Int(x, y);
            if (!_remainingSupports.Remove(cell))
            {
                return;
            }

            if (_supportMode == SupportMode.AnyRemoved || _remainingSupports.Count == 0)
            {
                TriggerDrop();
            }
        }

        private IEnumerator DropRoutine()
        {
            Vector3 from = transform.position;
            Vector3 to = _startPosition + _dropOffset;
            float elapsed = 0f;

            while (elapsed < _dropDurationSeconds)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / _dropDurationSeconds);
                // Smooth ease-in drop for weight feel.
                float eased = t * t;
                transform.position = Vector3.Lerp(from, to, eased);
                yield return null;
            }

            transform.position = to;
        }
    }
}
