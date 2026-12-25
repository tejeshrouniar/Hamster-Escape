using HamsterEscape.Core;
using UnityEngine;
using UnityEngine.UI;

namespace HamsterEscape.ThreeD
{
    /// <summary>
    /// Minimal atmospheric HUD for the 3D third-person hamster horror prototype.
    /// </summary>
    public sealed class Horror3DHud : MonoBehaviour
    {
        [SerializeField] private Hamster3DChewer _chewer;
        [SerializeField] private HamsterNeeds3D _needs;
        [SerializeField] private Wheel3D _wheel;
        [SerializeField] private Text _seedText;
        [SerializeField] private Text _captionText;
        [SerializeField] private Image _chewFill;
        [SerializeField] private GameObject _chewRoot;
        [SerializeField] private Image _energyFill;
        [SerializeField] private Image _wheelFill;
        [SerializeField] private GameObject _wheelRoot;
        [SerializeField] private GameObject _escapeBanner;

        private int _seeds;
        private int _totalSeeds = 3;
        private float _captionTimer;

        public void Configure(
            Hamster3DChewer chewer,
            HamsterNeeds3D needs,
            Wheel3D wheel,
            Text seedText,
            Text captionText,
            Image chewFill,
            GameObject chewRoot,
            Image energyFill,
            Image wheelFill,
            GameObject wheelRoot,
            GameObject escapeBanner,
            int totalSeeds = 3)
        {
            _chewer = chewer;
            _needs = needs;
            _wheel = wheel;
            _seedText = seedText;
            _captionText = captionText;
            _chewFill = chewFill;
            _chewRoot = chewRoot;
            _energyFill = energyFill;
            _wheelFill = wheelFill;
            _wheelRoot = wheelRoot;
            _escapeBanner = escapeBanner;
            _totalSeeds = totalSeeds;
            RefreshSeeds();
        }

        public void AddSeed()
        {
            _seeds++;
            RefreshSeeds();
        }

        public void ShowEscaped()
        {
            if (_escapeBanner != null) _escapeBanner.SetActive(true);
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.CaptionRequested += HandleCaption;
            }
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.CaptionRequested -= HandleCaption;
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.CaptionRequested -= HandleCaption;
                GameManager.Instance.CaptionRequested += HandleCaption;
            }
        }

        private void HandleCaption(string text)
        {
            if (_captionText != null)
            {
                _captionText.text = text;
                _captionTimer = 2.4f;
            }
        }

        private void RefreshSeeds()
        {
            if (_seedText != null)
            {
                _seedText.text = $"Seeds: {_seeds} / {_totalSeeds}";
            }
        }

        private void Update()
        {
            if (_chewer != null && _chewRoot != null && _chewFill != null)
            {
                float p = _chewer.Progress;
                bool show = p > 0.01f;
                if (_chewRoot.activeSelf != show) _chewRoot.SetActive(show);
                if (show) _chewFill.fillAmount = p;
            }

            if (_needs != null && _energyFill != null)
            {
                float e = _needs.NormalizedEnergy;
                _energyFill.fillAmount = e;
                _energyFill.color = _needs.IsChewBoosted
                    ? new Color32(0xFF, 0xD7, 0x66, 0xFF)
                    : (e < 0.25f ? new Color32(0xC9, 0x47, 0x3F, 0xFF) : new Color32(0x7D, 0xB2, 0x5E, 0xFF));
            }

            if (_wheel != null && _wheelRoot != null && _wheelFill != null)
            {
                bool showWheel = _wheel.IsMounted || (_wheel.Charge > 0.01f && !_wheel.IsCompleted);
                if (_wheelRoot.activeSelf != showWheel) _wheelRoot.SetActive(showWheel);
                if (showWheel) _wheelFill.fillAmount = _wheel.Charge;
            }

            if (_captionTimer > 0f)
            {
                _captionTimer -= Time.unscaledDeltaTime;
                if (_captionTimer <= 0f && _captionText != null)
                {
                    _captionText.text = string.Empty;
                }
            }
        }
    }
}
