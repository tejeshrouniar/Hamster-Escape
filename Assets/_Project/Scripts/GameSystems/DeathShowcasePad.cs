using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Interactive Death Showcase trigger pad. Preserves the ring's cached _baseRingScale while
    /// pulsing gently, sets the player's respawn spot safely, and triggers the matching DeathId.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class DeathShowcasePad : MonoBehaviour
    {
        [SerializeField] private DeathId _deathId = DeathId.PancakeProtocol;
        [SerializeField] private Transform _respawnPoint;
        [SerializeField] private DeathManager _deathManager;
        [SerializeField] private Renderer _ringRenderer;
        [SerializeField] private float _cooldownSeconds = 0.75f;

        private Vector3 _baseRingScale = Vector3.one;
        private bool _ringScaleCached;
        private float _cooldownUntil;

        public void Configure(DeathId deathId, Transform respawnPoint, DeathManager deathManager, Renderer ringRenderer = null)
        {
            _deathId = deathId;
            _respawnPoint = respawnPoint;
            _deathManager = deathManager;
            _ringRenderer = ringRenderer;
            CacheRingScale();
        }

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            if (_deathManager == null) _deathManager = FindAnyObjectByType<DeathManager>();
            CacheRingScale();
        }

        private void CacheRingScale()
        {
            if (_ringRenderer == null) return;
            _baseRingScale = _ringRenderer.transform.localScale;
            _ringScaleCached = true;
        }

        private void Update()
        {
            if (_ringRenderer != null && _ringScaleCached)
            {
                float s = 1f + Mathf.Sin(Time.time * 4f) * 0.05f;
                _ringRenderer.transform.localScale = new Vector3(
                    _baseRingScale.x * s,
                    _baseRingScale.y,
                    _baseRingScale.z * s);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Time.time < _cooldownUntil || Time.timeScale <= 0f) return;
            if (!other.TryGetComponent(out SqueakPlayer player) || player.IsLocked) return;
            if (_deathManager == null) _deathManager = FindAnyObjectByType<DeathManager>();
            if (_deathManager == null || _deathManager.IsDead) return;

            if (_respawnPoint != null)
            {
                player.SetCheckpoint(_respawnPoint.position);
            }

            _cooldownUntil = Time.time + _cooldownSeconds;
            _deathManager.TriggerDeath(_deathId, player.transform.position + Vector3.up * 0.1f);
        }
    }
}
