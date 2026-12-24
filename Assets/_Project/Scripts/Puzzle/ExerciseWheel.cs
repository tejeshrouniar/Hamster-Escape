using HamsterEscape.Core;
using HamsterEscape.Interaction;
using HamsterEscape.Player;
using UnityEngine;

namespace HamsterEscape.Puzzle
{
    /// <summary>
    /// Interactive exercise wheel backed by WheelChargeModel (T-303, PRD 6.5).
    /// Supports an optional ChewableTrigger jam wedge that must be chewed free before mounting.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class ExerciseWheel : MonoBehaviour
    {
        [SerializeField] private PuzzleGate _targetGate;
        [SerializeField] private Transform _wheelVisual;
        [SerializeField] private ChewableTrigger _jamWedge;
        [SerializeField] private float _chargeSeconds = 4.0f;
        [SerializeField] private float _graceSeconds = 1.0f;
        [SerializeField] private float _decayPerSecond = 0.25f;

        private WheelChargeModel _model;
        private PlayerController _mountedPlayer;
        private PlayerController _nearbyPlayer;
        private bool _playerInRange;

        public float NormalizedCharge => _model != null ? _model.NormalizedCharge : 0f;
        public bool IsLatched => _model != null && _model.IsLatched;
        public bool IsMounted => _mountedPlayer != null;
        public bool IsJammed => _jamWedge != null && !_jamWedge.IsCompleted;

        private void Awake()
        {
            _model = new WheelChargeModel(_chargeSeconds, _graceSeconds, _decayPerSecond);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out PlayerController player))
            {
                _playerInRange = true;
                _nearbyPlayer = player;
                if (!IsLatched)
                {
                    string prompt = IsJammed
                        ? "Wheel is jammed! Hold {Chew} on the wedge."
                        : "Press {Interact} to use wheel";
                    GameManager.Instance?.Prompts?.Show(this, prompt);
                }
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.TryGetComponent(out PlayerController player) && player == _nearbyPlayer)
            {
                _playerInRange = false;
                _nearbyPlayer = null;
                GameManager.Instance?.Prompts?.Hide(this);
            }
        }

        private void Update()
        {
            if (_model == null || IsLatched)
            {
                return;
            }

            IGameInput input = GameManager.Instance != null ? GameManager.Instance.Input : null;
            if (input == null)
            {
                return;
            }

            if (_mountedPlayer == null)
            {
                if (_playerInRange && _nearbyPlayer != null && input.InteractPressed && !IsJammed)
                {
                    Mount(_nearbyPlayer);
                }

                _model.Tick(Time.deltaTime, isRunning: false);
                return;
            }

            if (input.InteractPressed || input.JumpPressed)
            {
                Dismount();
                return;
            }

            float runAxis = Mathf.Abs(input.Move.x);
            bool running = runAxis > 0.15f;

            if (running && _wheelVisual != null)
            {
                _wheelVisual.Rotate(0f, 0f, -input.Move.x * 260f * Time.deltaTime);
            }

            bool justLatched = _model.Tick(Time.deltaTime, running);
            if (justLatched)
            {
                _targetGate?.OpenAndLatch();
                GameManager.Instance?.NotifyCaption("Gate opened!");
                Dismount();
            }
        }

        private void Mount(PlayerController player)
        {
            _mountedPlayer = player;
            _mountedPlayer.SetMounted(true);
            _mountedPlayer.transform.position = transform.position;
            GameManager.Instance?.Prompts?.Show(this, "Hold {Move} to spin wheel  •  {Jump} to exit");
        }

        private void Dismount()
        {
            if (_mountedPlayer != null)
            {
                _mountedPlayer.SetMounted(false);
                _mountedPlayer = null;
            }

            GameManager.Instance?.Prompts?.Hide(this);
        }
    }
}
