using UnityEngine;
using UnityEngine.UI;

namespace HamsterEscape
{
    /// <summary>
    /// HUD pause button. Routes clicks through the same virtual touch Pause press that the
    /// keyboard Escape / gamepad Start / touch pause paths use, so all pause entry points share
    /// one code path.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class PauseButtonTrigger : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private Button button;

        public void Configure(InputReader reader, Button targetButton)
        {
            input = reader;
            button = targetButton;
        }

        private void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(OnClick);
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(OnClick);
        }

        private void OnClick()
        {
            if (input == null) input = FindFirstObjectByType<InputReader>();
            if (input != null) input.PulseTouchPause();
        }
    }
}
