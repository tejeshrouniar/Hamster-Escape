using HamsterEscape.Core;
using HamsterEscape.Data;
using HamsterEscape.Player;
using UnityEngine;

namespace HamsterEscape.Level
{
    /// <summary>
    /// Coordinates a single playable level scene: seeds, timer, state handoff, and completion.
    /// Also auto-starts Playing mode when launched directly from the Unity Editor Play button.
    /// </summary>
    public sealed class LevelController : MonoBehaviour
    {
        [SerializeField] private LevelDefinition _levelDefinition;
        [SerializeField] private PlayerController _player;
        [SerializeField] private PlayerChewer _chewer;
        [SerializeField] private CameraFollow2D _cameraFollow;

        private int _seedsCollected;
        private int _totalSeeds = 3;
        private float _elapsedSeconds;
        private bool _completed;
        private bool _isRespawning;

        public int SeedsCollected => _seedsCollected;
        public int TotalSeeds => _totalSeeds;
        public float ElapsedSeconds => _elapsedSeconds;
        public bool IsCompleted => _completed;
        public string DisplayTitle => _levelDefinition != null ? _levelDefinition.DisplayTitle : "Level";

        public void Configure(LevelDefinition definition, PlayerController player, PlayerChewer chewer, CameraFollow2D cameraFollow)
        {
            _levelDefinition = definition;
            _player = player;
            _chewer = chewer;
            _cameraFollow = cameraFollow;
            _totalSeeds = _levelDefinition != null ? _levelDefinition.SeedCount : 3;
        }

        private void Start()
        {
            if (_levelDefinition != null)
            {
                _totalSeeds = _levelDefinition.SeedCount;
            }

            if (GameManager.Instance != null)
            {
                if (_player != null && GameManager.Instance.Input != null)
                {
                    _player.SetInput(GameManager.Instance.Input);
                }

                if (_chewer != null && GameManager.Instance.Input != null)
                {
                    _chewer.SetInput(GameManager.Instance.Input);
                }

                // Direct Play-in-Editor convenience: move from Boot/LevelIntro straight to Playing.
                if (GameManager.Instance.State == GameState.Boot || GameManager.Instance.State == GameState.LevelIntro)
                {
                    GameManager.Instance.SetState(GameState.Playing);
                }

                GameManager.Instance.NotifySeedCollected(_seedsCollected, _totalSeeds);
            }

            if (_cameraFollow != null)
            {
                _cameraFollow.SnapToTarget();
            }
        }

        private void Update()
        {
            if (_completed)
            {
                return;
            }

            if (GameManager.Instance == null || GameManager.Instance.State == GameState.Playing)
            {
                _elapsedSeconds += Time.deltaTime;

                if (UnityEngine.InputSystem.Keyboard.current != null &&
                    UnityEngine.InputSystem.Keyboard.current.rKey.wasPressedThisFrame)
                {
                    RequestRespawn(RespawnReason.RestartCheckpoint);
                }
            }
        }

        public void CollectSeed()
        {
            _seedsCollected++;
            GameManager.Instance?.NotifySeedCollected(_seedsCollected, _totalSeeds);
            GameManager.Instance?.NotifyCaption($"Seed {_seedsCollected}/{_totalSeeds}!");
        }

        public void CompleteLevel()
        {
            if (_completed)
            {
                return;
            }

            _completed = true;
            GameManager.Instance?.NotifyCaption("Level Complete!");

            if (GameManager.Instance != null)
            {
                string levelId = !string.IsNullOrEmpty(GameManager.Instance.ActiveLevelId)
                    ? GameManager.Instance.ActiveLevelId
                    : (_levelDefinition != null ? _levelDefinition.LevelId : null);

                if (!string.IsNullOrEmpty(levelId))
                {
                    GameManager.Instance.CompleteActiveLevel(_seedsCollected, _elapsedSeconds);
                }
                else
                {
                    GameManager.Instance.SetState(GameState.LevelComplete);
                }
            }
        }

        /// <summary>
        /// Respawns Kittu at the active checkpoint while preserving puzzle state (T-205).
        /// </summary>
        public void RequestRespawn(RespawnReason reason = RespawnReason.KillLine)
        {
            if (_isRespawning || _player == null)
            {
                return;
            }

            StartCoroutine(RespawnRoutine(reason));
        }

        private System.Collections.IEnumerator RespawnRoutine(RespawnReason reason)
        {
            _isRespawning = true;
            float fadeOut = GameManager.Instance != null && GameManager.Instance.Config != null
                ? GameManager.Instance.Config.RespawnFadeOutSeconds
                : 0.35f;
            float fadeIn = GameManager.Instance != null && GameManager.Instance.Config != null
                ? GameManager.Instance.Config.RespawnFadeInSeconds
                : 0.35f;

            GameManager.Instance?.SetState(GameState.Respawning);

            yield return new WaitForSecondsRealtime(fadeOut);

            if (_player.TryGetComponent(out PlayerRespawner respawner))
            {
                respawner.Respawn();
            }

            _cameraFollow?.SnapToTarget();

            MonoBehaviour[] all = FindObjectsByType<MonoBehaviour>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is IRespawnListener listener)
                {
                    listener.OnPlayerRespawn(reason);
                }
            }

            yield return new WaitForSecondsRealtime(fadeIn);

            GameManager.Instance?.SetState(GameState.Playing);
            _isRespawning = false;
        }
    }
}
