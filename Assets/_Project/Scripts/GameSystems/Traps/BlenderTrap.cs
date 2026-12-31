using UnityEngine;

namespace HamsterEscape.GameSystems
{
    [RequireComponent(typeof(Collider))]
    public sealed class BlenderTrap : HazardBase
    {
        [SerializeField] private Transform _blades;
        [SerializeField] private GameObject _dangerRing;
        [SerializeField] private float _idleSpinSpeed = 60f;
        [SerializeField] private float _activeSpinSpeed = 760f;
        [SerializeField] private float _pulseCycleSeconds = 4.0f;
        [SerializeField] private float _pulseStart = 0.55f;
        [SerializeField] private float _pulseEnd = 0.88f;
        [SerializeField] private float _forceActiveSeconds = 2.4f;
        [SerializeField] private bool _powered = true;

        private float _forceActiveUntil = -1f;

        public bool IsPowered => _powered;
        public bool IsPulsing => _powered && (Time.time < _forceActiveUntil || IsInPulseWindow());

        public void ConfigureVisual(Transform blades, GameObject dangerRing)
        {
            _blades = blades;
            _dangerRing = dangerRing;
        }

        public void SetPowered(bool powered)
        {
            _powered = powered;
            if (!powered) _forceActiveUntil = -1f;
            if (_dangerRing != null) _dangerRing.SetActive(powered && IsInPulseWindow());
        }

        public void ResetTrapState()
        {
            _forceActiveUntil = -1f;
            if (_dangerRing != null) _dangerRing.SetActive(_powered && IsInPulseWindow());
        }

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.StrawberrySmoothie;
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnDisable()
        {
            _forceActiveUntil = -1f;
        }

        private bool IsInPulseWindow()
        {
            float t = Mathf.Repeat(Time.time / Mathf.Max(0.4f, _pulseCycleSeconds), 1f);
            return t >= _pulseStart && t <= _pulseEnd;
        }

        private void Update()
        {
            if (!_powered || Time.timeScale <= 0f) return;
            bool pulsing = Time.time < _forceActiveUntil || IsInPulseWindow();
            if (_blades != null)
            {
                _blades.Rotate(0f, (pulsing ? _activeSpinSpeed : _idleSpinSpeed) * Time.deltaTime, 0f, Space.Self);
            }

            if (_dangerRing != null && _dangerRing.activeSelf != pulsing)
            {
                _dangerRing.SetActive(pulsing);
            }
        }

        private void OnTriggerEnter(Collider other) => TryKill(other);
        private void OnTriggerStay(Collider other) => TryKill(other);

        private void TryKill(Collider other)
        {
            if (!_powered || Time.timeScale <= 0f) return;
            if (other.TryGetComponent(out SqueakPlayer player) && !player.IsLocked)
            {
                _forceActiveUntil = Time.time + _forceActiveSeconds;
                KillPlayer(player, transform.position + Vector3.up * 0.6f);
            }
        }
    }
}
