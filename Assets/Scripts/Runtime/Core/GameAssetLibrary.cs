using System;
using System.Collections.Generic;
using UnityEngine;

namespace HamsterEscape
{
    /// <summary>
    /// Asset slot table. Lives in Resources/GameAssetLibrary.asset so both the scene
    /// (placeholder fallbacks) and supplied content (synced by ContentSyncTool) can be resolved at runtime.
    /// </summary>
    [CreateAssetMenu(menuName = "Hamster Escape/Game Asset Library", fileName = "GameAssetLibrary")]
    public class GameAssetLibrary : ScriptableObject
    {
        [Serializable]
        public class SpriteEntry
        {
            public string key;
            public Sprite[] frames = Array.Empty<Sprite>();
        }

        [Serializable]
        public class AudioEntry
        {
            public string key;
            public AudioClip clip;
        }

        [SerializeField] private List<SpriteEntry> spriteEntries = new List<SpriteEntry>();
        [SerializeField] private List<AudioEntry> audioEntries = new List<AudioEntry>();

        private static GameAssetLibrary _cached;

        public IReadOnlyList<SpriteEntry> SpriteEntries => spriteEntries;
        public IReadOnlyList<AudioEntry> AudioEntries => audioEntries;

        public static GameAssetLibrary Load()
        {
            if (_cached == null)
                _cached = Resources.Load<GameAssetLibrary>("GameAssetLibrary");
            return _cached;
        }

        public static void ResetCache()
        {
            _cached = null;
        }

        public Sprite[] GetFrames(string key)
        {
            var entry = FindSprite(key);
            return entry != null ? entry.frames : null;
        }

        public Sprite GetSprite(string key)
        {
            var frames = GetFrames(key);
            return frames != null && frames.Length > 0 ? frames[0] : null;
        }

        public AudioClip GetClip(string key)
        {
            var entry = FindAudio(key);
            return entry != null ? entry.clip : null;
        }

        public void SetFrames(string key, Sprite[] frames)
        {
            if (string.IsNullOrEmpty(key)) return;
            var entry = FindSprite(key);
            if (entry == null)
            {
                entry = new SpriteEntry { key = key };
                spriteEntries.Add(entry);
            }
            entry.frames = frames ?? Array.Empty<Sprite>();
            MarkDirty();
        }

        public void SetClip(string key, AudioClip clip)
        {
            if (string.IsNullOrEmpty(key)) return;
            var entry = FindAudio(key);
            if (entry == null)
            {
                entry = new AudioEntry { key = key };
                audioEntries.Add(entry);
            }
            entry.clip = clip;
            MarkDirty();
        }

        public bool HasSpriteEntry(string key)
        {
            return FindSprite(key) != null;
        }

        public bool HasAudioEntry(string key)
        {
            return FindAudio(key) != null;
        }

        private SpriteEntry FindSprite(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            for (int i = 0; i < spriteEntries.Count; i++)
                if (spriteEntries[i] != null && spriteEntries[i].key == key)
                    return spriteEntries[i];
            return null;
        }

        private AudioEntry FindAudio(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            for (int i = 0; i < audioEntries.Count; i++)
                if (audioEntries[i] != null && audioEntries[i].key == key)
                    return audioEntries[i];
            return null;
        }

        private void MarkDirty()
        {
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
    }
}
