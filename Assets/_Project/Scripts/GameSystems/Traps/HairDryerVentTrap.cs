using UnityEngine;

namespace HamsterEscape.GameSystems
{
    [RequireComponent(typeof(Collider))]
    public sealed class HairDryerVentTrap : HazardBase
    {
        [SerializeField] private float _cycleDuration = 4.2f;
        [SerializeField] private float _hotWindow = 1.85f;
        [SerializeField] private Light _heatLight;

        public bool IsBlowingHot => (Time.time % _cycleDuration) < _hotWindow;

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.PopcornMode;
            GetComponent<Collider>().isTrigger = true;
        }

        private void Update()
        {
            if (_heatLight != null) _heatLight.enabled = IsBlowingHot;
        }

        private void OnTriggerStay(Collider other)
        {
            if (!IsBlowingHot) return;
            if (other.TryGetComponent(out SqueakPlayer player))
            {
                KillPlayer(player, player.transform.position + Vector3.up * 0.25f);
            }
        }
    }
}
