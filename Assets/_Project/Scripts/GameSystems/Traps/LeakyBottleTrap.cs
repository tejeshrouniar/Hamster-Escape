using UnityEngine;

namespace HamsterEscape.GameSystems
{
    [RequireComponent(typeof(Collider))]
    public sealed class LeakyBottleTrap : HazardBase
    {
        [SerializeField] private float _dripInterval = 1.6f;

        private Collider _collider;
        private float _dripTimer;
        private bool _diverted;

        public bool IsDiverted => _diverted;

        public void SetDiverted(bool diverted)
        {
            _diverted = diverted;
            if (_collider == null) TryGetComponent(out _collider);
            if (_collider != null) _collider.enabled = !diverted;
        }

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.SoggyCollapse;
            _collider = GetComponent<Collider>();
            _collider.isTrigger = true;
        }

        private void Update()
        {
            if (_diverted || Time.timeScale <= 0f) return;
            _dripTimer -= Time.deltaTime;
            if (_dripTimer <= 0f)
            {
                _dripTimer = _dripInterval;
                _vfxPool?.SpawnWaterSplash(transform.position + Vector3.up * 1.8f, 6, transform.position.y);
            }
        }

        private void OnTriggerEnter(Collider other) => TryDrown(other);
        private void OnTriggerStay(Collider other) => TryDrown(other);

        private void TryDrown(Collider other)
        {
            if (_diverted || Time.timeScale <= 0f) return;
            if (other.TryGetComponent(out SqueakPlayer player) && !player.IsLocked)
            {
                _vfxPool?.SpawnWaterSplash(player.transform.position + Vector3.up * 0.2f, 12);
                KillPlayer(player, player.transform.position);
            }
        }
    }
}
