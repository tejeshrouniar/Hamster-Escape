using UnityEngine;

namespace HamsterEscape.GameSystems
{
    public sealed class VacuumTrap : HazardBase
    {
        [SerializeField] private Transform _nozzlePoint;
        [SerializeField] private float _suctionRadius = 4.6f;
        [SerializeField] private float _pullStrength = 3.8f;
        [SerializeField] private float _cycleDuration = 5.2f;
        [SerializeField] private float _activeWindow = 2.4f;
        [SerializeField] private float _killDistance = 0.85f;
        private SqueakPlayer _player;

        public bool IsSuctionActive => (Time.time % _cycleDuration) < _activeWindow;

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
            if (_player == null || _player.IsLocked || !IsSuctionActive || Time.timeScale <= 0f) return;
            if (IsPlayerUnderCover(_player.transform)) return;

            Vector3 toNozzle = _nozzlePoint.position - _player.transform.position;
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
