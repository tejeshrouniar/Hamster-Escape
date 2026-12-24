using HamsterEscape.Data;

namespace HamsterEscape.Utilities
{
    /// <summary>
    /// Pure level unlock and progress query helpers (Architecture 7.3).
    /// </summary>
    public static class LevelProgressRules
    {
        public static bool IsUnlocked(SaveData save, int levelIndex)
        {
            if (levelIndex <= 0)
            {
                return true;
            }

            if (save == null || save.levels == null || levelIndex >= save.levels.Count)
            {
                return false;
            }

            LevelProgress current = save.levels[levelIndex];
            LevelProgress previous = save.levels[levelIndex - 1];
            return (previous != null && previous.completed) || (current != null && current.completed);
        }

        public static bool HasAnyProgress(SaveData save)
        {
            if (save == null || save.levels == null)
            {
                return false;
            }

            for (int i = 0; i < save.levels.Count; i++)
            {
                if (save.levels[i] != null && save.levels[i].completed)
                {
                    return true;
                }
            }

            return false;
        }

        public static int GetContinueLevelIndex(SaveData save)
        {
            if (save == null || save.levels == null || save.levels.Count == 0)
            {
                return 0;
            }

            for (int i = 0; i < save.levels.Count; i++)
            {
                if (save.levels[i] != null && !save.levels[i].completed)
                {
                    return i;
                }
            }

            return save.levels.Count - 1;
        }
    }
}
