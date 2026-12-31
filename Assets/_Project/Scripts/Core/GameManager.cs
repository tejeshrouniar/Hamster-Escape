using System;
using HamsterEscape.Data;
using HamsterEscape.UI;
using HamsterEscape.Utilities;
using UnityEngine;

#pragma warning disable UAL0010, UAL0013

namespace HamsterEscape.Core
{
    /// <summary>
    /// Single persistent application state owner (Architecture 6.1, 7.2, 7.3).
    /// Created once in Bootstrap via PF_Systems_AppRoot.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private GameConfig _gameConfig;
        [SerializeField] private InputReader _input;
        [SerializeField] private SceneLoader _sceneLoader;
        [SerializeField] private UIRoot _uiRoot;

        private SaveService _saveService;
        private PromptService _promptService;
        private GameState _state = GameState.Boot;
        private string _activeLevelId;

        public GameConfig Config => _gameConfig;
        public InputReader Input => _input;
        public SceneLoader Loader => _sceneLoader;
        public SaveService Save => _saveService;
        public PromptService Prompts => _promptService;
        public GameState State => _state;
        public string ActiveLevelId => _activeLevelId;

        public event Action<GameState> StateChanged;
        public event Action<LevelDefinition> LevelIntroStarted;
        public event Action<LevelResult> LevelCompleted;
        public event Action<int, int> SeedCollected;
        public event Action<string> CaptionRequested;
        public event Action<SettingsData> SettingsChanged;
        public event Action EndingStarted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (_input == null)
            {
                TryGetComponent(out _input);
            }

            if (_sceneLoader == null)
            {
                TryGetComponent(out _sceneLoader);
            }

            _saveService = new SaveService(_gameConfig);
            _saveService.SettingsChanged += HandleSettingsChanged;
            _saveService.Load();

            InputDeviceKind initialDevice = _input != null ? _input.ActiveDevice : InputDeviceKind.KeyboardMouse;
            _promptService = new PromptService(initialDevice);

