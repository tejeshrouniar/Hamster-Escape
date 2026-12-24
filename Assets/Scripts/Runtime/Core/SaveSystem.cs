using System;
using System.IO;
using UnityEngine;

namespace HamsterEscape
{
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public bool hasCompleted;
        public float bestTimeSeconds;
        public int bestSeedCount;
        public int totalCompletions;
        public bool muted;

        public SaveData Clone()
        {
            return new SaveData
            {
                version = version,
                hasCompleted = hasCompleted,
                bestTimeSeconds = bestTimeSeconds,
                bestSeedCount = bestSeedCount,
                totalCompletions = totalCompletions,
                muted = muted
            };
        }

        /// <summary>Repairs out-of-range values (e.g. from hand-edited or future-version files).</summary>
        public void Sanitize()
        {
            if (version <= 0) version = 1;
            if (float.IsNaN(bestTimeSeconds) || float.IsInfinity(bestTimeSeconds) || bestTimeSeconds < 0f)
                bestTimeSeconds = 0f;
            if (float.IsNaN(bestTimeSeconds)) bestTimeSeconds = 0f;
            if (bestSeedCount < 0) bestSeedCount = 0;
            if (totalCompletions < 0) totalCompletions = 0;
            if (!hasCompleted)
            {
                // Keep a clean slate for a profile that never finished a run.
                bestTimeSeconds = 0f;
            }
            if (totalCompletions > 0) hasCompleted = true;
        }
    }

    /// <summary>
    /// JSON save using UnityEngine.JsonUtility. All writes go under Application.persistentDataPath
    /// (writable on Windows, Android and iOS). Writes use a temp file + replace/copy fallback.
    /// </summary>
    public static class SaveSystem
    {
        public const string FileName = "save.json";
        private const string FolderName = "HamsterEscape";

        /// <summary>Test hook: when set, Load()/Save() use this directory instead of persistentDataPath.</summary>
        public static string DirectoryOverride;

        public static string SaveDirectory
        {
            get
            {
                if (!string.IsNullOrEmpty(DirectoryOverride))
                    return DirectoryOverride;
                return Path.Combine(Application.persistentDataPath, FolderName);
            }
        }

        public static string SavePath => Path.Combine(SaveDirectory, FileName);

        public static SaveData Load(string directory = null)
        {
            string dir = string.IsNullOrEmpty(directory) ? SaveDirectory : directory;
            string path = Path.Combine(dir, FileName);

            try
            {
                if (!File.Exists(path))
                    return new SaveData();

                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                    return new SaveData();

                var data = JsonUtility.FromJson<SaveData>(json);
                if (data == null)
                    return new SaveData();
                data.Sanitize();
                return data;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Could not read save at '{path}'. Starting with defaults. {ex.GetType().Name}: {ex.Message}");
                return new SaveData();
            }
        }

        public static bool Save(SaveData data, string directory = null)
        {
            if (data == null) data = new SaveData();
            data.Sanitize();

            string dir = string.IsNullOrEmpty(directory) ? SaveDirectory : directory;
            string path = Path.Combine(dir, FileName);
            string tmpPath = path + ".tmp";

            try
            {
                Directory.CreateDirectory(dir);
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(tmpPath, json);

                if (File.Exists(path))
                {
                    try
                    {
                        File.Replace(tmpPath, path, null);
                    }
                    catch (Exception)
                    {
                        // Some mobile file systems do not support File.Replace; copy + delete is a safe fallback.
                        File.Copy(tmpPath, path, true);
                        TryDelete(tmpPath);
                    }
                }
                else
                {
                    File.Move(tmpPath, path);
                }
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Could not write save at '{path}'. {ex.GetType().Name}: {ex.Message}");
                TryDelete(tmpPath);
                return false;
            }
        }

        public static void DeleteSave(string directory = null)
        {
            string dir = string.IsNullOrEmpty(directory) ? SaveDirectory : directory;
            string path = Path.Combine(dir, FileName);
            TryDelete(path);
            TryDelete(path + ".tmp");
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception)
            {
                // Best effort cleanup only.
            }
        }
    }
}
