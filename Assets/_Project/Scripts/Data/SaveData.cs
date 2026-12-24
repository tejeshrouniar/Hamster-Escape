using System;
using System.Collections.Generic;

namespace HamsterEscape.Data
{
    [Serializable]
    public sealed class SaveData
    {
        public int schemaVersion = 1;
        public bool introSeen;
        public List<LevelProgress> levels = new List<LevelProgress>();
        public SettingsData settings = new SettingsData();
        public float totalPlayTimeSeconds;
    }

    [Serializable]
    public sealed class LevelProgress
    {
        public string levelId;
        public bool completed;
        public int bestSeeds;
        public float bestTimeSeconds;
    }

    [Serializable]
    public sealed class SettingsData
    {
        public float masterVolume = 1f;
        public float musicVolume = 0.8f;
        public float sfxVolume = 0.9f;
        public bool fullscreen = true;
        public bool screenShake = true;
        public bool captions = true;
    }

    public readonly struct LevelResult
    {
        public LevelResult(
            string levelId,
            int seedsCollected,
            float timeSeconds,
            bool firstCompletion,
            bool newBestSeeds,
            bool newBestTime)
        {
            LevelId = levelId;
            SeedsCollected = seedsCollected;
            TimeSeconds = timeSeconds;
            FirstCompletion = firstCompletion;
            NewBestSeeds = newBestSeeds;
            NewBestTime = newBestTime;
        }

        public string LevelId { get; }
        public int SeedsCollected { get; }
        public float TimeSeconds { get; }
        public bool FirstCompletion { get; }
        public bool NewBestSeeds { get; }
        public bool NewBestTime { get; }
    }
}
