using System.Collections.Generic;
using HamsterEscape.Core;
using HamsterEscape.Data;
using HamsterEscape.Utilities;
using UnityEngine;
using UnityEngine.Audio;

namespace HamsterEscape.Audio
{
    /// <summary>
    /// Pooled audio manager backed by AudioCatalog and VolumeMath (T-502, Architecture 7.4).
    /// Null-safe when clips or AudioMixer are not yet assigned.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        private const int PoolSize = 16;

        [SerializeField] private AudioCatalog _catalog;
        [SerializeField] private AudioMixer _mainMixer;
        [SerializeField] private AudioMixerGroup _sfxGroup;
        [SerializeField] private AudioMixerGroup _musicGroup;

        private readonly List<AudioSource> _sfxPool = new List<AudioSource>(PoolSize);
        private readonly HashSet<SfxId> _warnedMissing = new HashSet<SfxId>();
        private AudioSource _musicA;
        private AudioSource _musicB;
        private int _poolCursor;

        private void Awake()
        {
            for (int i = 0; i < PoolSize; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.outputAudioMixerGroup = _sfxGroup;
                _sfxPool.Add(src);
            }

            _musicA = gameObject.AddComponent<AudioSource>();
            _musicA.loop = true;
            _musicA.playOnAwake = false;
            _musicA.outputAudioMixerGroup = _musicGroup;

            _musicB = gameObject.AddComponent<AudioSource>();
            _musicB.loop = true;
            _musicB.playOnAwake = false;
            _musicB.outputAudioMixerGroup = _musicGroup;
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SettingsChanged += ApplySettings;
                if (GameManager.Instance.Save != null)
                {
                    ApplySettings(GameManager.Instance.Save.Current.settings);
                }
            }
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SettingsChanged -= ApplySettings;
            }
        }

        public void ApplySettings(SettingsData settings)
        {
            if (_mainMixer == null || settings == null)
            {
                return;
            }

            _mainMixer.SetFloat("MasterVolume", VolumeMath.LinearToDecibels(settings.masterVolume));
            _mainMixer.SetFloat("MusicVolume", VolumeMath.LinearToDecibels(settings.musicVolume));
            _mainMixer.SetFloat("SfxVolume", VolumeMath.LinearToDecibels(settings.sfxVolume));
        }

        public void PlaySfx(SfxId id, float volumeScale = 1f)
        {
            if (_catalog == null || id == SfxId.None)
            {
                return;
            }

            if (!_catalog.TryGetSfx(id, out AudioCatalog.SfxEntry entry) || entry.clip == null)
            {
                if (_warnedMissing.Add(id))
                {
                    Debug.LogWarning($"[AudioManager] Missing AudioClip for SfxId '{id}'.", this);
                }

                return;
            }

            AudioSource src = _sfxPool[_poolCursor];
            _poolCursor = (_poolCursor + 1) % _sfxPool.Count;
            src.clip = entry.clip;
            src.volume = Mathf.Clamp01(entry.volume * volumeScale);
            src.loop = false;
            src.pitch = 1f;
            src.Play();
        }

        public void PlayMusic(MusicId id)
        {
            if (_catalog == null || id == MusicId.None)
            {
                return;
            }

            if (!_catalog.TryGetMusic(id, out AudioCatalog.MusicEntry entry) || entry.clip == null)
            {
                return;
            }

            if (_musicA.isPlaying && _musicA.clip == entry.clip)
            {
                return;
            }

            _musicA.clip = entry.clip;
            _musicA.volume = Mathf.Clamp01(entry.volume);
            _musicA.Play();
        }

        public void StopAllSfx()
        {
            for (int i = 0; i < _sfxPool.Count; i++)
            {
                _sfxPool[i].Stop();
            }
        }
    }
}