            if (_input != null)
            {
                _input.ActiveDeviceChanged += HandleActiveDeviceChanged;
                _input.DisableGameplay();
            }
        }

        private void OnDestroy()
        {
            if (_saveService != null)
            {
                _saveService.SettingsChanged -= HandleSettingsChanged;
                _saveService.Flush();
            }

            if (_input != null)
            {
                _input.ActiveDeviceChanged -= HandleActiveDeviceChanged;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (_state == GameState.Playing && _input != null && _input.PausePressed)
            {
                SetPaused(true);
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (!pauseStatus)
            {
                return;
            }

            if (_state == GameState.Playing)
            {
                SetPaused(true);
            }

            _saveService?.Flush();
        }

        private void OnApplicationQuit()
        {
            _saveService?.Flush();
        }

        /// <summary>Assigns required dependencies for tests or programmatic bootstrap.</summary>
        public void ConfigureForTests(GameConfig config, InputReader input = null, SceneLoader loader = null, string saveDirectory = null)
        {
            _gameConfig = config;
            if (input != null)
            {
                if (_input != null)
                {
                    _input.ActiveDeviceChanged -= HandleActiveDeviceChanged;
                }

                _input = input;
                _input.ActiveDeviceChanged += HandleActiveDeviceChanged;
            }

            if (loader != null)
            {
                _sceneLoader = loader;
            }

            if (_saveService != null)
            {
                _saveService.SettingsChanged -= HandleSettingsChanged;
            }

            _saveService = new SaveService(_gameConfig, saveDirectory);
            _saveService.SettingsChanged += HandleSettingsChanged;
            _saveService.Load();
        }

        public void SetState(GameState nextState)
        {
            if (_state == nextState)
            {
                return;
            }

            _state = nextState;

            if (_state == GameState.Playing)
            {
                Time.timeScale = 1f;
                if (!Application.isMobilePlatform)
                {
                    Cursor.visible = false;
                    Cursor.lockState = CursorLockMode.Confined;
                }

                _input?.EnableGameplay();
            }
            else if (_state == GameState.Paused)
            {
                Time.timeScale = 0f;
                if (!Application.isMobilePlatform)
                {
                    Cursor.visible = true;
                    Cursor.lockState = CursorLockMode.None;
                }

                _input?.DisableGameplay();
                _promptService?.ClearAll();
            }
            else
            {
                Time.timeScale = 1f;
                if (!Application.isMobilePlatform)
                {
                    Cursor.visible = true;
                    Cursor.lockState = CursorLockMode.None;
                }

                _input?.DisableGameplay();
                if (_state == GameState.MainMenu || _state == GameState.Respawning)
                {
                    _promptService?.ClearAll();
                }
            }

            StateChanged?.Invoke(_state);
        }

        public void SetPaused(bool paused)
        {
            if (paused && _state == GameState.Playing)
            {
                SetState(GameState.Paused);
                _uiRoot?.ShowPause();
                _saveService?.Flush();
            }
            else if (!paused && _state == GameState.Paused)
            {
                SetState(GameState.Playing);
                _uiRoot?.ShowHud();
            }
        }

        public void LoadMainMenu()
        {
            _activeLevelId = null;
            _promptService?.ClearAll();
            SetState(GameState.Loading);
            _saveService?.Flush();

            string sceneName = _gameConfig != null ? _gameConfig.MainMenuSceneName : "MainMenu";
            if (_sceneLoader != null)
            {
                _sceneLoader.LoadScene(sceneName, _gameConfig, () =>
                {
                    SetState(GameState.MainMenu);
                    _uiRoot?.ShowMainMenu();
                });
            }
            else
            {
                SetState(GameState.MainMenu);
                _uiRoot?.ShowMainMenu();
            }
        }

        public void StartNewGame()
        {
            if (_gameConfig == null || _gameConfig.Levels.Count == 0)
            {
                Debug.LogWarning("[GameManager] Cannot start new game: no levels in GameConfig.", this);
                return;
            }

            StartLevel(_gameConfig.Levels[0].LevelId);
        }

        public void ContinueGame()
        {
            if (_gameConfig == null || _gameConfig.Levels.Count == 0)
            {
                return;
            }

            int index = LevelProgressRules.GetContinueLevelIndex(_saveService.Current);
            index = Mathf.Clamp(index, 0, _gameConfig.Levels.Count - 1);
            StartLevel(_gameConfig.Levels[index].LevelId);
        }

        public void StartLevel(string levelId)
        {
            if (_gameConfig == null)
            {
                Debug.LogWarning("[GameManager] Missing GameConfig.", this);
                return;
            }

            LevelDefinition def = _gameConfig.GetLevelById(levelId);
            if (def == null)
            {
                Debug.LogError($"[GameManager] Level id '{levelId}' not found in GameConfig.", this);
                return;
            }

            _activeLevelId = def.LevelId;
            _promptService?.ClearAll();
            SetState(GameState.Loading);

            if (_sceneLoader != null)
            {
                _sceneLoader.LoadScene(def.SceneName, _gameConfig, () =>
                {
                    SetState(GameState.LevelIntro);
                    _uiRoot?.ShowHud();
                    LevelIntroStarted?.Invoke(def);
                });
            }
            else
            {
                SetState(GameState.LevelIntro);
                _uiRoot?.ShowHud();
                LevelIntroStarted?.Invoke(def);
            }
        }

        public void ConfirmLevelIntro()
        {
            if (_state == GameState.LevelIntro)
            {
                SetState(GameState.Playing);
            }
        }

        public void NotifySeedCollected(int collected, int total)
        {
            SeedCollected?.Invoke(collected, total);
        }

        public void NotifyCaption(string captionText)
        {
            if (string.IsNullOrEmpty(captionText))
            {
                return;
            }

            if (_saveService != null && _saveService.Current.settings != null && !_saveService.Current.settings.captions)
            {
                return;
            }

            CaptionRequested?.Invoke(captionText);
        }

        public void CompleteActiveLevel(int seedsCollected, float timeSeconds)
        {
            if (string.IsNullOrEmpty(_activeLevelId))
            {
                return;
            }

            LevelResult result = _saveService.RecordLevelCompletion(_activeLevelId, seedsCollected, timeSeconds);
            LevelDefinition def = _gameConfig != null ? _gameConfig.GetLevelById(_activeLevelId) : null;

            if (def != null && def.IsFinalLevel)
            {
                SetState(GameState.Ending);
                _uiRoot?.ShowEnding();
                EndingStarted?.Invoke();
            }
            else
            {
                SetState(GameState.LevelComplete);
                _uiRoot?.ShowLevelComplete();
            }

            LevelCompleted?.Invoke(result);
        }

        private void HandleActiveDeviceChanged(InputDeviceKind device)
        {
            _promptService?.SetDevice(device);
        }

        private void HandleSettingsChanged(SettingsData settings)
        {
            SettingsChanged?.Invoke(settings);
        }
    }
}
