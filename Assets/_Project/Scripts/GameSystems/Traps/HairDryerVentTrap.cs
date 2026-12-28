using UnityEngine;

namespace HamsterEscape.GameSystems
{
    [RequireComponent(typeof(Collider))]
    public sealed class HairDryerVentTrap : HazardBase
    {
        [SerializeField] private float _cycleDuration = 4.4f;
        [SerializeField] private float _hotWindow = 1.85f;
        [SerializeField] private float _phaseOffset;
        [SerializeField] private Light _heatLight;
        [SerializeField] private GameObject _heatBlastVisual;
        [SerializeField] private AudioSource _windSource;

        public bool IsBlowingHot => ((Time.time + _phaseOffset) % _cycleDuration) < _hotWindow;

        public void ConfigureVisual(Light heatLight, GameObject heatBlastVisual, AudioSource windSource, AudioClip clip, float phaseOffset = 0f)
        {
            _heatLight = heatLight;
            _heatBlastVisual = heatBlastVisual;
            _windSource = windSource;
            _deathSfx = clip;
            _phaseOffset = phaseOffset;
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
        }

        private void Update()
        {
            bool hot = IsBlowingHot;
            if (_heatLight != null) _heatLight.enabled = hot;
            if (_heatBlastVisual != null)
            {
                _heatBlastVisual.SetActive(hot);
                if (hot)
                {
                    Vector3 s = _heatBlastVisual.transform.localScale;
                    float pulse = 0.85f + Mathf.Sin(Time.time * 24f) * 0.15f;
                    _heatBlastVisual.transform.localScale = new Vector3(s.x, pulse * 0.72f, s.z);
                }
            }

            if (_windSource != null)
            {
                _windSource.volume = Mathf.MoveTowards(_windSource.volume, hot && Time.timeScale > 0f ? 0.30f : 0f, Time.deltaTime * 2.5f);
            }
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
