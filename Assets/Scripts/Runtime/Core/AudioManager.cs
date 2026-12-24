using System.Collections.Generic;
using UnityEngine;

namespace HamsterEscape
{
    /// <summary>
    /// Plays one-shot SFX for the game. Clips come from GameAssetLibrary.sfx_* slots when supplied
    /// (Assets/Audio/Supplied -> ContentSyncTool). Otherwise small procedural placeholder tones are
    /// synthesized at runtime so the slice is never silent.
    /// </summary>
    [DefaultExecutionOrder(-180)]
    public class AudioManager : MonoBehaviour
    {
        [SerializeField] private AudioSource source;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.6f;

        private readonly Dictionary<SfxId, AudioClip> _clips = new Dictionary<SfxId, AudioClip>();
        private static AudioManager _instance;

        public static AudioManager Instance => _instance;
        public float SfxVolume => sfxVolume;
        public bool HasClip(SfxId id) => _clips.TryGetValue(id, out var clip) && clip != null;

        public void Configure(AudioSource audioSource, float volume = 0.6f)
        {
            source = audioSource;
            sfxVolume = volume;
        }

        private void Awake()
        {
            _instance = this;
            if (source == null)
            {
                source = GetComponent<AudioSource>();
                if (source == null) source = gameObject.AddComponent<AudioSource>();
            }
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.volume = 1f;
            BuildClipTable();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void BuildClipTable()
        {
            _clips.Clear();
            var library = GameAssetLibrary.Load();
            foreach (var id in AssetKeys.AllSfx)
            {
                string key = AssetKeys.Sfx(id);
                AudioClip clip = library != null ? library.GetClip(key) : null;
                if (clip == null)
                    clip = CreatePlaceholderClip(id, key);
                _clips[id] = clip;
            }
        }

        public static void Play(SfxId id, float volumeScale = 1f, float pitch = 1f)
        {
            if (_instance != null)
                _instance.PlayInternal(id, volumeScale, pitch);
        }

        private void PlayInternal(SfxId id, float volumeScale, float pitch)
        {
            if (source == null) return;
            if (!_clips.TryGetValue(id, out AudioClip clip) || clip == null) return;
            source.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            source.PlayOneShot(clip, Mathf.Clamp01(sfxVolume * Mathf.Clamp01(volumeScale)));
        }

        // ---- Procedural placeholder tones ------------------------------------------------

        private const int PlaceholderSampleRate = 44100;

        private static AudioClip CreatePlaceholderClip(SfxId id, string name)
        {
            float[] notes;
            float noteLength;
            float gain;
            switch (id)
            {
                case SfxId.Jump: notes = new[] { 440f, 660f }; noteLength = 0.07f; gain = 0.45f; break;
                case SfxId.Land: notes = new[] { 150f, 95f }; noteLength = 0.055f; gain = 0.5f; break;
                case SfxId.Seed: notes = new[] { 880f, 1320f }; noteLength = 0.065f; gain = 0.4f; break;
                case SfxId.Key: notes = new[] { 660f, 880f, 1320f, 1760f }; noteLength = 0.075f; gain = 0.4f; break;
                case SfxId.Checkpoint: notes = new[] { 523.25f, 659.25f, 783.99f }; noteLength = 0.105f; gain = 0.4f; break;
                case SfxId.Plate: notes = new[] { 240f, 180f }; noteLength = 0.055f; gain = 0.45f; break;
                case SfxId.Gate: notes = new[] { 170f, 130f, 100f }; noteLength = 0.08f; gain = 0.45f; break;
                case SfxId.Hazard: notes = new[] { 400f, 300f, 210f, 140f }; noteLength = 0.085f; gain = 0.45f; break;
                case SfxId.Respawn: notes = new[] { 392f, 523.25f }; noteLength = 0.09f; gain = 0.35f; break;
                case SfxId.Unlock: notes = new[] { 523.25f, 783.99f, 1046.5f }; noteLength = 0.085f; gain = 0.4f; break;
                case SfxId.Complete: notes = new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }; noteLength = 0.11f; gain = 0.4f; break;
                case SfxId.UiClick: notes = new[] { 700f }; noteLength = 0.045f; gain = 0.32f; break;
                case SfxId.Pause: notes = new[] { 500f, 340f }; noteLength = 0.06f; gain = 0.32f; break;
                default: notes = new[] { 440f }; noteLength = 0.06f; gain = 0.3f; break;
            }

            int samplesPerNote = Mathf.Max(1, Mathf.RoundToInt(PlaceholderSampleRate * noteLength));
            int total = samplesPerNote * notes.Length + Mathf.RoundToInt(PlaceholderSampleRate * 0.03f);
            float[] data = new float[total];
            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                float phase = 0f;
                for (int i = 0; i < samplesPerNote; i++)
                {
                    float t = (float)i / samplesPerNote;
                    float env = Mathf.Sin(Mathf.Clamp01(t * 8f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 1.4f);
                    phase += 2f * Mathf.PI * freq / PlaceholderSampleRate;
                    float wave = Mathf.Sin(phase) * 0.8f + Mathf.Sin(phase * 2f) * 0.15f + Mathf.Sin(phase * 3f) * 0.05f;
                    data[n * samplesPerNote + i] = wave * env * gain;
                }
            }

            var clip = AudioClip.Create(name + "_placeholder", total, 1, PlaceholderSampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
