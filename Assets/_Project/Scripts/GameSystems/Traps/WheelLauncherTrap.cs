using UnityEngine;

namespace HamsterEscape.GameSystems
{
    public sealed class WheelLauncherTrap : HazardBase
    {
        [SerializeField] private float _safeMin = 0.55f;
        [SerializeField] private float _safeMax = 0.82f;
        [SerializeField] private float _gaugeSpeed = 0.65f;
        [SerializeField] private Transform _wheelVisual;

        private float _gauge;
        private bool _charging;

        public float Gauge => _gauge;
        public bool IsCharging => _charging;
        public bool IsInSafeGreenZone => _gauge >= _safeMin && _gauge <= _safeMax;
        public bool IsInRedFanZone => _gauge > _safeMax;

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.OrbitalSplat;
        }

        public void BeginCharge()
        {
            _charging = true;
            _gauge = 0f;
        }

        public void ReleaseLaunch(SqueakPlayer player)
        {
            _charging = false;
            if (IsInRedFanZone) KillPlayer(player, player != null ? player.transform.position + Vector3.up * 1.4f : transform.position);
            _gauge = 0f;
        }

        private void Update()
        {
            if (!_charging) return;
            _gauge = Mathf.PingPong(Time.time * _gaugeSpeed, 1f);
            if (_wheelVisual != null) _wheelVisual.Rotate(0f, 0f, -Mathf.Lerp(180f, 760f, _gauge) * Time.deltaTime, Space.Self);
        }
    }
}
