using UnityEngine;

namespace HamsterEscape.GameSystems
{
    public sealed class VacuumTrap : HazardBase
    {
        [SerializeField] private Transform _nozzlePoint;
        [SerializeField] private GameObject _suctionVisual;
        [SerializeField] private Light _statusLight;
        [SerializeField] private AudioSource _roarSource;
        [SerializeField] private float _suctionRadius = 8.8f;
        [SerializeField] private float _pullStrength = 4.2f;
        [SerializeField] private float _cycleDuration = 5.4f;
        [SerializeField] private float _activeWindow = 2.5f;
        [SerializeField] private float _killDistance = 0.95f;
        [SerializeField] private float _laneHalfDepth = 2.8f;
        private SqueakPlayer _player;

        public bool IsSuctionActive => (Time.time % _cycleDuration) < _activeWindow;

        public void ConfigureVacuum(
            Transform nozzlePoint, float suctionRadius, float pullStrength,
            GameObject suctionVisual, Light statusLight, AudioSource roarSource, AudioClip roarClip, float laneHalfDepth = 2.8f)
        {
            _nozzlePoint = nozzlePoint;
            _suctionRadius = suctionRadius;
            _pullStrength = pullStrength;
            _suctionVisual = suctionVisual;
            _statusLight = statusLight;
            _roarSource = roarSource;
            _deathSfx = roarClip;
            _laneHalfDepth = laneHalfDepth;
            if (_roarSource != null && roarClip != null)
            {
                _roarSource.clip = roarClip;
                _roarSource.loop = true;
                _roarSource.volume = 0f;
                _roarSource.Play();
            }
        }

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.IntoTheVoid;
            _respectOverheadCover = true;
            if (_nozzlePoint == null) _nozzlePoint = transform;
            _player = FindAnyObjectByType<SqueakPlayer>();
        }

        private void Update()
        {
            bool active = IsSuctionActive;
            if (_suctionVisual != null)
            {
                _suctionVisual.SetActive(active);
                if (active)
                {
                    float pulse = 0.92f + Mathf.Sin(Time.time * 18f) * 0.08f;
                    _suctionVisual.transform.localScale = new Vector3(_suctionVisual.transform.localScale.x, pulse, _suctionVisual.transform.localScale.z);
                }
            }

            if (_statusLight != null)
            {
                _statusLight.color = active ? new Color(1.0f, 0.14f, 0.14f) : new Color(0.24f, 0.78f, 1.0f);
                _statusLight.intensity = active ? 18f : 7f;
            }

            if (_roarSource != null)
            {
                float targetVol = active && Time.timeScale > 0f ? 0.42f : 0f;
                _roarSource.volume = Mathf.MoveTowards(_roarSource.volume, targetVol, Time.deltaTime * 2.2f);
            }

            if (_player == null || _player.IsLocked || !active || Time.timeScale <= 0f) return;
            if (IsPlayerUnderCover(_player.transform)) return;

            Vector3 toNozzle = _nozzlePoint.position - _player.transform.position;
            if (Mathf.Abs(toNozzle.z) > _laneHalfDepth) return;
            toNozzle.y = 0f;
            float dist = toNozzle.magnitude;
            if (dist > _suctionRadius) return;

            if (dist <= _killDistance)
            {
                KillPlayer(_player, _nozzlePoint.position);
                return;
            }

            if (_player.TryGetComponent(out CharacterController cc))
            {
                cc.Move(toNozzle.normalized * (_pullStrength * Time.deltaTime));
            }
        }
    }
}
