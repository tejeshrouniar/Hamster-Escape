using HamsterEscape.Player;
using UnityEngine;

namespace HamsterEscape.Level
{
    /// <summary>
    /// Respawns Kittu when falling below the level kill line.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class KillLine : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out PlayerRespawner respawner))
            {
                respawner.Respawn();
            }
        }
    }
}
