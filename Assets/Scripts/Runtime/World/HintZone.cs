using UnityEngine;

namespace HamsterEscape
{
    /// <summary>Trigger volume that shows an area hint while the hamster is inside.</summary>
    public class HintZone : MonoBehaviour
    {
        [SerializeField] private string hintText = "";

        public void Configure(string message)
        {
            hintText = message;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() == null) return;
            var gm = GameManager.Instance;
            if (gm != null) gm.SetHint(hintText, this);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            // Re-asserts the hint each physics step so teleporting back into the same zone
            // after a respawn (exit and enter in the same step) cannot leave the hint cleared.
            if (string.IsNullOrEmpty(hintText)) return;
            if (other.GetComponentInParent<PlayerController>() == null) return;
            var gm = GameManager.Instance;
            if (gm != null && gm.IsPlaying) gm.SetHint(hintText, this);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() == null) return;
            var gm = GameManager.Instance;
            if (gm != null) gm.ClearHint(this);
        }
    }
}
