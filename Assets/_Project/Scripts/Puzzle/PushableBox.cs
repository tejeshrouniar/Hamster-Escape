using HamsterEscape.Data;
using HamsterEscape.Level;
using UnityEngine;

namespace HamsterEscape.Puzzle
{
    /// <summary>
    /// Pushable crate that Kittu can slide and climb (T-301, PRD 6.5).
    /// Resets cleanly to its spawn position if it falls below _resetY or on respawn.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class PushableBox : MonoBehaviour, IRespawnListener
    {
        [SerializeField] private float _resetY = -4f;
        [SerializeField] private bool _topDownMode = true;

        private Rigidbody2D _body;
        private Vector3 _spawnPosition;
        private bool _hasFallen;

        public Vector3 SpawnPosition => _spawnPosition;
        public bool HasFallen => _hasFallen;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.mass = 2f;
            _body.gravityScale = _topDownMode ? 0f : 1f;
            _body.linearDamping = _topDownMode ? 8f : 3f;
            _body.freezeRotation = true;
            _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _body.interpolation = RigidbodyInterpolation2D.Interpolate;

            _spawnPosition = transform.position;
        }

        public void SetTopDownMode(bool topDown)
        {
            _topDownMode = topDown;
            if (_body != null)
            {
                _body.gravityScale = _topDownMode ? 0f : 1f;
                _body.linearDamping = _topDownMode ? 8f : 3f;
            }
        }

        private void FixedUpdate()
        {
            if (!_topDownMode && transform.position.y < _resetY)
            {
                _hasFallen = true;
                ResetToSpawn();
            }
        }

        public void ResetToSpawn()
        {
            transform.position = _spawnPosition;
            _hasFallen = false;
            if (_body != null)
            {
                _body.linearVelocity = Vector2.zero;
            }
        }

        public void OnPlayerRespawn(RespawnReason reason)
        {
            if (_hasFallen || reason == RespawnReason.RestartCheckpoint)
            {
                ResetToSpawn();
            }
        }
    }
}
