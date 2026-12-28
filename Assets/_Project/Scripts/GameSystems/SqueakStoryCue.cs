using UnityEngine;
using UnityEngine.UI;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Shows one of Nugget's inner-monologue script subtitles when approaching a gameplay beat.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class SqueakStoryCue : MonoBehaviour
    {
        [SerializeField] private string _subtitle;
        [SerializeField] private Text _subtitleText;
        [SerializeField] private bool _once = true;
        [SerializeField] private float _displaySeconds = 4.2f;
        private bool _shown;
        private float _clearAt;

        public void Configure(string subtitle, Text subtitleText, bool once = true)
        {
            _subtitle = subtitle;
            _subtitleText = subtitleText;
            _once = once;
        }

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void Update()
        {
            if (_clearAt > 0f && Time.time >= _clearAt)
            {
                _clearAt = 0f;
                if (_subtitleText != null && _subtitleText.text == _subtitle)
                {
                    _subtitleText.text = string.Empty;
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_once && _shown) return;
            if (!other.TryGetComponent(out SqueakPlayer _)) return;
            _shown = true;
            if (_subtitleText != null) _subtitleText.text = _subtitle;
            _clearAt = Time.time + _displaySeconds;
        }
    }
}
