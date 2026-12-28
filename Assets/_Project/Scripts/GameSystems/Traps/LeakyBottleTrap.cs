using UnityEngine;

namespace HamsterEscape.GameSystems
{
    [RequireComponent(typeof(Collider))]
    public sealed class LeakyBottleTrap : HazardBase
    {
        [SerializeField] private float _dripInterval = 1.6f;
        private float _dripTimer;

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.SoggyCollapse;
            GetComponent<Collider>().isTrigger = true;
        }

        private void Update()
        {
            _dripTimer -= Time.deltaTime;
            if (_dripTimer <= 0f)
            {
                _dripTimer = _dripInterval;
                _vfxPool?.SpawnWaterSplash(transform.position + Vector3.up * 1.8f, 6);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out SqueakPlayer player))
            {
                _vfxPool?.SpawnWaterSplash(player.transform.position + Vector3.up * 0.2f, 12);
                KillPlayer(player, player.transform.position);
            }
        }
    }
}
