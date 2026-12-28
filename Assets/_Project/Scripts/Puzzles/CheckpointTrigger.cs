using UnityEngine;

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// Automatic checkpoint trigger at the entrance of every Zone (1A through 4A).
    /// Any death respawns cleanly in <0.2s without resetting previous solved zones.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class CheckpointTrigger : MonoBehaviour
    {
        [SerializeField] private string _zoneId = "1A";
        [SerializeField] private Transform _respawnPoint;
        private bool _activated;

        public void Configure(string zoneId, Transform respawnPoint = null)
        {
            _zoneId = zoneId;
            _respawnPoint = respawnPoint;
        }

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_activated) return;
            if (!other.TryGetComponent(out GameSystems.SqueakPlayer player)) return;
            _activated = true;
            Vector3 pos = _respawnPoint != null ? _respawnPoint.position : transform.position;
            player.SetCheckpoint(pos);
        }
    }
}
