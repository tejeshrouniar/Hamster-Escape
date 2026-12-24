using UnityEngine;

namespace HamsterEscape
{
    /// <summary>Brass key pickup. Unlocks the exit pet door; retained across respawns.</summary>
    public class KeyPickup : MonoBehaviour
    {
        [SerializeField] private SpriteSlot visual;

        private bool _collected;

        public bool IsCollected => _collected;

        public void Configure(SpriteSlot slot)
        {
            visual = slot;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected) return;
            if (other.GetComponentInParent<PlayerController>() == null) return;
            var gm = GameManager.Instance;
            if (gm == null) return;
            _collected = true;
            gm.GrantKey();
            gameObject.SetActive(false);
        }
    }
}
