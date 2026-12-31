using UnityEngine;

namespace HamsterEscape.GameSystems
{
    /// <summary>
    /// Cycling hot hair-dryer vent trap (Death #7 Popcorn Mode).
    /// Modulates particle emission/speed/size and AirVentStreamURP shader alpha instead of scaling Y!
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class HairDryerVentTrap : HazardBase
    {
        [SerializeField] private float _cycleDuration = 4.4f;
        [SerializeField] private float _hotWindow = 1.85f;
        [SerializeField] private float _phaseOffset;
        [SerializeField] private Light _heatLight;
        [SerializeField] private GameObject _heatBlastVisual;
        [SerializeField] private AudioSource _windSource;

        private ParticleSystem[] _heatParticles;
        private Renderer[] _streamRenderers;
        private MaterialPropertyBlock _mpb;
        private float _baseStreamAlpha = 0.48f;
        private float _baseScrollSpeed = 2.6f;

        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        private static readonly int ScrollSpeedId = Shader.PropertyToID("_ScrollSpeed");

        public bool IsBlowingHot => ((Time.time + _phaseOffset) % Mathf.Max(0.5f, _cycleDuration)) < _hotWindow;

        public void ConfigureVisual(Light heatLight, GameObject heatBlastVisual, AudioSource windSource, AudioClip clip, float phaseOffset = 0f)
        {
            _heatLight = heatLight;
            _heatBlastVisual = heatBlastVisual;
            _windSource = windSource;
            _deathSfx = clip;
            _phaseOffset = phaseOffset;
            CacheBlastVisuals();

            if (_windSource != null && clip != null)
            {
                _windSource.clip = clip;
                _windSource.loop = true;
                _windSource.volume = 0f;
                _windSource.Play();
            }
        }

        protected override void Awake()
        {
            base.Awake();
            _deathId = DeathId.PopcornMode;
            GetComponent<Collider>().isTrigger = true;
            CacheBlastVisuals();
        }

        private void CacheBlastVisuals()
        {
            _heatParticles = null;
            _streamRenderers = null;
            if (_heatBlastVisual == null) return;

            _heatParticles = _heatBlastVisual.GetComponentsInChildren<ParticleSystem>(true);
            _streamRenderers = _heatBlastVisual.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < _streamRenderers.Length; i++)
            {
                Renderer r = _streamRenderers[i];
                if (r == null || r is ParticleSystemRenderer || r.sharedMaterial == null) continue;
                if (r.sharedMaterial.HasProperty(AlphaId))
                {
                    _baseStreamAlpha = r.sharedMaterial.GetFloat(AlphaId);
                }

                if (r.sharedMaterial.HasProperty(ScrollSpeedId))
                {
                    _baseScrollSpeed = r.sharedMaterial.GetFloat(ScrollSpeedId);
                }

                break;
            }

            if (_mpb == null) _mpb = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            bool hot = IsBlowingHot;
            if (_heatLight != null) _heatLight.enabled = hot;

            if (_heatBlastVisual != null)
            {
                if (_heatBlastVisual.activeSelf != hot) _heatBlastVisual.SetActive(hot);
                if (hot)
                {
                    float pulse = 0.85f + Mathf.Sin(Time.time * 24f) * 0.15f;

                    if (_heatParticles != null)
                    {
                        for (int i = 0; i < _heatParticles.Length; i++)
                        {
                            ParticleSystem ps = _heatParticles[i];
                            if (ps == null) continue;
                            ParticleSystem.MainModule main = ps.main;
                            main.startSpeed = 3.2f * pulse;
                            ParticleSystem.EmissionModule em = ps.emission;
                            em.rateOverTime = 24f * pulse;
                        }
                    }

                    if (_streamRenderers != null && _mpb != null)
                    {
                        for (int i = 0; i < _streamRenderers.Length; i++)
                        {
                            Renderer r = _streamRenderers[i];
                            if (r == null || r is ParticleSystemRenderer || r.sharedMaterial == null) continue;
                            r.GetPropertyBlock(_mpb);
                            if (r.sharedMaterial.HasProperty(AlphaId))
                            {
                                _mpb.SetFloat(AlphaId, _baseStreamAlpha * pulse);
                            }

                            if (r.sharedMaterial.HasProperty(ScrollSpeedId))
                            {
                                _mpb.SetFloat(ScrollSpeedId, _baseScrollSpeed * (0.9f + pulse * 0.25f));
                            }

                            r.SetPropertyBlock(_mpb);
                        }
                    }
                }
            }

            if (_windSource != null)
            {
                _windSource.volume = Mathf.MoveTowards(_windSource.volume, hot ? 0.30f : 0f, Time.deltaTime * 2.5f);
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (!IsBlowingHot || Time.timeScale <= 0f) return;
            if (other.TryGetComponent(out SqueakPlayer player) && !player.IsLocked)
            {
                KillPlayer(player, player.transform.position + Vector3.up * 0.25f);
            }
        }
    }
}
