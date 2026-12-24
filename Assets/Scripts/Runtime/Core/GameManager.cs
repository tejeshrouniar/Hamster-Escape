using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HamsterEscape
{
    [Serializable]
    public struct LevelResult
    {
        public float timeSeconds;
        public int seedsCollected;
        public int totalSeeds;
        public bool isNewBestTime;
        public float bestTimeSeconds;
        public int bestSeedCount;
        public int totalCompletions;
    }

    /// <summary>
    /// Owns the run: Playing / Paused / Respawning / Completing / Completed, collectible counts,
    /// checkpoint, hints/prompts/toasts, respawn flow, completion + JSON save.
    /// </summary>
    [DefaultExecutionOrder(-150)]
    public class GameManager : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private PlayerController player;
        [SerializeField] private CameraFollow2D cameraFollow;
        [SerializeField] private Checkpoint startingCheckpoint;
        [SerializeField] private float respawnDelay = 0.55f;
        [SerializeField] private float completionDelay = 0.7f;

        private readonly HashSet<string> _collectedSeedIds = new HashSet<string>();
        private readonly HashSet<SeedCollectible> _collectedSeeds = new HashSet<SeedCollectible>();
        private SaveData _save = new SaveData();
        private Coroutine _transitionRoutine;
        private Checkpoint _activeCheckpoint;
        private HintZone _hintOwner;
        private string _hintText = "";
        private string _interactionPrompt = "";

        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; } = GameState.Playing;
        public bool IsPlaying => State == GameState.Playing;
        public bool HasKey { get; private set; }
        public int SeedsCollected => _collectedSeeds.Count;
        public int TotalSeeds { get; private set; }
        public int ActiveCheckpointOrder { get; private set; } = -1;
        public Checkpoint ActiveCheckpoint => _activeCheckpoint;
        public float ElapsedSeconds { get; private set; }
        public string HintText => _hintText;
        public string InteractionPrompt => _interactionPrompt;
        public string ToastMessage { get; private set; } = "";
        public float ToastDuration { get; private set; } = 1.8f;
        public int ToastSerial { get; private set; }
        public int DeathFlashSerial { get; private set; }
        public LevelResult LastResult { get; private set; }
        public SaveData SaveSnapshot => _save.Clone();
        public bool HasCompletedAnyRun => _save.hasCompleted;
        public float BestTimeSeconds => _save.bestTimeSeconds;
        public int BestSeedCount => _save.bestSeedCount;
        public int TotalCompletions => _save.totalCompletions;

        public void Configure(InputReader reader, PlayerController playerController, CameraFollow2D followCamera, Checkpoint startCheckpoint)
        {
            input = reader;
            player = playerController;
            cameraFollow = followCamera;
            startingCheckpoint = startCheckpoint;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            _save = SaveSystem.Load();
            State = GameState.Playing;
            ElapsedSeconds = 0f;

            if (input == null) input = FindFirstObjectByType<InputReader>();
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (cameraFollow == null && Camera.main != null) cameraFollow = Camera.main.GetComponent<CameraFollow2D>();
            if (startingCheckpoint == null)
            {
                var allCheckpoints = FindObjectsByType<Checkpoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < allCheckpoints.Length; i++)
                {
                    if (allCheckpoints[i].Order == 0)
                    {
                        startingCheckpoint = allCheckpoints[i];
                        break;
                    }
                }
            }

            var seeds = FindObjectsByType<SeedCollectible>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            TotalSeeds = seeds.Length;

            _activeCheckpoint = startingCheckpoint;
            if (_activeCheckpoint != null)
            {
                ActiveCheckpointOrder = _activeCheckpoint.Order;
                _activeCheckpoint.SetActivated(true);
            }
        }

        private void Start()
        {
            cameraFollow?.SnapToTarget();
            ShowToast("The cage is open! Time to escape.", 2.4f);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                Time.timeScale = 1f;
            }
        }

        private void Update()
        {
            if (State == GameState.Playing)
                ElapsedSeconds += Time.deltaTime;
        }

        // ---- HUD / prompt / hint state --------------------------------------------------

        public void SetInteractionPrompt(string prompt)
        {
            _interactionPrompt = prompt ?? "";
        }

        public void SetHint(string text, HintZone owner)
        {
            if (owner == null) return;
            _hintOwner = owner;
            _hintText = text ?? "";
        }

        public void ClearHint(HintZone owner)
        {
            if (owner == null || _hintOwner != owner) return;
            _hintOwner = null;
            _hintText = "";
        }

        public void ShowToast(string message, float duration = 1.8f)
        {
            ToastMessage = message ?? "";
            ToastDuration = Mathf.Max(0.2f, duration);
            ToastSerial++;
        }

        // ---- Collectibles ---------------------------------------------------------------

        public void CollectSeed(SeedCollectible seed)
        {
            if (seed == null) return;
            if (_collectedSeeds.Contains(seed)) return;
            if (!_collectedSeedIds.Add(seed.SeedId)) return;
            _collectedSeeds.Add(seed);
            AudioManager.Play(SfxId.Seed, 0.9f);
            if (SeedsCollected >= TotalSeeds && TotalSeeds > 0)
                ShowToast("Every seed collected!", 2.0f);
        }

        public void GrantKey()
        {
            if (HasKey) return;
            HasKey = true;
            AudioManager.Play(SfxId.Key, 0.9f);
            ShowToast("Brass key collected! Head for the pet door.", 2.2f);
        }

        public void ReachCheckpoint(Checkpoint checkpoint)
        {
            if (checkpoint == null || State != GameState.Playing) return;
            if (checkpoint.Order <= ActiveCheckpointOrder) return;
            _activeCheckpoint = checkpoint;
            ActiveCheckpointOrder = checkpoint.Order;
            checkpoint.SetActivated(true);
            AudioManager.Play(SfxId.Checkpoint, 0.9f);
            ShowToast("Checkpoint reached!", 1.5f);
        }

        // ---- Respawn / hazard -----------------------------------------------------------

        public void PlayerHitHazard(string message = null)
        {
            if (State != GameState.Playing) return;
            BeginRespawn(string.IsNullOrEmpty(message) ? "Ouch! Back to the checkpoint." : message, true);
        }

        public void PlayerFell()
        {
            if (State != GameState.Playing) return;
            BeginRespawn("Mind the gap! Back to the checkpoint.", false);
        }

        private void BeginRespawn(string message, bool hazardSound)
        {
            SetState(GameState.Respawning);
            player?.SetFrozen(true);
            input?.ResetTouchInputs();
            SetInteractionPrompt("");
            if (hazardSound) AudioManager.Play(SfxId.Hazard, 0.9f);
            ShowToast(message, 1.4f);
            DeathFlashSerial++;
            _transitionRoutine = StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            yield return new WaitForSeconds(respawnDelay);
            Vector3 spawn = _activeCheckpoint != null ? _activeCheckpoint.SpawnPosition : (player != null ? player.InitialPosition : Vector3.zero);
            player?.RespawnAt(spawn);
            SetState(GameState.Playing);
            AudioManager.Play(SfxId.Respawn, 0.8f);
            _transitionRoutine = null;
        }

        // ---- Completion -----------------------------------------------------------------

        public void CompleteLevel()
        {
            if (State != GameState.Playing) return;
            SetState(GameState.Completing);
            SetInteractionPrompt("");
            input?.ResetTouchInputs();
            player?.SetFrozen(true);
            _transitionRoutine = StartCoroutine(CompleteRoutine());
        }

        private IEnumerator CompleteRoutine()
        {
            AudioManager.Play(SfxId.Complete, 0.9f);
            yield return new WaitForSeconds(completionDelay);

            var result = new LevelResult
            {
                timeSeconds = ElapsedSeconds,
                seedsCollected = SeedsCollected,
                totalSeeds = TotalSeeds,
                isNewBestTime = !_save.hasCompleted || ElapsedSeconds < _save.bestTimeSeconds,
                bestSeedCount = Mathf.Max(_save.bestSeedCount, SeedsCollected),
                totalCompletions = _save.totalCompletions + 1
            };

            if (!_save.hasCompleted || ElapsedSeconds < _save.bestTimeSeconds)
            {
                _save.bestTimeSeconds = ElapsedSeconds;
                _save.hasCompleted = true;
            }
            if (SeedsCollected > _save.bestSeedCount)
                _save.bestSeedCount = SeedsCollected;
            _save.totalCompletions += 1;

            result.bestTimeSeconds = _save.bestTimeSeconds;
            result.bestSeedCount = _save.bestSeedCount;
            result.totalCompletions = _save.totalCompletions;
            LastResult = result;

            SaveSystem.Save(_save);
            _transitionRoutine = null;
            SetState(GameState.Completed);
        }

        // ---- Pause / restart / quit -----------------------------------------------------

        public void TogglePause()
        {
            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            SetState(GameState.Paused);
            Time.timeScale = 0f;
            input?.ResetTouchInputs();
            SetInteractionPrompt("");
            AudioManager.Play(SfxId.Pause, 0.8f);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
            AudioManager.Play(SfxId.UiClick, 0.8f);
        }

        /// <summary>From the pause menu: reset the cheese, respawn at the active checkpoint, keep seeds/key.</summary>
        public void RestartFromCheckpoint()
        {
            if (State == GameState.Completed) return;
            if (_transitionRoutine != null)
            {
                StopCoroutine(_transitionRoutine);
                _transitionRoutine = null;
            }

            Time.timeScale = 1f;
            var weights = FindObjectsByType<PushableWeight>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < weights.Length; i++)
                weights[i].ResetToStart();

            Vector3 spawn = _activeCheckpoint != null ? _activeCheckpoint.SpawnPosition : (player != null ? player.InitialPosition : Vector3.zero);
            if (player != null)
            {
                player.SetFrozen(false);
                player.RespawnAt(spawn);
            }
            SetInteractionPrompt("");
            SetState(GameState.Playing);
            ShowToast("Back to the last checkpoint.", 1.4f);
        }

        public void RestartLevel()
        {
            Time.timeScale = 1f;
            var scene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(scene.buildIndex >= 0 ? scene.buildIndex : 0);
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void SetState(GameState newState)
        {
            State = newState;
        }
    }
}
