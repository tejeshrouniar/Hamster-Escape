using System;
using System.IO;
using HamsterEscape.Data;
using HamsterEscape.Utilities;
using UnityEngine;

namespace HamsterEscape.Core
{
    /// <summary>
    /// Atomic JSON save/load service with corrupt and future-version preservation (Architecture 7.3).
    /// Supports injectable base directory so tests never touch Application.persistentDataPath.
    /// </summary>
    public sealed class SaveService
    {
        public const string SaveFileName = "save.json";
        public const string TempFileName = "save.json.tmp";
        public const string CorruptFileName = "save.corrupt.json";
        public const string FutureFileName = "save.future.json";

        private readonly string _directory;
        private readonly GameConfig _config;
        private bool _dirty;

        public SaveService(GameConfig config, string baseDirectory = null)
        {
            _config = config;
            _directory = string.IsNullOrEmpty(baseDirectory) ? Application.persistentDataPath : baseDirectory;
            Current = SaveDataRules.CreateDefaults(_config);
        }

        public SaveData Current { get; private set; }
        public string SaveFilePath => Path.Combine(_directory, SaveFileName);
        public string DirectoryPath => _directory;
        public bool IsDirty => _dirty;

        public event Action Changed;
        public event Action<SettingsData> SettingsChanged;

        public SaveData Load()
        {
            string path = SaveFilePath;
            if (!File.Exists(path))
            {
                Current = SaveDataRules.CreateDefaults(_config);
                _dirty = false;
                Changed?.Invoke();
                return Current;
            }

            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    PreserveBadFile(path, CorruptFileName, "Empty save file.");
                    Current = SaveDataRules.CreateDefaults(_config);
                    _dirty = false;
                    Changed?.Invoke();
                    return Current;
                }

                SaveData parsed = JsonUtility.FromJson<SaveData>(json);
                if (parsed == null)
                {
                    PreserveBadFile(path, CorruptFileName, "Failed to deserialize save file.");
                    Current = SaveDataRules.CreateDefaults(_config);
                    _dirty = false;
                    Changed?.Invoke();
                    return Current;
                }

                if (parsed.schemaVersion > SaveDataRules.CurrentSchemaVersion)
                {
                    PreserveBadFile(path, FutureFileName, $"Save schema {parsed.schemaVersion} is newer than supported {SaveDataRules.CurrentSchemaVersion}.");
                    Current = SaveDataRules.CreateDefaults(_config);
                    _dirty = false;
                    Changed?.Invoke();
                    return Current;
                }

                Current = SaveDataRules.Normalize(parsed, _config);
                _dirty = false;
                Changed?.Invoke();
                return Current;
            }
            catch (Exception ex)
            {
                PreserveBadFile(path, CorruptFileName, $"Error reading save file: {ex.Message}");
                Current = SaveDataRules.CreateDefaults(_config);
                _dirty = false;
                Changed?.Invoke();
                return Current;
            }
        }

        public bool Save()
        {
            try
            {
                if (!Directory.Exists(_directory))
                {
                    Directory.CreateDirectory(_directory);
                }

                SaveDataRules.Normalize(Current, _config);
                string json = JsonUtility.ToJson(Current, prettyPrint: true);
                string tempPath = Path.Combine(_directory, TempFileName);
                string finalPath = SaveFilePath;

                File.WriteAllText(tempPath, json);

                if (File.Exists(finalPath))
                {
                    try
                    {
                        File.Replace(tempPath, finalPath, destinationBackupFileName: null);
                    }
                    catch
                    {
                        File.Delete(finalPath);
                        File.Move(tempPath, finalPath);
                    }
                }
                else
                {
                    File.Move(tempPath, finalPath);
                }

                _dirty = false;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveService] Failed to save '{SaveFilePath}': {ex.Message}");
                return false;
            }
        }

        public void MarkDirty()
        {
            _dirty = true;
        }

        public void Flush()
        {
            if (_dirty)
            {
                Save();
            }
        }

        public LevelResult RecordLevelCompletion(string levelId, int seedsCollected, float timeSeconds)
        {
            LevelResult result = SaveDataRules.ApplyCompletion(Current, _config, levelId, seedsCollected, timeSeconds);
            Save();
            Changed?.Invoke();
            return result;
        }

        public void MarkIntroSeen()
        {
            if (Current.introSeen)
            {
                return;
            }

            Current.introSeen = true;
            Save();
            Changed?.Invoke();
        }

        public void UpdateSettings(SettingsData updated, bool flushImmediately = false)
        {
            if (updated == null)
            {
                return;
            }

            Current.settings = updated;
            SaveDataRules.Normalize(Current, _config);
            _dirty = true;

            if (flushImmediately)
            {
                Save();
            }

            SettingsChanged?.Invoke(Current.settings);
            Changed?.Invoke();
        }

        public void ResetSave()
        {
            Current = SaveDataRules.CreateDefaults(_config);
            Save();
            SettingsChanged?.Invoke(Current.settings);
            Changed?.Invoke();
        }

        private void PreserveBadFile(string sourcePath, string backupFileName, string reason)
        {
            Debug.LogWarning($"[SaveService] {reason} Preserving as {backupFileName}.");
            try
            {
                string backupPath = Path.Combine(_directory, backupFileName);
                File.Copy(sourcePath, backupPath, overwrite: true);
            }
            catch (Exception copyEx)
            {
                Debug.LogWarning($"[SaveService] Could not preserve '{backupFileName}': {copyEx.Message}");
            }
        }
    }
}
