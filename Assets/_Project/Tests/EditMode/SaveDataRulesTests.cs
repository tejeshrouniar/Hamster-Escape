using System;
using System.Collections.Generic;
using System.IO;
using HamsterEscape.Core;
using HamsterEscape.Data;
using HamsterEscape.Utilities;
using NUnit.Framework;
using UnityEngine;

namespace HamsterEscape.Tests.EditMode
{
    public sealed class SaveDataRulesTests
    {
        private GameConfig _config;
        private List<LevelDefinition> _levels;
        private string _tempDir;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<GameConfig>();
            _levels = new List<LevelDefinition>
            {
                CreateLevel("level_01", "Level_01", 3),
                CreateLevel("level_02", "Level_02", 3),
                CreateLevel("level_03", "Level_03", 3)
            };
            _config.SetLevels(_levels);

            _tempDir = Path.Combine(Path.GetTempPath(), "HamsterEscapeTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }

            if (_config != null)
            {
                UnityEngine.Object.DestroyImmediate(_config);
            }

            for (int i = 0; i < _levels.Count; i++)
            {
                if (_levels[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_levels[i]);
                }
            }
        }

        [Test]
        public void Normalize_ClampsValuesAndDropsUnknownLevels()
        {
            var raw = new SaveData
            {
                schemaVersion = 0,
                settings = new SettingsData { masterVolume = 2.5f, musicVolume = -1f, sfxVolume = 0.5f },
                levels = new List<LevelProgress>
                {
                    new LevelProgress { levelId = "unknown_level", completed = true, bestSeeds = 3, bestTimeSeconds = 10f },
                    new LevelProgress { levelId = "level_01", completed = true, bestSeeds = 99, bestTimeSeconds = 42f },
                    new LevelProgress { levelId = "level_02", completed = false, bestSeeds = -2, bestTimeSeconds = 50f }
                }
            };

            SaveData normalized = SaveDataRules.Normalize(raw, _config);

            Assert.AreEqual(SaveDataRules.CurrentSchemaVersion, normalized.schemaVersion);
            Assert.AreEqual(1f, normalized.settings.masterVolume, 0.001f);
            Assert.AreEqual(0f, normalized.settings.musicVolume, 0.001f);
            Assert.AreEqual(0.5f, normalized.settings.sfxVolume, 0.001f);
            Assert.AreEqual(3, normalized.levels.Count);
            Assert.AreEqual(3, normalized.levels[0].bestSeeds);
            Assert.AreEqual(42f, normalized.levels[0].bestTimeSeconds, 0.001f);
            Assert.AreEqual(0, normalized.levels[1].bestSeeds);
            Assert.AreEqual(0f, normalized.levels[1].bestTimeSeconds, 0.001f);
        }

        [Test]
        public void ApplyCompletion_KeepsBestSeedsAndLowestPositiveTime()
        {
            SaveData data = SaveDataRules.CreateDefaults(_config);

            LevelResult first = SaveDataRules.ApplyCompletion(data, _config, "level_01", 2, 120f);
            Assert.IsTrue(first.FirstCompletion);
            Assert.IsTrue(first.NewBestSeeds);
            Assert.IsTrue(first.NewBestTime);

            LevelResult second = SaveDataRules.ApplyCompletion(data, _config, "level_01", 1, 90f);
            Assert.IsFalse(second.FirstCompletion);
            Assert.IsFalse(second.NewBestSeeds);
            Assert.IsTrue(second.NewBestTime);
            Assert.AreEqual(2, data.levels[0].bestSeeds);
            Assert.AreEqual(90f, data.levels[0].bestTimeSeconds, 0.001f);
        }

        [Test]
        public void UnlockRules_UnlocksNextOnlyAfterPreviousCompleted()
        {
            SaveData data = SaveDataRules.CreateDefaults(_config);
            Assert.IsTrue(LevelProgressRules.IsUnlocked(data, 0));
            Assert.IsFalse(LevelProgressRules.IsUnlocked(data, 1));
            Assert.IsFalse(LevelProgressRules.IsUnlocked(data, 2));

            SaveDataRules.ApplyCompletion(data, _config, "level_01", 0, 60f);
            Assert.IsTrue(LevelProgressRules.IsUnlocked(data, 1));
            Assert.IsFalse(LevelProgressRules.IsUnlocked(data, 2));
        }

        [Test]
        public void SaveService_RoundTripsAndHandlesCorruptAndFutureFiles()
        {
            var service = new SaveService(_config, _tempDir);
            service.RecordLevelCompletion("level_01", 3, 55f);

            var reloaded = new SaveService(_config, _tempDir);
            reloaded.Load();
            Assert.IsTrue(reloaded.Current.levels[0].completed);
            Assert.AreEqual(3, reloaded.Current.levels[0].bestSeeds);

            // Corrupt file -> preserved as save.corrupt.json, defaults returned.
            File.WriteAllText(reloaded.SaveFilePath, "{not valid json");
            reloaded.Load();
            Assert.IsTrue(File.Exists(Path.Combine(_tempDir, SaveService.CorruptFileName)));
            Assert.IsFalse(reloaded.Current.levels[0].completed);

            // Future schema -> preserved as save.future.json, defaults returned.
            File.WriteAllText(reloaded.SaveFilePath, "{\"schemaVersion\": 99}");
            reloaded.Load();
            Assert.IsTrue(File.Exists(Path.Combine(_tempDir, SaveService.FutureFileName)));
            Assert.AreEqual(SaveDataRules.CurrentSchemaVersion, reloaded.Current.schemaVersion);
        }

        private static LevelDefinition CreateLevel(string id, string sceneName, int seeds)
        {
            var def = ScriptableObject.CreateInstance<LevelDefinition>();
            def.Configure(id, sceneName, id, string.Empty, seeds, MusicId.Level01Box, false);
            return def;
        }
    }
}
