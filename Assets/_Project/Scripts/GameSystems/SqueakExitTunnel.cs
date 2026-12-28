using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Seamless "God of War"-style tunnel transition trigger placed INSIDE the end crawl-tunnel.
    /// Fades cleanly to black before loading the next map's matching starting chew-tunnel.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class SqueakExitTunnel : MonoBehaviour
    {
        [SerializeField] private string _nextSceneName;
        [SerializeField] private Image _fadeOverlay;
        [SerializeField] private float _fadeSeconds = 0.45f;
        private bool _transitioning;

        public void Configure(string nextSceneName, Image fadeOverlay)
        {
            _nextSceneName = nextSceneName;
            _fadeOverlay = fadeOverlay;
        }

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_transitioning || string.IsNullOrEmpty(_nextSceneName)) return;
            if (!other.TryGetComponent(out SqueakPlayer player)) return;
            _transitioning = true;
            player.SetLocked(true);
            StartCoroutine(FadeAndLoad());
        }

        private IEnumerator FadeAndLoad()
        {
            if (_fadeOverlay != null)
            {
                _fadeOverlay.gameObject.SetActive(true);
                float t = 0f;
                while (t < _fadeSeconds)
                {
                    t += Time.unscaledDeltaTime;
                    Color c = Color.black;
                    c.a = Mathf.Clamp01(t / Mathf.Max(0.05f, _fadeSeconds));
                    _fadeOverlay.color = c;
                    yield return null;
                }
            }

            SceneManager.LoadScene(_nextSceneName);
        }
    }
}
