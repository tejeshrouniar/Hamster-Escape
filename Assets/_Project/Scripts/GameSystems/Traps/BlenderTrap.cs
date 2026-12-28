using UnityEngine;

namespace HamsterEscape.GameSystems
{
    [RequireComponent(typeof(Collider))]
    public sealed class BlenderTrap : HazardBase
    {
        [SerializeField] private Transform _blades;
        [SerializeField] private float _idleSpinSpeed = 95f;
        [SerializeField] private float _activeSpinSpeed = 1400f;
        private bool _isActive;

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.StrawberrySmoothie;
            GetComponent<Collider>().isTrigger = true;
        }

        private void Update()
        {
            if (_blades != null) _blades.Rotate(0f, (_isActive ? _activeSpinSpeed : _idleSpinSpeed) * Time.deltaTime, 0f, Space.Self);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out SqueakPlayer player))
            {
                _isActive = true;
                KillPlayer(player, transform.position + Vector3.up * 0.6f);
            }
        }
    }
}
