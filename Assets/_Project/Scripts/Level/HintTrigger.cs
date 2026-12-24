using HamsterEscape.Core;
using HamsterEscape.Player;
using UnityEngine;

namespace HamsterEscape.Level
{
    /// <summary>
    /// Shows a contextual device-aware prompt via PromptService while Kittu is inside the trigger.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class HintTrigger : MonoBehaviour
    {
        [SerializeField] private string _promptTemplate = "Hold {Chew} to chew";
        [SerializeField] private bool _showOnce;

        private bool _shown;

        public void Configure(string promptTemplate, bool showOnce = false)
        {
            _promptTemplate = promptTemplate;
            _showOnce = showOnce;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_showOnce && _shown)
            {
                return;
            }

            if (other.GetComponent<PlayerController>() != null && GameManager.Instance != null)
            {
                _shown = true;
                GameManager.Instance.Prompts?.Show(this, _promptTemplate);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponent<PlayerController>() != null && GameManager.Instance != null)
            {
                GameManager.Instance.Prompts?.Hide(this);
            }
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.Prompts?.Hide(this);
            }
        }
    }
}
