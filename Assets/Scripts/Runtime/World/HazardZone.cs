using UnityEngine;

namespace HamsterEscape
{
    /// <summary>Trigger hazard (mousetrap strip). Touching it sends the hamster back to the last checkpoint.</summary>
    public class HazardZone : MonoBehaviour
    {
        [SerializeField] private string hazardMessage = "Snap! The mousetraps got you.";

        public void Configure(string message)
        {
            hazardMessage = message;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryHazard(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryHazard(other);
        }

        private void TryHazard(Collider2D other)
        {
            if (other == null || other.GetComponentInParent<PlayerController>() == null) return;
            var gm = GameManager.Instance;
            if (gm != null)
                gm.PlayerHitHazard(hazardMessage);
        }
    }
}
