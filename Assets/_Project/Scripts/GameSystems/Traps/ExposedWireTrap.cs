using UnityEngine;

namespace HamsterEscape.GameSystems
{
    [RequireComponent(typeof(Collider))]
    public sealed class ExposedWireTrap : HazardBase
    {
        [SerializeField] private float _sparkInterval = 1.15f;
        private float _sparkTimer;

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.CrispyNugget;
            GetComponent<Collider>().isTrigger = true;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            _sparkTimer -= Time.deltaTime;
            if (_sparkTimer <= 0f)
            {
                _sparkTimer = _sparkInterval;
                _vfxPool?.SpawnSparks(transform.position + Vector3.up * 0.22f, 7);
            }
        }

        private void OnTriggerEnter(Collider other) => TryZap(other);
        private void OnTriggerStay(Collider other) => TryZap(other);

        private void TryZap(Collider other)
        {
            if (Time.timeScale <= 0f) return;
            if (other.TryGetComponent(out SqueakPlayer player) && !player.IsLocked)
            {
                _vfxPool?.SpawnSparks(player.transform.position + Vector3.up * 0.25f, 16);
                KillPlayer(player, player.transform.position);
            }
        }
    }
}
