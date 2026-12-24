using System.Collections.Generic;
using HamsterEscape.Data;

namespace HamsterEscape.Utilities
{
    /// <summary>
    /// Pure normalization and merge rules for SaveData (Architecture 7.3).
    /// </summary>
    public static class SaveDataRules
    {
        public const int CurrentSchemaVersion = 1;
        public const int DefaultMaxSeedsPerLevel = 3;

        public static SaveData CreateDefaults(GameConfig config)
        {
            var data = new SaveData();
            return Normalize(data, config);
        }

        public static SaveData Normalize(SaveData data, GameConfig config)
        {
            if (data == null)
            {
                data = new SaveData();
            }

            data.schemaVersion = CurrentSchemaVersion;

            if (data.settings == null)
            {
                data.settings = new SettingsData();
            }

            data.settings.masterVolume = Clamp01(data.settings.masterVolume);
            data.settings.musicVolume = Clamp01(data.settings.musicVolume);
            data.settings.sfxVolume = Clamp01(data.settings.sfxVolume);

            if (data.totalPlayTimeSeconds < 0f || float.IsNaN(data.totalPlayTimeSeconds))
            {
                data.totalPlayTimeSeconds = 0f;
            }

            if (data.levels == null)
            {
                data.levels = new List<LevelProgress>();
            }

            if (config == null || config.Levels == null || config.Levels.Count == 0)
            {
                return data;
            }

            var normalizedLevels = new List<LevelProgress>(config.Levels.Count);
            for (int i = 0; i < config.Levels.Count; i++)
            {
                LevelDefinition def = config.Levels[i];
                if (def == null || string.IsNullOrEmpty(def.LevelId))
                {
                    continue;
                }

                LevelProgress existing = FindById(data.levels, def.LevelId);
                int maxSeeds = def.SeedCount > 0 ? def.SeedCount : DefaultMaxSeedsPerLevel;

                var progress = new LevelProgress
                {
                    levelId = def.LevelId,
                    completed = existing != null && existing.completed,
                    bestSeeds = existing != null ? ClampInt(existing.bestSeeds, 0, maxSeeds) : 0,
                    bestTimeSeconds = existing != null && existing.completed && existing.bestTimeSeconds > 0f && !float.IsNaN(existing.bestTimeSeconds)
                        ? existing.bestTimeSeconds
                        : 0f
                };

                normalizedLevels.Add(progress);
            }

            data.levels = normalizedLevels;
            return data;
        }

        public static LevelResult ApplyCompletion(SaveData data, GameConfig config, string levelId, int seedsCollected, float timeSeconds)
        {
            Normalize(data, config);

            LevelDefinition def = config != null ? config.GetLevelById(levelId) : null;
            int maxSeeds = def != null && def.SeedCount > 0 ? def.SeedCount : DefaultMaxSeedsPerLevel;
            int clampedSeeds = ClampInt(seedsCollected, 0, maxSeeds);
            float safeTime = timeSeconds > 0f && !float.IsNaN(timeSeconds) ? timeSeconds : 0f;

            LevelProgress entry = FindById(data.levels, levelId);
            if (entry == null)
            {
                entry = new LevelProgress { levelId = levelId };
                data.levels.Add(entry);
            }

            bool firstCompletion = !entry.completed;
            bool newBestSeeds = clampedSeeds > entry.bestSeeds;
            bool newBestTime = safeTime > 0f && (entry.bestTimeSeconds <= 0f || safeTime < entry.bestTimeSeconds);

            entry.completed = true;
            if (newBestSeeds)
            {
                entry.bestSeeds = clampedSeeds;
            }

            if (newBestTime)
            {
                entry.bestTimeSeconds = safeTime;
            }

            data.totalPlayTimeSeconds += safeTime;

            return new LevelResult(levelId, clampedSeeds, safeTime, firstCompletion, newBestSeeds, newBestTime);
        }

        public static int GetTotalBestSeeds(SaveData data)
        {
            if (data == null || data.levels == null)
            {
                return 0;
            }

            int sum = 0;
            for (int i = 0; i < data.levels.Count; i++)
            {
                if (data.levels[i] != null && data.levels[i].bestSeeds > 0)
                {
                    sum += data.levels[i].bestSeeds;
                }
            }

            return sum;
        }

        private static LevelProgress FindById(List<LevelProgress> levels, string levelId)
        {
            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i] != null && levels[i].levelId == levelId)
                {
                    return levels[i];
                }
            }

            return null;
        }

        private static float Clamp01(float value)
        {
            if (float.IsNaN(value) || value < 0f)
            {
                return 0f;
            }

            return value > 1f ? 1f : value;
        }

        private static int ClampInt(int value, int min, int max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }
    }
}
