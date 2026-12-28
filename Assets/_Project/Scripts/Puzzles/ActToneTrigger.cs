using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

#pragma warning disable UAL0010, UAL0013

namespace HamsterEscape.Puzzles
{
    /// <summary>
    /// Smoothly transitions directional light color/intensity, ambient light, exponential fog,
    /// post-processing Vignette/Saturation, and Act music pitch/clip across Acts 1 -> 2 -> 3 -> 4!
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ActToneTrigger : MonoBehaviour
    {
        [SerializeField] private Light _sunLight;
        [SerializeField] private Volume _globalVolume;
        [SerializeField] private AudioSource _musicSource;
        [SerializeField] private Color _sunColor = Color.white;
        [SerializeField] private float _sunIntensity = 1.0f;
        [SerializeField] private Color _ambientColor = new Color(0.32f, 0.30f, 0.28f);
        [SerializeField] private Color _fogColor = new Color(0.76f, 0.66f, 0.52f);
        [SerializeField] private float _fogDensity = 0.015f;
        [SerializeField] private float _vignette = 0.16f;
        [SerializeField] private float _saturation = 0f;
        [SerializeField] private AudioClip _actMusic;
        [SerializeField] private float _musicPitch = 1f;
        [SerializeField] private float _blendSpeed = 2.0f;

        private static ActToneTrigger ActiveTarget;
        private Vignette _vig;
        private ColorAdjustments _ca;

        public void Configure(
            Light sunLight, Volume globalVolume, AudioSource musicSource,
            Color sunColor, float sunIntensity, Color ambientColor,
            Color fogColor, float fogDensity, float vignette, float saturation,
            AudioClip actMusic, float musicPitch = 1f)
        {
            _sunLight = sunLight;
            _globalVolume = globalVolume;
            _musicSource = musicSource;
            _sunColor = sunColor;
            _sunIntensity = sunIntensity;
            _ambientColor = ambientColor;
            _fogColor = fogColor;
            _fogDensity = fogDensity;
            _vignette = vignette;
            _saturation = saturation;
            _actMusic = actMusic;
            _musicPitch = musicPitch;
        }

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            ActiveTarget = null;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.TryGetComponent(out GameSystems.SqueakPlayer _)) return;
            ActiveTarget = this;
            if (_musicSource != null && _actMusic != null && _musicSource.clip != _actMusic)
            {
                _musicSource.clip = _actMusic;
                _musicSource.loop = true;
                _musicSource.Play();
            }
        }

        private void Update()
        {
            if (ActiveTarget != this) return;
            float t = Time.deltaTime * _blendSpeed;
            if (_sunLight != null)
            {
                _sunLight.color = Color.Lerp(_sunLight.color, _sunColor, t);
                _sunLight.intensity = Mathf.Lerp(_sunLight.intensity, _sunIntensity, t);
            }
            RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, _ambientColor, t);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, _fogColor, t);
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, _fogDensity, t);
            if (_musicSource != null) _musicSource.pitch = Mathf.Lerp(_musicSource.pitch, _musicPitch, t);

            if (_globalVolume != null && _globalVolume.sharedProfile != null)
            {
                VolumeProfile prof = _globalVolume.profile;
                if (prof != null)
                {
                    if (_vig == null) prof.TryGet(out _vig);
                    if (_ca == null) prof.TryGet(out _ca);
                    if (_vig != null) _vig.intensity.Override(Mathf.Lerp(_vig.intensity.value, _vignette, t));
                    if (_ca != null) _ca.saturation.Override(Mathf.Lerp(_ca.saturation.value, _saturation, t));
                }
            }
        }
    }
}
