using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Giant stalking human hand (Death #1: Pancake Protocol) built cleanly for SqueakPlayer + SqueakCameraRig.
    /// Patrols overhead, telegraphs with shadow &amp; shake, slams down, re-checks SafeCoverZone at impact!
    /// </summary>
    public sealed class HandFlattenHazardBridge : HazardBase
    {
        private enum State { Patrol, Telegraph, Slam, Hold, Retract }

        [SerializeField] private SqueakPlayer _player;
        [SerializeField] private SqueakCameraRig _camera;
        [SerializeField] private Transform _warningShadow;
        [SerializeField] private float _hoverHeight = 4.6f;
        [SerializeField] private float _detectRadius = 7.2f;
        [SerializeField] private float _grabRadius = 1.15f;
        [SerializeField] private float _telegraphSeconds = 1.1f;
        [SerializeField] private float _slamSeconds = 0.16f;
        [SerializeField] private float _holdSeconds = 0.65f;
        [SerializeField] private float _retractSeconds = 1.0f;
        [SerializeField] private ParticleSystem _slamDust;

        private State _state = State.Patrol;
        private float _timer;
        private Vector3 _center;
        private Vector3 _targetXZ;
        private Vector3 _slamStart;
        private Vector3 _shadowScale = new Vector3(2.4f, 0.02f, 2.4f);

        public void Configure(
            SqueakPlayer player, SqueakCameraRig cam, Transform warningShadow,
            AudioClip slamClip = null, float detectRadius = 7.2f, ParticleSystem slamDust = null)
        {
            _player = player;
            _camera = cam;
            _warningShadow = warningShadow;
            _deathSfx = slamClip;
            _detectRadius = detectRadius;
            if (slamDust != null) _slamDust = slamDust;
            if (_warningShadow != null)
            {
                _shadowScale = _warningShadow.localScale;
                _warningShadow.localScale = Vector3.zero;
            }
        }

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.PancakeProtocol;
            _respectOverheadCover = true;
            _center = transform.position;
            if (_player == null) _player = FindAnyObjectByType<SqueakPlayer>();
            if (_camera == null) _camera = FindAnyObjectByType<SqueakCameraRig>();
            if (_warningShadow != null)
            {
                _shadowScale = _warningShadow.localScale;
                _warningShadow.localScale = Vector3.zero;
            }
        }

        private void Update()
        {
            if (_player == null || Time.timeScale <= 0f) return;

            // Keep retracting cleanly even while player is locked (dead) so the Hand never blocks the Death Camera.
            if (_player.IsLocked && _state != State.Retract)
            {
                if (_warningShadow != null) _warningShadow.localScale = Vector3.zero;
                if (_state == State.Slam || _state == State.Hold)
                {
                    _state = State.Retract;
                    _timer = 0f;
                }
                else
                {
                    return;
                }
            }

            switch (_state)
            {
                case State.Patrol:
                    bool inZone = Vector2.Distance(
                        new Vector2(_player.transform.position.x, _player.transform.position.z),
                        new Vector2(_center.x, _center.z)) <= _detectRadius;
                    bool sheltered = Puzzles.SafeCoverZone.IsPlayerSheltered(_player) || IsPlayerUnderCover(_player.transform);
                    Vector3 patrolTarget = inZone && !sheltered
                        ? new Vector3(_player.transform.position.x, _hoverHeight, _player.transform.position.z)
                        : new Vector3(_center.x + Mathf.Sin(Time.time * 0.6f) * 3.0f, _hoverHeight, _center.z + Mathf.Cos(Time.time * 0.4f) * 2.5f);
                    transform.position = Vector3.Lerp(transform.position, patrolTarget, Time.deltaTime * (inZone ? 2.6f : 1.4f));
                    if (_warningShadow != null) _warningShadow.localScale = Vector3.zero;
                    if (!sheltered && inZone)
                    {
                        _state = State.Telegraph;
                        _timer = 0f;
                        _targetXZ = new Vector3(_player.transform.position.x, 0f, _player.transform.position.z);
                    }
                    break;

                case State.Telegraph:
                    _timer += Time.deltaTime;
                    float t = Mathf.Clamp01(_timer / _telegraphSeconds);
                    if (t < 0.65f && !Puzzles.SafeCoverZone.IsPlayerSheltered(_player) && !IsPlayerUnderCover(_player.transform))
                    {
                        _targetXZ = Vector3.Lerp(_targetXZ, new Vector3(_player.transform.position.x, 0f, _player.transform.position.z), Time.deltaTime * 2.8f);
                    }

                    transform.position = Vector3.Lerp(
                        transform.position,
                        new Vector3(_targetXZ.x + Mathf.Sin(Time.time * 40f) * 0.08f * t, _hoverHeight + 0.4f * t, _targetXZ.z),
                        Time.deltaTime * 6f);
                    if (_warningShadow != null)
                    {
                        _warningShadow.position = new Vector3(_targetXZ.x, 0.03f, _targetXZ.z);
                        _warningShadow.localScale = _shadowScale * Mathf.Lerp(0.3f, 1.15f, t);
                    }

                    if (_timer >= _telegraphSeconds)
                    {
                        _state = State.Slam;
                        _timer = 0f;
                        _slamStart = transform.position;
                    }
                    break;

                case State.Slam:
                    _timer += Time.deltaTime;
                    float s = Mathf.Clamp01(_timer / _slamSeconds);
                    transform.position = Vector3.Lerp(_slamStart, new Vector3(_targetXZ.x, 0.15f, _targetXZ.z), s * s * s);
                    if (_timer >= _slamSeconds)
                    {
                        _camera?.AddShake(0.32f, 0.35f);
                        if (_slamDust != null)
                        {
                            _slamDust.transform.position = new Vector3(_targetXZ.x, 0.08f, _targetXZ.z);
                            _slamDust.Emit(20);
                        }

                        _vfxPool?.SpawnDustPuffBurst(new Vector3(_targetXZ.x, 0.10f, _targetXZ.z), 16);
                        Core.MobilePerformanceBootstrap.TriggerHaptic(true);
                        float d = Vector2.Distance(
                            new Vector2(_player.transform.position.x, _player.transform.position.z),
                            new Vector2(_targetXZ.x, _targetXZ.z));
                        // Re-check shelter right at impact so ducking under cover late saves Kittu!
                        if (d <= _grabRadius && !Puzzles.SafeCoverZone.IsPlayerSheltered(_player) && !IsPlayerUnderCover(_player.transform))
                        {
                            KillPlayer(_player, _targetXZ);
                        }

                        _state = State.Hold;
                        _timer = 0f;
                    }
                    break;

                case State.Hold:
                    _timer += Time.deltaTime;
                    if (_timer >= _holdSeconds)
                    {
                        _state = State.Retract;
                        _timer = 0f;
                    }
                    break;

                case State.Retract:
                    _timer += Time.deltaTime;
                    float r = Mathf.Clamp01(_timer / _retractSeconds);
                    transform.position = Vector3.Lerp(new Vector3(_targetXZ.x, 0.15f, _targetXZ.z), new Vector3(_targetXZ.x, _hoverHeight, _targetXZ.z), r);
                    if (_warningShadow != null) _warningShadow.localScale = _shadowScale * (1f - r);
                    if (_timer >= _retractSeconds)
                    {
                        _state = State.Patrol;
                        _timer = 0f;
                    }
                    break;
            }
        }
    }
}
