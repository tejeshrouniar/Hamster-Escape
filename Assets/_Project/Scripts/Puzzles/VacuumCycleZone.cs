using UnityEngine;

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// Directional vacuum suction corridor cycle (Scene 2B). Works with a transparent
    /// Kittu/VacuumVortexURP cone mesh + inward swirling ParticleSystem. Players inside a
    /// SafeCoverZone are immune; exposed players are pulled smoothly along XZ toward the nozzle.
    /// </summary>
    public sealed class VacuumCycleZone : MonoBehaviour
    {
        [SerializeField] private Transform _hoseNozzle;
        [SerializeField] private GameObject _suctionVisual;
        [SerializeField] private ParticleSystem _suctionParticles;
        [SerializeField] private Light _statusLight;
        [SerializeField] private AudioSource _roarSource;
        [SerializeField] private float _pullStrength = 4.6f;
        [SerializeField] private float _cycleDuration = 7.5f; // 3.0s Pull / 4.5s Pause
        [SerializeField] private float _activeWindow = 3.0f;
        [SerializeField] private float _killDist = 0.95f;
        [SerializeField] private Vector3 _halfBounds = new Vector3(4.2f, 1.5f, 3.6f);

        private GameSystems.SqueakPlayer _player;
        private CharacterController _playerCc;
        private DeathRegistry _deaths;
        private Renderer[] _vortexRenderers;
        private MaterialPropertyBlock _mpb;
        private Vector3 _nozzleBaseLocalPos;
        private Quaternion _nozzleBaseLocalRot = Quaternion.identity;
        private float _vortexAlpha;
        private float _baseVortexAlpha = 0.42f;
        private bool _hasVortexShader;

        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        public bool IsActive => (Time.time % Mathf.Max(0.5f, _cycleDuration)) < _activeWindow;

        public void Configure(
            Transform hoseNozzle, GameObject suctionVisual, Light statusLight,
            AudioSource roarSource, AudioClip roarClip, Vector3 halfBounds,
            ParticleSystem suctionParticles = null)
        {
            _hoseNozzle = hoseNozzle;
            _suctionVisual = suctionVisual;
            _suctionParticles = suctionParticles;
            _statusLight = statusLight;
            _roarSource = roarSource;
            _halfBounds = halfBounds;
            CacheNozzleBasis();
            CacheVortexRenderers();

            if (_roarSource != null && roarClip != null)
            {
                _roarSource.clip = roarClip;
                _roarSource.loop = true;
                _roarSource.volume = 0f;
                _roarSource.Play();
            }
        }

        private void Awake()
        {
            _player = FindAnyObjectByType<GameSystems.SqueakPlayer>();
            if (_player != null) _player.TryGetComponent(out _playerCc);
            _deaths = FindAnyObjectByType<DeathRegistry>();
            CacheNozzleBasis();
            CacheVortexRenderers();
        }

        private void CacheNozzleBasis()
        {
            if (_hoseNozzle == null) return;
            _nozzleBaseLocalPos = _hoseNozzle.localPosition;
            _nozzleBaseLocalRot = _hoseNozzle.localRotation;
        }

        private void CacheVortexRenderers()
        {
            _hasVortexShader = false;
            _vortexRenderers = null;
            if (_suctionVisual == null) return;
            _vortexRenderers = _suctionVisual.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < _vortexRenderers.Length; i++)
            {
                Renderer r = _vortexRenderers[i];
                if (r != null && r.sharedMaterial != null && r.sharedMaterial.HasProperty(AlphaId))
                {
                    _hasVortexShader = true;
                    _baseVortexAlpha = r.sharedMaterial.GetFloat(AlphaId);
                    break;
                }
            }

            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _vortexAlpha = IsActive ? _baseVortexAlpha : 0f;
        }

        private void Update()
        {
            bool active = IsActive;
            float dt = Time.deltaTime;

            if (_hoseNozzle != null)
            {
                // Alive hose animation relative to cached base pose (preserves FBX -90 deg X & Y yaw!).
                float sway = Mathf.Sin(Time.time * (active ? 28f : 2.1f)) * (active ? 0.06f : 0.08f);
                float tilt = Mathf.Sin(Time.time * (active ? 22f : 1.7f)) * (active ? 5f : 4f);
                _hoseNozzle.localPosition = _nozzleBaseLocalPos + new Vector3(0f, sway, active ? Mathf.Sin(Time.time * 34f) * 0.05f : 0f);
                _hoseNozzle.localRotation = Quaternion.Euler(tilt, 0f, sway * 18f) * _nozzleBaseLocalRot;
            }

            if (_suctionParticles != null)
            {
                if (active && !_suctionParticles.isPlaying) _suctionParticles.Play();
                else if (!active && _suctionParticles.isPlaying) _suctionParticles.Stop();
            }

            if (_suctionVisual != null)
            {
                if (_hasVortexShader && _vortexRenderers != null && _mpb != null)
                {
                    float targetA = active ? _baseVortexAlpha * (0.90f + Mathf.Sin(Time.time * 14f) * 0.10f) : 0f;
                    _vortexAlpha = Mathf.MoveTowards(_vortexAlpha, targetA, dt * 1.8f);
                    bool shouldShow = _vortexAlpha > 0.01f;
                    if (_suctionVisual.activeSelf != shouldShow) _suctionVisual.SetActive(shouldShow);
                    if (shouldShow)
                    {
                        for (int i = 0; i < _vortexRenderers.Length; i++)
                        {
                            Renderer r = _vortexRenderers[i];
                            if (r == null || r.sharedMaterial == null || !r.sharedMaterial.HasProperty(AlphaId)) continue;
                            r.GetPropertyBlock(_mpb);
                            _mpb.SetFloat(AlphaId, _vortexAlpha);
                            r.SetPropertyBlock(_mpb);
                        }
                    }
                }
                else if (_suctionVisual.activeSelf != active)
                {
                    _suctionVisual.SetActive(active);
                }
            }

            if (_statusLight != null)
            {
                _statusLight.color = active ? new Color(1.0f, 0.14f, 0.14f) : new Color(0.24f, 0.82f, 1.0f);
                _statusLight.intensity = active ? 18f : 7f;
            }

            if (_roarSource != null)
            {
                _roarSource.volume = Mathf.MoveTowards(_roarSource.volume, active && Time.timeScale > 0f ? 0.42f : 0f, dt * 2.4f);
            }

            if (!active || _player == null || _player.IsLocked || _hoseNozzle == null || Time.timeScale <= 0f) return;
            if (SafeCoverZone.IsPlayerSheltered(_player)) return;

            Vector3 rel = _player.transform.position - transform.position;
            if (Mathf.Abs(rel.x) > _halfBounds.x || Mathf.Abs(rel.y) > _halfBounds.y || Mathf.Abs(rel.z) > _halfBounds.z) return;

            Vector3 toNozzle = _hoseNozzle.position - _player.transform.position;
            toNozzle.y = 0f;
            float dist = toNozzle.magnitude;
            if (dist <= _killDist)
            {
                if (_deaths == null) _deaths = FindAnyObjectByType<DeathRegistry>();
                _deaths?.TriggerUniqueDeath(DeathRegistry.StoryDeathId.IntoTheVoid, _hoseNozzle.position);
                return;
            }

            if (_playerCc != null)
            {
                float maxStep = Mathf.Max(0f, dist - (_killDist * 0.65f));
                float pullStep = Mathf.Min(_pullStrength * dt, maxStep);
                _playerCc.Move((toNozzle / dist) * pullStep);
            }
        }
    }
}
