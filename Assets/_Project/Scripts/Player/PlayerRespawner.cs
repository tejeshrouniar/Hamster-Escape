using UnityEngine;

namespace HamsterEscape.Player
{
    /// <summary>
    /// Stores the active checkpoint position and cleanly repositions Kittu on respawn.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerRespawner : MonoBehaviour
    {
        private PlayerController _controller;
        private Vector3 _checkpointPosition;

        public Vector3 CheckpointPosition => _checkpointPosition;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _checkpointPosition = transform.position;
        }

        public void SetCheckpoint(Vector3 position)
        {
            position.z = 0f;
            _checkpointPosition = position;
        }

        public void Respawn()
        {
            transform.position = _checkpointPosition;
            _controller.ResetMotion();
        }
    }
}
