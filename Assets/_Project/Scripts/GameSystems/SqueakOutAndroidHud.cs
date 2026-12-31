using HamsterEscape.Puzzles;
using HamsterEscape.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Clean, Escape-focused HUD for Squeak Out (1920x1080 safe-area aware, Android + Desktop).
    /// Drives touch controls into SqueakPlayer and WheelLauncherPuzzle when active,
    /// animates the Fear Heart and Wheel Gauge/Needle live, and handles Pause, Death Stamp, and Death Log.
    /// </summary>
    public sealed class SqueakOutAndroidHud : MonoBehaviour
    {
        private const string TouchHintText = "Drag Right Side Look | Left Stick Move | Hold CHEW/JUMP/SPRINT | Tap SNEAK";
        private const string DesktopHintText = "WASD Move | Shift Sprint | Ctrl/C Sneak | Space Jump | J/E/Click Chew | P Pause | L Log";

        [Header("Core References")]
        [SerializeField] private DeathManager _deathManager;
        [SerializeField] private SqueakCameraRig _cameraRig;
        [SerializeField] private SqueakPlayer _player;
        [SerializeField] private WheelLauncherPuzzle _wheelLauncher;
        [SerializeField] private FearMeter _scareTrap;

        [Header("Gameplay Gauges")]
        [SerializeField] private Image _heartIcon;
        [SerializeField] private GameObject _wheelGaugeRoot;
        [SerializeField] private Image _wheelGaugeFill;
        [SerializeField] private RectTransform _wheelGaugeNeedle;
        [SerializeField] private Text _modeHintLabel;

        [Header("Pause Menu")]
        [SerializeField] private GameObject _pausePanel;
        [SerializeField] private Button _pauseButton;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _restartCheckpointButton;
        [SerializeField] private Button _muteButton;
        [SerializeField] private Text _muteLabel;
        [SerializeField] private Button _touchToggleButton;
        [SerializeField] private Text _touchToggleLabel;
        [SerializeField] private Slider _sensitivitySlider;

        [Header("Death Overlay & Log")]
        [SerializeField] private GameObject _deathOverlay;
        [SerializeField] private Text _deathStampTitle;
        [SerializeField] private Text _deathStampSubtitle;
        [SerializeField] private Text _deathProgressText;
        [SerializeField] private Button _retryButton;
        [SerializeField] private Button _deathLogToggleButton;
        [SerializeField] private Button _deathLogCloseButton;
        [SerializeField] private GameObject _deathLogPanel;
        [SerializeField] private Image[] _deathLogSlots;
        [SerializeField] private Text[] _deathLogLabels;
        [SerializeField] private GameObject _gameplayHudToHide;

        [Header("Touch Controls")]
        [SerializeField] private GameObject _touchControlsRoot;
        [SerializeField] private VirtualJoystick _joystick;
        [SerializeField] private TouchActionButton _chewBtn;
        [SerializeField] private TouchActionButton _jumpBtn;
        [SerializeField] private TouchActionButton _sneakBtn;
        [SerializeField] private TouchActionButton _sprintBtn;
        [SerializeField] private TouchActionButton _launchBtn;

        [Header("UI Audio (Optional)")]
        [SerializeField] private AudioClip _uiTapClip;
        [SerializeField] private AudioSource _uiAudioSource;

        private RectTransform _wheelGaugeRect;
        private bool _muted;
        private bool _touchControlsEnabled;
        private bool _touchOverrideSet;
        private bool _wasTouchSpinning;
        private string _lastAppliedHint;

        public bool TouchControlsVisible => _touchControlsEnabled;

        public void Configure(
            DeathManager deathManager,
            SqueakCameraRig camRig,
            WheelLauncherPuzzle wheelLauncher,
            FearMeter scareTrap,
            Image heartIcon,
            GameObject wheelGaugeRoot,
            Image wheelGaugeFill,
            GameObject pausePanel,
            Button pauseButton,
            Button resumeButton,
            Button restartCheckpointButton,
            Button muteButton,
            Text muteLabel,
            Slider sensSlider,
            GameObject deathOverlay,
            Text deathStampTitle,
            Text deathStampSubtitle,
            Text deathProgressText,
            Button retryButton,
            Button logToggleBtn,
            GameObject logPanel,
            Image[] logSlots,
            Text[] logLabels,
            GameObject gameplayHudToHide = null,
            Button logCloseBtn = null,
            RectTransform wheelGaugeNeedle = null,
            GameObject touchControlsRoot = null,
            Button touchToggleButton = null,
            Text touchToggleLabel = null,
            SqueakPlayer player = null,
            VirtualJoystick joystick = null,
            TouchActionButton chewBtn = null,
            TouchActionButton jumpBtn = null,
            TouchActionButton sneakBtn = null,
            TouchActionButton sprintBtn = null,
            TouchActionButton launchBtn = null,
            Text modeHintLabel = null)
        {
            _deathManager = deathManager;
            _cameraRig = camRig;
            _wheelLauncher = wheelLauncher;
            _scareTrap = scareTrap;
            _heartIcon = heartIcon;
            _wheelGaugeRoot = wheelGaugeRoot;
            _wheelGaugeFill = wheelGaugeFill;
            _wheelGaugeNeedle = wheelGaugeNeedle;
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
            _gameplayHudToHide = gameplayHudToHide;
            _deathLogCloseButton = logCloseBtn;
            _touchControlsRoot = touchControlsRoot;
            _touchToggleButton = touchToggleButton;
            _touchToggleLabel = touchToggleLabel;
            _player = player;
            _joystick = joystick;
            _chewBtn = chewBtn;
            _jumpBtn = jumpBtn;
            _sneakBtn = sneakBtn;
            _sprintBtn = sprintBtn;
            _launchBtn = launchBtn;
            _modeHintLabel = modeHintLabel;

            CacheGaugeRect();
            InitializeTouchDetection();
            WireButtons();
            SyncSensitivitySlider();
            RefreshDeathLog();
            ApplyTouchVisibility();
            ForwardTapAudio();
        }

        public void SetUiTapAudio(AudioClip tapClip, AudioSource uiAudioSource = null)
        {
            _uiTapClip = tapClip;
            if (uiAudioSource != null)
            {
                _uiAudioSource = uiAudioSource;
            }

            ForwardTapAudio();
        }

        private void ForwardTapAudio()
        {
            if (_uiTapClip == null) return;
            _chewBtn?.SetTapClip(_uiTapClip, _uiAudioSource);
            _jumpBtn?.SetTapClip(_uiTapClip, _uiAudioSource);
            _sneakBtn?.SetTapClip(_uiTapClip, _uiAudioSource);
            _sprintBtn?.SetTapClip(_uiTapClip, _uiAudioSource);
            _launchBtn?.SetTapClip(_uiTapClip, _uiAudioSource);
        }

        private void PlayUiTap()
        {
            if (_uiAudioSource != null && _uiTapClip != null)
            {
                _uiAudioSource.PlayOneShot(_uiTapClip, 0.55f);
            }
        }

        private void Awake()
        {
            CacheGaugeRect();
            InitializeTouchDetection();
            WireButtons();
            SyncSensitivitySlider();
            ForwardTapAudio();
            ApplyTouchVisibility();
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

            ReleaseTouchInputs();
        }

        private void CacheGaugeRect()
        {
            if (_wheelGaugeRoot != null)
            {
                _wheelGaugeRoot.TryGetComponent(out _wheelGaugeRect);
            }
            else
            {
                _wheelGaugeRect = null;
            }
        }

        private void InitializeTouchDetection()
        {
            if (!_touchOverrideSet)
            {
                _touchControlsEnabled = Application.isMobilePlatform || Touchscreen.current != null;
            }
        }

        private void SyncSensitivitySlider()
        {
            if (_sensitivitySlider == null)
            {
                return;
            }

            float fallback = _cameraRig != null ? _cameraRig.Sensitivity : 0.16f;
            float saved = PlayerPrefs.GetFloat("SqueakOut_Sens", fallback);
            _sensitivitySlider.SetValueWithoutNotify(saved);
            _cameraRig?.SetSensitivity(saved);
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && (_deathManager == null || !_deathManager.IsDead))
            {
                if (kb.pKey.wasPressedThisFrame)
                {
                    if (_deathLogPanel != null && _deathLogPanel.activeSelf)
                    {
                        _deathLogPanel.SetActive(false);
                        ApplyTouchVisibility();
                    }
                    else
                    {
                        TogglePause();
                    }
                }
                else if (kb.lKey.wasPressedThisFrame && (_pausePanel == null || !_pausePanel.activeSelf))
                {
                    ToggleDeathLog();
                }
            }

            bool gameplayActive = Time.timeScale > 0f
                && (_deathManager == null || !_deathManager.IsDead)
                && (_pausePanel == null || !_pausePanel.activeSelf)
                && (_deathLogPanel == null || !_deathLogPanel.activeSelf);

            if (_touchControlsEnabled && gameplayActive)
            {
                UpdateTouchBridge();
            }
            else if (_wasTouchSpinning)
            {
                _wheelLauncher?.SetTouchSpin(false);
                _wasTouchSpinning = false;
            }

            if (_heartIcon != null)
            {
                float fear = _scareTrap != null ? _scareTrap.NormalizedFear : 0f;
                bool flashing = _scareTrap != null && _scareTrap.IsFlashing && !_scareTrap.IsDisabled;
                float beat = fear > 0.05f
                    ? 1f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * (6f + fear * 14f))) * (0.14f + fear * 0.25f)
                    : (flashing ? 1f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 8f)) * 0.08f : 1f);
                _heartIcon.transform.localScale = Vector3.one * beat;
                _heartIcon.color = Color.Lerp(new Color(0.95f, 0.72f, 0.72f), new Color(0.92f, 0.08f, 0.12f), fear);
            }

            if (_wheelLauncher != null && _wheelGaugeRoot != null && _wheelGaugeFill != null)
            {
                bool active = _wheelLauncher.IsCharging;
                if (_wheelGaugeRoot.activeSelf != active)
                {
                    _wheelGaugeRoot.SetActive(active);
                }

                if (active)
                {
                    float gauge = Mathf.Clamp01(_wheelLauncher.Gauge);
                    _wheelGaugeFill.fillAmount = gauge;
                    _wheelGaugeFill.color = _wheelLauncher.IsInSafeGreenZone
                        ? new Color(0.32f, 0.88f, 0.36f)
                        : (_wheelLauncher.IsInRedFanZone ? new Color(0.88f, 0.08f, 0.12f) : new Color(0.96f, 0.78f, 0.25f));

                    if (_wheelGaugeNeedle != null)
                    {
                        float halfW = _wheelGaugeRect != null ? _wheelGaugeRect.sizeDelta.x * 0.5f - 4f : 196f;
                        Vector2 needlePos = _wheelGaugeNeedle.anchoredPosition;
                        needlePos.x = Mathf.Lerp(-halfW, halfW, gauge);
                        _wheelGaugeNeedle.anchoredPosition = needlePos;
                    }
                }
            }
        }

        private void UpdateTouchBridge()
        {
            Vector2 move = _joystick != null ? _joystick.Value : Vector2.zero;
            bool jump = _jumpBtn != null && _jumpBtn.IsActive;
            bool chew = _chewBtn != null && _chewBtn.IsActive;
            bool sneak = _sneakBtn != null && _sneakBtn.IsActive;
            bool sprint = _sprintBtn != null && _sprintBtn.IsActive;

            if (_player != null)
            {
                _player.SetTouchInput(move, jump, chew, sneak, sprint);
            }

            bool hasChewTarget = _player != null && _player.HasChewTarget;
            _chewBtn?.SetHighlightPulse(hasChewTarget);

            bool launchPressed = _launchBtn != null && _launchBtn.ConsumePress();
            bool chewPressed = _chewBtn != null && _chewBtn.ConsumePress();
            bool jumpPressed = _jumpBtn != null && _jumpBtn.ConsumePress();

            if (_wheelLauncher == null)
            {
                _launchBtn?.SetHighlightPulse(false);
                return;
            }

            bool showLaunch = _wheelLauncher.IsPlayerNear || _wheelLauncher.IsMounted;
            if (_launchBtn != null && _launchBtn.gameObject.activeSelf != showLaunch)
            {
                _launchBtn.gameObject.SetActive(showLaunch);
            }

            bool pulseLaunch = (_wheelLauncher.IsMounted && _wheelLauncher.IsInSafeGreenZone)
                || (!_wheelLauncher.IsMounted && _wheelLauncher.IsPlayerNear);
            _launchBtn?.SetHighlightPulse(pulseLaunch);

            if (_wheelLauncher.IsMounted)
            {
                bool spinHeld = move.y > 0.25f || sprint;
                _wheelLauncher.SetTouchSpin(spinHeld);
                _wasTouchSpinning = spinHeld;

                if (launchPressed || jumpPressed)
                {
                    _wheelLauncher.TriggerLaunch();
                }
                else if (chewPressed)
                {
                    _wheelLauncher.TriggerMountOrInteract();
                }
            }
            else
            {
                if (_wasTouchSpinning)
                {
                    _wheelLauncher.SetTouchSpin(false);
                    _wasTouchSpinning = false;
                }

                if (_wheelLauncher.IsPlayerNear && (launchPressed || (chewPressed && !hasChewTarget)))
                {
                    _wheelLauncher.TriggerMountOrInteract();
                }
            }
        }

        private void WireButtons()
        {
            if (_pauseButton != null) { _pauseButton.onClick.RemoveAllListeners(); _pauseButton.onClick.AddListener(TogglePause); }
            if (_resumeButton != null) { _resumeButton.onClick.RemoveAllListeners(); _resumeButton.onClick.AddListener(Resume); }
            if (_restartCheckpointButton != null) { _restartCheckpointButton.onClick.RemoveAllListeners(); _restartCheckpointButton.onClick.AddListener(RestartCheckpoint); }
            if (_muteButton != null) { _muteButton.onClick.RemoveAllListeners(); _muteButton.onClick.AddListener(ToggleMute); }
            if (_touchToggleButton != null) { _touchToggleButton.onClick.RemoveAllListeners(); _touchToggleButton.onClick.AddListener(ToggleTouchControls); }
            if (_retryButton != null) { _retryButton.onClick.RemoveAllListeners(); _retryButton.onClick.AddListener(OnRetryClicked); }
            if (_deathLogToggleButton != null) { _deathLogToggleButton.onClick.RemoveAllListeners(); _deathLogToggleButton.onClick.AddListener(ToggleDeathLog); }
            if (_deathLogCloseButton != null) { _deathLogCloseButton.onClick.RemoveAllListeners(); _deathLogCloseButton.onClick.AddListener(ToggleDeathLog); }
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

        public void ToggleTouchControls()
        {
            PlayUiTap();
            SetTouchControlsVisible(!_touchControlsEnabled);
        }

        public void SetTouchControlsVisible(bool visible)
        {
            _touchOverrideSet = true;
            _touchControlsEnabled = visible;
            ApplyTouchVisibility();
        }

        private void ApplyTouchVisibility()
        {
            bool overlayOpen = (_deathManager != null && _deathManager.IsDead)
                || (_pausePanel != null && _pausePanel.activeSelf)
                || (_deathLogPanel != null && _deathLogPanel.activeSelf);

            bool shouldShowRoot = _touchControlsEnabled && !overlayOpen;
            if (_touchControlsRoot != null && _touchControlsRoot.activeSelf != shouldShowRoot)
            {
                _touchControlsRoot.SetActive(shouldShowRoot);
            }

            if (!shouldShowRoot)
            {
                ReleaseTouchInputs();
            }

            if (_launchBtn != null && !shouldShowRoot)
            {
                _launchBtn.gameObject.SetActive(false);
            }

            if (_touchToggleLabel != null)
            {
                _touchToggleLabel.text = _touchControlsEnabled ? "Touch HUD: ON" : "Touch HUD: OFF";
            }

            string targetHint = _touchControlsEnabled ? TouchHintText : DesktopHintText;
            if (_modeHintLabel != null && !string.Equals(_lastAppliedHint, targetHint, System.StringComparison.Ordinal))
            {
                _lastAppliedHint = targetHint;
                _modeHintLabel.text = targetHint;
            }

            _player?.SetTouchPromptsActive(_touchControlsEnabled);
        }

        private void ReleaseTouchInputs()
        {
            _joystick?.ResetStick();
            _chewBtn?.SetHighlightPulse(false);
            _launchBtn?.SetHighlightPulse(false);
            _chewBtn?.Release();
            _jumpBtn?.Release();
            _sneakBtn?.Release();
            _sprintBtn?.Release();
            _launchBtn?.Release();
            if (_chewBtn != null) _chewBtn.ConsumePress();
            if (_jumpBtn != null) _jumpBtn.ConsumePress();
            if (_launchBtn != null) _launchBtn.ConsumePress();

            _player?.SetTouchInput(Vector2.zero, false, false, false, false);
            if (_wasTouchSpinning)
            {
                _wheelLauncher?.SetTouchSpin(false);
                _wasTouchSpinning = false;
            }
        }

        private void SetCursorLocked(bool locked)
        {
            if (_cameraRig != null)
            {
                _cameraRig.SetCursorLocked(locked);
                return;
            }

            if (Application.isMobilePlatform)
            {
                return;
            }

            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void TogglePause()
        {
            PlayUiTap();
            bool show = _pausePanel != null && !_pausePanel.activeSelf;
            if (_pausePanel != null) _pausePanel.SetActive(show);
            Time.timeScale = show ? 0f : 1f;
            SetCursorLocked(!show);
            ApplyTouchVisibility();
        }

        public void Resume()
        {
            PlayUiTap();
            if (_pausePanel != null) _pausePanel.SetActive(false);
            Time.timeScale = 1f;
            SetCursorLocked(true);
            ApplyTouchVisibility();
        }

        public void RestartCheckpoint()
        {
            PlayUiTap();
            if (_pausePanel != null) _pausePanel.SetActive(false);
            Time.timeScale = 1f;
            _deathManager?.RetryCheckpoint();
            ApplyTouchVisibility();
        }

        public void ToggleMute()
        {
            PlayUiTap();
            _muted = !_muted;
            AudioListener.volume = _muted ? 0f : 1f;
            if (_muteLabel != null) _muteLabel.text = _muted ? "Audio: OFF" : "Audio: ON";
        }

        public void ToggleDeathLog()
        {
            if (_deathLogPanel == null) return;
            PlayUiTap();
            bool next = !_deathLogPanel.activeSelf;
            _deathLogPanel.SetActive(next);
            if (next) RefreshDeathLog();
            if (_pausePanel == null || !_pausePanel.activeSelf)
            {
                SetCursorLocked(!next);
            }

            ApplyTouchVisibility();
        }

        private void OnRetryClicked()
        {
            PlayUiTap();
            if (_deathOverlay != null) _deathOverlay.SetActive(false);
            if (_deathLogPanel != null) _deathLogPanel.SetActive(false);
            _deathManager?.RetryCheckpoint();
            ApplyTouchVisibility();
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

            SetCursorLocked(false);
            ApplyTouchVisibility();
        }

        private void HandleRespawn()
        {
            if (_deathOverlay != null) _deathOverlay.SetActive(false);
            if (_gameplayHudToHide != null) _gameplayHudToHide.SetActive(true);
            SetCursorLocked(true);
            ApplyTouchVisibility();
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
