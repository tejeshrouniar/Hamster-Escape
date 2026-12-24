using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HamsterEscape
{
    /// <summary>
    /// Pause flow + pause panel. Listens to InputReader.PausePressedEvent (keyboard Escape,
    /// gamepad Start, touch pause button) and toggles GameManager pause state.
    /// Also handles Cancel (Escape / gamepad East) while the completion panel is shown? No: completion ignores pause.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private InputReader input;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartCheckpointButton;
        [SerializeField] private Button restartRunButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Text controlsHelpText;

        private bool _panelShown;

        public bool IsPausePanelVisible => pausePanel != null && pausePanel.activeSelf;
        public Button ResumeButton => resumeButton;

        public void Configure(
            GameManager manager, InputReader reader, GameObject panel,
            Button resume, Button restartCheckpoint, Button restartRun, Button quit, Text controlsHelp)
        {
            gameManager = manager;
            input = reader;
            pausePanel = panel;
            resumeButton = resume;
            restartCheckpointButton = restartCheckpoint;
            restartRunButton = restartRun;
            quitButton = quit;
            controlsHelpText = controlsHelp;
        }

        private void Awake()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(OnResume);
            if (restartCheckpointButton != null) restartCheckpointButton.onClick.AddListener(OnRestartCheckpoint);
            if (restartRunButton != null) restartRunButton.onClick.AddListener(OnRestartRun);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuit);
        }

        private void OnEnable()
        {
            if (input == null) input = FindFirstObjectByType<InputReader>();
            if (input != null) input.PausePressedEvent += OnPausePressed;
            if (gameManager == null) gameManager = GameManager.Instance;
        }

        private void OnDisable()
        {
            if (input != null) input.PausePressedEvent -= OnPausePressed;
        }

        private void OnDestroy()
        {
            if (resumeButton != null) resumeButton.onClick.RemoveListener(OnResume);
            if (restartCheckpointButton != null) restartCheckpointButton.onClick.RemoveListener(OnRestartCheckpoint);
            if (restartRunButton != null) restartRunButton.onClick.RemoveListener(OnRestartRun);
            if (quitButton != null) quitButton.onClick.RemoveListener(OnQuit);
        }

        private void Start()
        {
            if (gameManager == null) gameManager = GameManager.Instance;
            if (pausePanel != null) pausePanel.SetActive(false);
            _panelShown = false;
        }

        private void OnPausePressed()
        {
            if (gameManager == null) gameManager = GameManager.Instance;
            if (gameManager == null) return;
            if (gameManager.State == GameState.Playing || gameManager.State == GameState.Paused)
                gameManager.TogglePause();
        }

        private void OnResume()
        {
            if (gameManager != null) gameManager.Resume();
        }

        private void OnRestartCheckpoint()
        {
            AudioManager.Play(SfxId.UiClick, 0.8f);
            if (gameManager != null) gameManager.RestartFromCheckpoint();
        }

        private void OnRestartRun()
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
            if (gameManager == null || pausePanel == null) return;

            bool show = gameManager.State == GameState.Paused;
            if (show != _panelShown)
            {
                _panelShown = show;
                pausePanel.SetActive(show);
                if (show) SelectResume();
            }
        }

        private void SelectResume()
        {
            if (resumeButton == null || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
        }
    }
}
