using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HamsterEscape
{
    /// <summary>
    /// Polls GameManager state and serials (no event ordering issues) to drive the HUD:
    /// seed counter, key indicator, run timer, hint / interaction prompt, toast, respawn flash
    /// and the level-complete summary panel.
    /// </summary>
    public class HudController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameManager gameManager;

        [Header("Top bar")]
        [SerializeField] private Text seedText;
        [SerializeField] private Image keyIcon;
        [SerializeField] private Text keyLabel;
        [SerializeField] private Text timerText;

        [Header("Hint / prompt")]
        [SerializeField] private GameObject hintPanel;
        [SerializeField] private Text hintText;

        [Header("Toast")]
        [SerializeField] private CanvasGroup toastGroup;
        [SerializeField] private Text toastText;

        [Header("Respawn flash")]
        [SerializeField] private Image deathFlash;
        [SerializeField] private float flashPeakAlpha = 0.55f;
        [SerializeField] private float flashFadeSpeed = 2.4f;

        [Header("Completion panel")]
        [SerializeField] private GameObject completionPanel;
        [SerializeField] private Text completionStatsText;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button completionQuitButton;

        private static readonly Color KeyBright = new Color(1f, 0.85f, 0.35f, 1f);
        private static readonly Color KeyDim = new Color(1f, 1f, 1f, 0.28f);

        private int _lastToastSerial = -1;
        private float _toastTimer;
        private int _lastDeathSerial;
        private float _flashAlpha;
        private bool _timerInitialized;
        private string _lastTimerText;
        private string _lastSeedText;
        private bool _lastHasKey;
        private bool _lastCompletionVisible;
        private int _lastShownSeeds = -1;

        public void Configure(
            GameManager manager,
            Text seeds, Image key, Text keyLabelText, Text timer,
            GameObject hintRoot, Text hintBody,
            CanvasGroup toast, Text toastLabel,
            Image flash,
            GameObject completion, Text completionStats,
            Button playAgain, Button quit)
        {
            gameManager = manager;
            seedText = seeds;
            keyIcon = key;
            keyLabel = keyLabelText;
            timerText = timer;
            hintPanel = hintRoot;
            hintText = hintBody;
            toastGroup = toast;
            toastText = toastLabel;
            deathFlash = flash;
            completionPanel = completion;
            completionStatsText = completionStats;
            playAgainButton = playAgain;
            completionQuitButton = quit;
        }

        private void Awake()
        {
            if (playAgainButton != null) playAgainButton.onClick.AddListener(OnPlayAgain);
            if (completionQuitButton != null) completionQuitButton.onClick.AddListener(OnQuit);
        }

        private void OnDestroy()
        {
            if (playAgainButton != null) playAgainButton.onClick.RemoveListener(OnPlayAgain);
            if (completionQuitButton != null) completionQuitButton.onClick.RemoveListener(OnQuit);
        }

        private void Start()
        {
            if (gameManager == null) gameManager = GameManager.Instance;
            if (deathFlash != null)
            {
                _flashAlpha = 0f;
                var c = deathFlash.color; c.a = 0f; deathFlash.color = c;
                deathFlash.raycastTarget = false;
            }
            if (completionPanel != null) completionPanel.SetActive(false);
            if (toastGroup != null) { toastGroup.alpha = 0f; toastGroup.blocksRaycasts = false; toastGroup.interactable = false; }
            if (hintPanel != null) hintPanel.SetActive(false);
        }

        private void OnPlayAgain()
        {
            AudioManager.Play(SfxId.UiClick, 0.8f);
            if (gameManager != null) gameManager.RestartLevel();
        }

        private void OnQuit()
        {
            AudioManager.Play(SfxId.UiClick, 0.8f);
            if (gameManager != null) gameManager.QuitGame();
        }

        private void Update()
        {
            if (gameManager == null) gameManager = GameManager.Instance;
            if (gameManager == null) return;

            float dt = Time.unscaledDeltaTime;

            UpdateTopBar();
            UpdateHints();
            UpdateToast(dt);
            UpdateDeathFlash(dt);
            UpdateCompletionPanel();
        }

        private void UpdateTopBar()
        {
            if (seedText != null)
            {
                string text = gameManager.SeedsCollected + " / " + gameManager.TotalSeeds;
                if (text != _lastSeedText)
                {
                    _lastSeedText = text;
                    seedText.text = text;
                }
            }

            if (keyIcon != null)
            {
                bool has = gameManager.HasKey;
                if (has != _lastHasKey)
                {
                    _lastHasKey = has;
                    keyIcon.color = has ? KeyBright : KeyDim;
                    if (keyLabel != null) keyLabel.color = has ? KeyBright : new Color(1f, 1f, 1f, 0.45f);
                }
            }

            if (timerText != null)
            {
                string text = FormatTime(gameManager.ElapsedSeconds);
                if (text != _lastTimerText)
                {
                    _lastTimerText = text;
                    timerText.text = text;
                }
            }
        }

        public static string FormatTime(float seconds)
        {
            if (seconds < 0f) seconds = 0f;
            int totalSeconds = Mathf.FloorToInt(seconds);
            int minutes = totalSeconds / 60;
            int secs = totalSeconds % 60;
            return minutes.ToString("00") + ":" + secs.ToString("00");
        }

        public static string FormatTimePrecise(float seconds)
        {
            if (seconds < 0f) seconds = 0f;
            int minutes = Mathf.FloorToInt(seconds / 60f);
            float secs = seconds - minutes * 60f;
            return minutes.ToString("00") + ":" + secs.ToString("00.0");
        }

        private void UpdateHints()
        {
            if (hintPanel == null) return;

            string prompt = gameManager.InteractionPrompt;
            string hint = gameManager.HintText;
            string message;
            if (!string.IsNullOrEmpty(prompt))
                message = "[E] " + prompt;
            else
                message = hint ?? "";

            bool show = !string.IsNullOrEmpty(message) && (gameManager.IsPlaying);
            if (hintPanel.activeSelf != show)
                hintPanel.SetActive(show);
            if (show && hintText != null && hintText.text != message)
                hintText.text = message;
        }

        private void UpdateToast(float dt)
        {
            if (toastGroup == null) return;

            if (gameManager.ToastSerial != _lastToastSerial)
            {
                _lastToastSerial = gameManager.ToastSerial;
                _toastTimer = gameManager.ToastDuration;
                if (toastText != null) toastText.text = gameManager.ToastMessage;
            }

            float target = 0f;
            if (_toastTimer > 0f)
            {
                _toastTimer -= dt;
                target = _toastTimer > 0.25f ? 1f : Mathf.Clamp01(_toastTimer / 0.25f);
            }
            toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, target, dt * 6f);
        }

        private void UpdateDeathFlash(float dt)
        {
            if (deathFlash == null) return;

            if (gameManager.DeathFlashSerial != _lastDeathSerial)
            {
                _lastDeathSerial = gameManager.DeathFlashSerial;
                _flashAlpha = flashPeakAlpha;
            }

            if (_flashAlpha > 0f || deathFlash.color.a > 0f)
            {
                _flashAlpha = Mathf.MoveTowards(_flashAlpha, 0f, dt * flashFadeSpeed);
                var c = deathFlash.color;
                c.a = Mathf.Max(_flashAlpha, Mathf.MoveTowards(c.a, 0f, dt * flashFadeSpeed));
                deathFlash.color = c;
            }
        }

        private void UpdateCompletionPanel()
        {
            if (completionPanel == null) return;
            bool show = gameManager.State == GameState.Completed;
            if (show != _lastCompletionVisible)
            {
                _lastCompletionVisible = show;
                completionPanel.SetActive(show);
            }
            if (!show) return;

            if (completionStatsText != null && _lastShownSeeds != gameManager.TotalCompletions)
            {
                _lastShownSeeds = gameManager.TotalCompletions;
                var r = gameManager.LastResult;
                string newBest = r.isNewBestTime ? "  (New best!)" : "";
                completionStatsText.text =
                    "Time: " + FormatTimePrecise(r.timeSeconds) + newBest + "\n" +
                    "Seeds: " + r.seedsCollected + " / " + r.totalSeeds + "\n" +
                    "Best time: " + FormatTimePrecise(r.bestTimeSeconds) + "\n" +
                    "Best seeds: " + r.bestSeedCount + " / " + r.totalSeeds + "\n" +
                    "Escapes: " + r.totalCompletions;
            }
        }

        /// <summary>Test hook: forces the cached completion text to refresh on the next Update.</summary>
        public void InvalidateCaches()
        {
            _lastSeedText = null;
            _lastTimerText = null;
            _lastHasKey = !gameManager.HasKey;
            _lastCompletionVisible = false;
            _lastShownSeeds = -1;
            _lastToastSerial = -1;
        }
    }
}
