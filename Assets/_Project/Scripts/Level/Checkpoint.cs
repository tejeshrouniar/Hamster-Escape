using HamsterEscape.Core;
using HamsterEscape.Player;
using UnityEngine;

namespace HamsterEscape.Level
{
    /// <summary>
    /// Updates Kittu's active checkpoint when entered.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class Checkpoint : MonoBehaviour
    {
        private bool _activated;

        private void Reset()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_activated)
            {
                return;
            }

            if (other.TryGetComponent(out PlayerRespawner respawner))
            {
                _activated = true;
                respawner.SetCheckpoint(transform.position);
                GameManager.Instance?.NotifyCaption("Checkpoint saved");
            }
        }
    }
}
