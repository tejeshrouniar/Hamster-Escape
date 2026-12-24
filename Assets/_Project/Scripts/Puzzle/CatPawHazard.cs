using HamsterEscape.Core;
using HamsterEscape.Data;
using HamsterEscape.Level;
using HamsterEscape.Player;
using UnityEngine;

namespace HamsterEscape.Puzzle
{
    /// <summary>
    /// Telegraphed fixed-cycle cat paw swipe hazard (T-305, PRD 6.5 &amp; 7.5).
    /// Safe during Idle/Telegraph/Recover; triggers respawn once per Active window.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class CatPawHazard : MonoBehaviour
    {
        public enum Phase
        {
            Idle = 0,
            Telegraph = 1,
            Active = 2,
            Recover = 3
        }

        [SerializeField] private LevelController _levelController;
        [SerializeField] private Transform _pawVisual;
        [SerializeField] private Vector3 _swipeOffset = new Vector3(0f, -1.6f, 0f);
        [SerializeField] private float _idleSeconds = 1.2f;
        [SerializeField] private float _telegraphSeconds = 0.8f;
        [SerializeField] private float _activeSeconds = 0.35f;
        [SerializeField] private float _recoverSeconds = 0.4f;

        private Phase _phase = Phase.Idle;
        private float _timer;
        private bool _hitThisWindow;
        private Vector3 _restLocalPos;

        public Phase CurrentPhase => _phase;
        public bool IsActive => _phase == Phase.Active;

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
            if (_pawVisual != null)
            {
                _restLocalPos = _pawVisual.localPosition;
            }
        }

        public void Advance(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            _timer += deltaTime;
            switch (_phase)
            {
                case Phase.Idle:
                    if (_timer >= _idleSeconds)
                    {
                        _timer = 0f;
                        _phase = Phase.Telegraph;
                        GameManager.Instance?.NotifyCaption("[cat growls]");
                    }

                    break;

                case Phase.Telegraph:
                    if (_timer >= _telegraphSeconds)
                    {
                        _timer = 0f;
                        _phase = Phase.Active;
                        _hitThisWindow = false;
                        GameManager.Instance?.NotifyCaption("[paw swipes]");
                    }

                    break;

                case Phase.Active:
                    if (_timer >= _activeSeconds)
                    {
                        _timer = 0f;
                        _phase = Phase.Recover;
                    }

                    break;

                case Phase.Recover:
                    if (_timer >= _recoverSeconds)
                    {
                        _timer = 0f;
                        _phase = Phase.Idle;
                    }

                    break;
            }

            UpdateVisual();
        }

        private void Update()
        {
            Advance(Time.deltaTime);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (_phase != Phase.Active || _hitThisWindow)
            {
                return;
            }

            if (other.TryGetComponent(out PlayerRespawner respawner))
            {
                _hitThisWindow = true;
                if (_levelController != null)
                {
                    _levelController.RequestRespawn(RespawnReason.CatPaw);
                }
                else
                {
                    respawner.Respawn();
                }
            }
        }

        private void UpdateVisual()
        {
            if (_pawVisual == null)
            {
                return;
            }

            switch (_phase)
            {
                case Phase.Telegraph:
                    float twitch = Mathf.Sin(_timer * 28f) * 0.06f;
                    _pawVisual.localPosition = _restLocalPos + new Vector3(twitch, 0f, 0f);
                    break;
                case Phase.Active:
                    float t = Mathf.Clamp01(_timer / Mathf.Max(0.05f, _activeSeconds));
                    _pawVisual.localPosition = Vector3.Lerp(_restLocalPos, _restLocalPos + _swipeOffset, t);
                    break;
                case Phase.Recover:
                    float r = Mathf.Clamp01(_timer / Mathf.Max(0.05f, _recoverSeconds));
                    _pawVisual.localPosition = Vector3.Lerp(_restLocalPos + _swipeOffset, _restLocalPos, r);
                    break;
                default:
                    _pawVisual.localPosition = _restLocalPos;
                    break;
            }
        }
    }
}
