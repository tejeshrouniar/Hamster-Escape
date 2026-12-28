using UnityEngine;

namespace HamsterEscape.GameSystems
{
    [RequireComponent(typeof(Collider))]
    public sealed class BlenderTrap : HazardBase
    {
        [SerializeField] private Transform _blades;
        [SerializeField] private GameObject _dangerRing;
        [SerializeField] private float _idleSpinSpeed = 240f;
        [SerializeField] private float _activeSpinSpeed = 1400f;
        [SerializeField] private bool _powered = true;
        private bool _isActive;

        public bool IsPowered => _powered;

        public void ConfigureVisual(Transform blades, GameObject dangerRing)
        {
            _blades = blades;
            _dangerRing = dangerRing;
        }

        public void SetPowered(bool powered)
        {
            _powered = powered;
            if (_dangerRing != null) _dangerRing.SetActive(powered);
        }

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.StrawberrySmoothie;
            GetComponent<Collider>().isTrigger = true;
        }

        private void Update()
        {
            if (_powered && _blades != null)
            {
                _blades.Rotate(0f, (_isActive ? _activeSpinSpeed : _idleSpinSpeed) * Time.deltaTime, 0f, Space.Self);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_powered) return;
            if (other.TryGetComponent(out SqueakPlayer player))
            {
                _isActive = true;
                KillPlayer(player, transform.position + Vector3.up * 0.6f);
            }
        }
    }
}
