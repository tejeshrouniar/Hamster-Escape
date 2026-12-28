using UnityEngine;
using UnityEngine.UI;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Clean, Escape-focused HUD for Squeak Out (1920x1080 safe-area aware).
    /// Hidden automatically during cutscenes; shows Goal, Fear Heart, Pause menu,
    /// Wheel arc gauge, crimson Death Stamp overlay + instant RETRY, and Death Log.
    /// </summary>
    public sealed class SqueakOutAndroidHud : MonoBehaviour
    {
        [SerializeField] private DeathManager _deathManager;
        [SerializeField] private SqueakCameraRig _cameraRig;
        [SerializeField] private WheelLauncherTrap _wheelLauncher;
        [SerializeField] private ScareTvTrap _scareTrap;
        [SerializeField] private Image _heartIcon;
        [SerializeField] private GameObject _wheelGaugeRoot;
        [SerializeField] private Image _wheelGaugeFill;
        [SerializeField] private GameObject _pausePanel;
        [SerializeField] private Button _pauseButton;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _restartCheckpointButton;
        [SerializeField] private Button _muteButton;
        [SerializeField] private Text _muteLabel;
        [SerializeField] private Slider _sensitivitySlider;
        [SerializeField] private GameObject _deathOverlay;
        [SerializeField] private Text _deathStampTitle;
        [SerializeField] private Text _deathStampSubtitle;
        [SerializeField] private Text _deathProgressText;
        [SerializeField] private Button _retryButton;
        [SerializeField] private Button _deathLogToggleButton;
        [SerializeField] private GameObject _deathLogPanel;
        [SerializeField] private Image[] _deathLogSlots;
        [SerializeField] private Text[] _deathLogLabels;
        [SerializeField] private GameObject _gameplayHudToHide;

        private bool _muted;

        public void Configure(
            DeathManager deathManager, SqueakCameraRig camRig,
            WheelLauncherTrap wheelLauncher, ScareTvTrap scareTrap,
            Image heartIcon, GameObject wheelGaugeRoot, Image wheelGaugeFill,
            GameObject pausePanel, Button pauseButton, Button resumeButton,
            Button restartCheckpointButton, Button muteButton, Text muteLabel, Slider sensSlider,
            GameObject deathOverlay, Text deathStampTitle, Text deathStampSubtitle,
            Text deathProgressText, Button retryButton, Button logToggleBtn,
            GameObject logPanel, Image[] logSlots, Text[] logLabels, GameObject gameplayHudToHide = null)
        {
            _gameplayHudToHide = gameplayHudToHide;
            _deathManager = deathManager;
            _cameraRig = camRig;
            _wheelLauncher = wheelLauncher;
            _scareTrap = scareTrap;
            _heartIcon = heartIcon;
            _wheelGaugeRoot = wheelGaugeRoot;
            _wheelGaugeFill = wheelGaugeFill;
            _pausePanel = pausePanel;
            _pauseButton = pauseButton;
            _resumeButton = resumeButton;
            _restartCheckpointButton = restartCheckpointButton;
            _muteButton = muteButton;
            _muteLabel = muteLabel;
            _sensitivitySlider = sensSlider;
            _deathOverlay = deathOverlay;
            _deathStampTitle = deathStampTitle;
            _deathStampSubtitle = deathStampSubtitle;
            _deathProgressText = deathProgressText;
            _retryButton = retryButton;
            _deathLogToggleButton = logToggleBtn;
            _deathLogPanel = logPanel;
            _deathLogSlots = logSlots;
            _deathLogLabels = logLabels;
            WireButtons();
            RefreshDeathLog();
        }

        private void Awake()
        {
            WireButtons();
        }

        private void OnEnable()
        {
            if (_deathManager != null)
            {
                _deathManager.DeathOverlayReady += HandleDeathOverlayReady;
                _deathManager.RespawnCompleted += HandleRespawn;
            }
        }

        private void OnDisable()
        {
            if (_deathManager != null)
            {
                _deathManager.DeathOverlayReady -= HandleDeathOverlayReady;
                _deathManager.RespawnCompleted -= HandleRespawn;
            }
        }

        private void Update()
        {
            if (_heartIcon != null)
            {
                float fear = _scareTrap != null ? _scareTrap.NormalizedFear : 0f;
                float beat = fear > 0.05f
                    ? 1f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * (6f + fear * 14f))) * (0.14f + fear * 0.25f)
                    : 1f;
                _heartIcon.transform.localScale = Vector3.one * beat;
                _heartIcon.color = Color.Lerp(new Color(0.95f, 0.72f, 0.72f), new Color(0.92f, 0.08f, 0.12f), fear);
            }

            if (_wheelLauncher != null && _wheelGaugeRoot != null && _wheelGaugeFill != null)
            {
                bool active = _wheelLauncher.IsCharging;
                if (_wheelGaugeRoot.activeSelf != active) _wheelGaugeRoot.SetActive(active);
                if (active)
                {
                    _wheelGaugeFill.fillAmount = _wheelLauncher.Gauge;
                    _wheelGaugeFill.color = _wheelLauncher.IsInSafeGreenZone
                        ? new Color(0.32f, 0.88f, 0.36f)
                        : (_wheelLauncher.IsInRedFanZone ? new Color(0.88f, 0.08f, 0.12f) : new Color(0.96f, 0.78f, 0.25f));
                }
            }
        }

        private void WireButtons()
        {
            if (_pauseButton != null) { _pauseButton.onClick.RemoveAllListeners(); _pauseButton.onClick.AddListener(TogglePause); }
            if (_resumeButton != null) { _resumeButton.onClick.RemoveAllListeners(); _resumeButton.onClick.AddListener(Resume); }
            if (_restartCheckpointButton != null) { _restartCheckpointButton.onClick.RemoveAllListeners(); _restartCheckpointButton.onClick.AddListener(RestartCheckpoint); }
            if (_muteButton != null) { _muteButton.onClick.RemoveAllListeners(); _muteButton.onClick.AddListener(ToggleMute); }
            if (_retryButton != null) { _retryButton.onClick.RemoveAllListeners(); _retryButton.onClick.AddListener(OnRetryClicked); }
            if (_deathLogToggleButton != null) { _deathLogToggleButton.onClick.RemoveAllListeners(); _deathLogToggleButton.onClick.AddListener(ToggleDeathLog); }
            if (_sensitivitySlider != null)
            {
                _sensitivitySlider.onValueChanged.RemoveAllListeners();
                _sensitivitySlider.onValueChanged.AddListener(val =>
                {
                    PlayerPrefs.SetFloat("SqueakOut_Sens", val);
                    _cameraRig?.SetSensitivity(val);
                });
            }
        }

        public void TogglePause()
        {
            bool show = _pausePanel != null && !_pausePanel.activeSelf;
            if (_pausePanel != null) _pausePanel.SetActive(show);
            Time.timeScale = show ? 0f : 1f;
            Cursor.lockState = show ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = show;
        }

        public void Resume()
        {
            if (_pausePanel != null) _pausePanel.SetActive(false);
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void RestartCheckpoint()
        {
            if (_pausePanel != null) _pausePanel.SetActive(false);
            Time.timeScale = 1f;
            _deathManager?.RetryCheckpoint();
        }

        public void ToggleMute()
        {
            _muted = !_muted;
            AudioListener.volume = _muted ? 0f : 1f;
            if (_muteLabel != null) _muteLabel.text = _muted ? "Audio: OFF" : "Audio: ON";
        }

        public void ToggleDeathLog()
        {
            if (_deathLogPanel == null) return;
            bool next = !_deathLogPanel.activeSelf;
            _deathLogPanel.SetActive(next);
            if (next) RefreshDeathLog();
        }

        private void OnRetryClicked()
        {
            if (_deathOverlay != null) _deathOverlay.SetActive(false);
            if (_deathLogPanel != null) _deathLogPanel.SetActive(false);
            _deathManager?.RetryCheckpoint();
        }

        private void HandleDeathOverlayReady(DeathInfo info)
        {
            RefreshDeathLog();
            if (_gameplayHudToHide != null) _gameplayHudToHide.SetActive(false);
            if (_deathOverlay != null) _deathOverlay.SetActive(true);
            if (_deathStampTitle != null) _deathStampTitle.text = info.StampTitle;
            if (_deathStampSubtitle != null) _deathStampSubtitle.text = info.Subtitle;
            if (_deathProgressText != null && _deathManager != null)
            {
                _deathProgressText.text = $"Deaths Seen: {_deathManager.DiscoveredCount} / {DeathCatalog.TotalDeaths}";
            }
        }

        private void HandleRespawn()
        {
            if (_deathOverlay != null) _deathOverlay.SetActive(false);
            if (_gameplayHudToHide != null) _gameplayHudToHide.SetActive(true);
        }

        private void RefreshDeathLog()
        {
            if (_deathManager == null || _deathLogSlots == null) return;
            for (int i = 0; i < _deathLogSlots.Length && i < DeathCatalog.TotalDeaths; i++)
            {
                bool found = _deathManager.HasDiscovered((DeathId)i);
                if (_deathLogSlots[i] != null)
                {
                    _deathLogSlots[i].color = found
                        ? new Color(0.76f, 0.08f, 0.12f, 0.96f)
                        : new Color(0.18f, 0.16f, 0.18f, 0.90f);
                }

                if (_deathLogLabels != null && i < _deathLogLabels.Length && _deathLogLabels[i] != null)
                {
                    string title = DeathCatalog.All[i].StampTitle;
                    int colon = title.IndexOf(':');
                    string shortTitle = colon >= 0 ? title.Substring(colon + 2) : title;
                    _deathLogLabels[i].text = found ? $"#{i + 1}\n{shortTitle}" : $"#{i + 1}\n???";
                }
            }
        }
    }
}
