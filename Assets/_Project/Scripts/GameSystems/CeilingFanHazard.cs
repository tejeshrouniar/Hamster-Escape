using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Spinning ceiling fan hazard: continuously spins blades and shreds Kittu (Death #3: Orbital Splat)
    /// if the player jumps or launches into its rotating trigger volume.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class CeilingFanHazard : HazardBase
    {
        [SerializeField] private Transform _spinPivot;
        [SerializeField] private float _spinDegPerSec = 320f;

        private bool _isRawBlenderZUp;

        public void Configure(Transform spinPivot, float spinDegPerSec = 320f, AudioClip sfx = null)
        {
            _spinPivot = spinPivot;
            _spinDegPerSec = spinDegPerSec;
            _deathSfx = sfx;
            CacheAxis();
        }

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.OrbitalSplat;
            GetComponent<Collider>().isTrigger = true;
            CacheAxis();
        }

        private void CacheAxis()
        {
            if (_spinPivot == null) return;
            _isRawBlenderZUp = Mathf.Abs(Vector3.Dot(_spinPivot.localRotation * Vector3.forward, Vector3.up)) > 0.85f;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || _spinPivot == null) return;
            if (_isRawBlenderZUp)
            {
                _spinPivot.Rotate(transform.up, _spinDegPerSec * Time.deltaTime, Space.World);
            }
            else
            {
                _spinPivot.Rotate(0f, _spinDegPerSec * Time.deltaTime, 0f, Space.Self);
            }
        }

        private void OnTriggerEnter(Collider other) => TryKill(other);
        private void OnTriggerStay(Collider other) => TryKill(other);

        private void TryKill(Collider other)
        {
            if (Time.timeScale <= 0f) return;
            if (other.TryGetComponent(out SqueakPlayer player) && !player.IsLocked)
            {
                KillPlayer(player, transform.position);
            }
        }
    }
}
