using HamsterEscape.Player;
using UnityEngine;

namespace HamsterEscape.Level
{
    /// <summary>
    /// Triggers level completion when Kittu steps into the exit zone.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class LevelExit : MonoBehaviour
    {
        [SerializeField] private LevelController _levelController;
        private bool _triggered;

        public void SetController(LevelController controller)
        {
            _levelController = controller;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_triggered)
            {
                return;
            }

            if (other.GetComponent<PlayerController>() != null)
            {
                _triggered = true;
                _levelController?.CompleteLevel();
            }
        }
    }
}
