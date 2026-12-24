using UnityEngine;

namespace HamsterEscape
{
    /// <summary>Collectible seed. Collected by touch, kept through respawns, counted in the HUD and results.</summary>
    public class SeedCollectible : MonoBehaviour
    {
        [SerializeField] private string seedId;
        [SerializeField] private SpriteSlot visual;

        private bool _collected;

        public string SeedId => string.IsNullOrEmpty(seedId) ? gameObject.name : seedId;
        public bool IsCollected => _collected;

        public void Configure(string id, SpriteSlot slot)
        {
            seedId = id;
            visual = slot;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected) return;
            if (other.GetComponentInParent<PlayerController>() == null) return;
            TryCollect();
        }

        public bool TryCollect()
        {
            if (_collected) return false;
            var gm = GameManager.Instance;
            if (gm == null) return false;
            _collected = true;
            gm.CollectSeed(this);
            gameObject.SetActive(false);
            return true;
        }
    }
}
