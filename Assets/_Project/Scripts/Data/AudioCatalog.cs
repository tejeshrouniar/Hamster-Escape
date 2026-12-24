using System;
using System.Collections.Generic;
using UnityEngine;

namespace HamsterEscape.Data
{
    [CreateAssetMenu(fileName = "AudioCatalog", menuName = "Hamster Escape/Data/Audio Catalog")]
    public sealed class AudioCatalog : ScriptableObject
    {
        [Serializable]
        public struct SfxEntry
        {
            public SfxId id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
            public bool loop;
        }

        [Serializable]
        public struct MusicEntry
        {
            public MusicId id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
        }

        [SerializeField] private List<SfxEntry> _sfxEntries = new List<SfxEntry>();
        [SerializeField] private List<MusicEntry> _musicEntries = new List<MusicEntry>();

        public IReadOnlyList<SfxEntry> SfxEntries => _sfxEntries;
        public IReadOnlyList<MusicEntry> MusicEntries => _musicEntries;

        public bool TryGetSfx(SfxId id, out SfxEntry entry)
        {
            for (int i = 0; i < _sfxEntries.Count; i++)
            {
                if (_sfxEntries[i].id == id)
                {
                    entry = _sfxEntries[i];
                    return true;
                }
            }

            entry = default;
            return false;
        }

        public bool TryGetMusic(MusicId id, out MusicEntry entry)
        {
            for (int i = 0; i < _musicEntries.Count; i++)
            {
                if (_musicEntries[i].id == id)
                {
                    entry = _musicEntries[i];
                    return true;
                }
            }

            entry = default;
            return false;
        }
    }
}
