using HamsterEscape.Core;
using UnityEngine;

namespace HamsterEscape.ThreeD
{
    /// <summary>
    /// Giant low-poly human hand horror stalker hovering above the 3D cardboard box.
    /// Tracks Kittu ONLY when exposed in the open (not under a roofed cardboard tunnel!).
    /// Telegraphs with a shrinking/growing floor shadow &amp; trembling fingers, then SLAMS down!
    /// </summary>
    public sealed class HorrorHandStalker3D : MonoBehaviour
    {
        private enum State { Patrol, Telegraph, Slam, Hold, Retract }

        [SerializeField] private Hamster3DController _player;
        [SerializeField] private Hamster3DCamera _camera;
        [SerializeField] private Transform _handVisual;
        [SerializeField] private Transform _warningShadow;
        [SerializeField] private float _hoverHeight = 4.6f;
        [SerializeField] private float _detectRadius = 6.5f;
        [SerializeField] private float _followSpeed = 2.6f;
        [SerializeField] private float _telegraphSeconds = 1.05f;
        [SerializeField] private float _slamSeconds = 0.16f;
        [SerializeField] private float _holdSeconds = 0.65f;
        [SerializeField] private float _retractSeconds = 1.1f;
        [SerializeField] private float _grabRadius = 1.15f;

        private State _state = State.Patrol;
        private float _timer;
        private Vector3 _targetXZ;
        private Vector3 _slamStart;
        private Vector3 _shadowBaseScale = Vector3.one;
        private Vector3 _patrolCenter;

        public void Configure(Hamster3DController player, Hamster3DCamera cam, Transform handVisual, Transform warningShadow)
        {
            _player = player;
            _camera = cam;
            _handVisual = handVisual;
            _warningShadow = warningShadow;
            _patrolCenter = transform.position;
        }

        private void Awake()
        {
            _patrolCenter = transform.position;
            if (_warningShadow != null)
            {
                _shadowBaseScale = _warningShadow.localScale;
                _warningShadow.localScale = Vector3.zero;
            }
        }

        private void Update()
        {
            if (_player == null || Time.timeScale <= 0f)
            {
                return;
            }

            switch (_state)
            {
                case State.Patrol:
                    TickPatrol();
                    break;
                case State.Telegraph:
                    TickTelegraph();
                    break;
                case State.Slam:
                    TickSlam();
                    break;
                case State.Hold:
                    TickHold();
                    break;
                case State.Retract:
                    TickRetract();
                    break;
            }
        }

        private bool IsPlayerExposed()
        {
            // Raycast straight up from Kittu: if a roof/tunnel sits overhead, Kittu is SAFE & hidden!
            Vector3 origin = _player.transform.position + Vector3.up * 0.35f;
            if (Physics.Raycast(origin, Vector3.up, 2.2f, ~0, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            float dist = Vector2.Distance(
                new Vector2(_player.transform.position.x, _player.transform.position.z),
                new Vector2(_patrolCenter.x, _patrolCenter.z));
            return dist <= _detectRadius;
        }

        private void TickPatrol()
        {
            float px = _patrolCenter.x + Mathf.Sin(Time.time * 0.55f) * 3.0f;
            float pz = _patrolCenter.z + Mathf.Cos(Time.time * 0.38f) * 2.4f;
            transform.position = Vector3.Lerp(transform.position, new Vector3(px, _hoverHeight, pz), Time.deltaTime * 1.4f);

            if (_warningShadow != null) _warningShadow.localScale = Vector3.zero;

            if (IsPlayerExposed())
            {
                _state = State.Telegraph;
                _timer = 0f;
                _targetXZ = new Vector3(_player.transform.position.x, 0f, _player.transform.position.z);
                GameManager.Instance?.NotifyCaption("[the giant hand hears you...]");
            }
        }

        private void TickTelegraph()
        {
            _timer += Time.deltaTime;
            float t = Mathf.Clamp01(_timer / _telegraphSeconds);

            // Track Kittu slightly during the first half, then LOCK position so you can dodge!
            if (t < 0.65f && IsPlayerExposed())
            {
                _targetXZ = Vector3.Lerp(_targetXZ, new Vector3(_player.transform.position.x, 0f, _player.transform.position.z), Time.deltaTime * _followSpeed);
            }

            float shake = Mathf.Sin(Time.time * 42f) * 0.08f * t;
            transform.position = Vector3.Lerp(transform.position, new Vector3(_targetXZ.x + shake, _hoverHeight + 0.5f * t, _targetXZ.z), Time.deltaTime * 6f);

            if (_warningShadow != null)
            {
                _warningShadow.position = new Vector3(_targetXZ.x, 0.03f, _targetXZ.z);
                _warningShadow.localScale = _shadowBaseScale * Mathf.Lerp(0.3f, 1.15f, t);
            }

            if (_timer >= _telegraphSeconds)
            {
                _state = State.Slam;
                _timer = 0f;
                _slamStart = transform.position;
                GameManager.Instance?.NotifyCaption("[SLAM!]");
            }
        }

        private void TickSlam()
        {
            _timer += Time.deltaTime;
            float t = Mathf.Clamp01(_timer / _slamSeconds);
            float ease = t * t * t;
            transform.position = Vector3.Lerp(_slamStart, new Vector3(_targetXZ.x, 0.95f, _targetXZ.z), ease);

            if (_timer >= _slamSeconds)
            {
                _camera?.AddShake(0.28f, 0.35f);

                float playerDist = Vector2.Distance(
                    new Vector2(_player.transform.position.x, _player.transform.position.z),
                    new Vector2(_targetXZ.x, _targetXZ.z));
                if (playerDist <= _grabRadius)
                {
                    GameManager.Instance?.NotifyCaption("[caught by the hand!]");
                    _player.Respawn();
                }

                _state = State.Hold;
                _timer = 0f;
            }
        }

        private void TickHold()
        {
            _timer += Time.deltaTime;
            if (_timer >= _holdSeconds)
            {
                _state = State.Retract;
                _timer = 0f;
            }
        }

        private void TickRetract()
        {
            _timer += Time.deltaTime;
            float t = Mathf.Clamp01(_timer / _retractSeconds);
            transform.position = Vector3.Lerp(new Vector3(_targetXZ.x, 0.95f, _targetXZ.z), new Vector3(_targetXZ.x, _hoverHeight, _targetXZ.z), t);
            if (_warningShadow != null)
            {
                _warningShadow.localScale = _shadowBaseScale * (1f - t);
            }

            if (_timer >= _retractSeconds)
            {
                _state = State.Patrol;
                _timer = 0f;
            }
        }
    }
}
