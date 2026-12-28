using UnityEngine;
using UnityEngine.SceneManagement;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Stationary framed Exit Doorway trigger that advances cleanly to the next map.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class SqueakExitPortal : MonoBehaviour
    {
        [SerializeField] private string _nextSceneName;
        private bool _triggered;

        public void Configure(string nextSceneName)
        {
            _nextSceneName = nextSceneName;
        }

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_triggered || !other.TryGetComponent(out SqueakPlayer _)) return;
            _triggered = true;
            if (!string.IsNullOrEmpty(_nextSceneName))
            {
                SceneManager.LoadScene(_nextSceneName);
            }
        }
    }
}
