using System.Collections.Generic;
using HamsterEscape.Data;
using UnityEditor;
using UnityEngine;

namespace HamsterEscape.Editor
{
    /// <summary>
    /// Idempotently creates the default ScriptableObject config and level assets under Assets/_Project/Data/.
    /// </summary>
    public static class DefaultAssetsCreator
    {
        private const string ConfigFolder = "Assets/_Project/Data/Config";
        private const string LevelsFolder = "Assets/_Project/Data/Levels";

        [MenuItem("Hamster Escape/Create Default Config Assets")]
        public static void CreateAll()
        {
            EnsureFolder(ConfigFolder);
            EnsureFolder(LevelsFolder);

            PlayerConfig playerConfig = GetOrCreate<PlayerConfig>($"{ConfigFolder}/PlayerConfig.asset");
            CameraConfig cameraConfig = GetOrCreate<CameraConfig>($"{ConfigFolder}/CameraConfig.asset");
            AudioCatalog audioCatalog = GetOrCreate<AudioCatalog>($"{ConfigFolder}/AudioCatalog.asset");
            UITheme uiTheme = GetOrCreate<UITheme>($"{ConfigFolder}/UITheme.asset");
            GameConfig gameConfig = GetOrCreate<GameConfig>($"{ConfigFolder}/GameConfig.asset");

            var levels = new List<LevelDefinition>
            {
                GetOrCreateLevel("Level_01_TheBox", "level_01_the_box", "Level_01_TheBox", "The Box", "Escape the shipping box", 3, MusicId.Level01Box, false),
                GetOrCreateLevel("Level_02_StockroomShuffle", "level_02_stockroom_shuffle", "Level_02_StockroomShuffle", "Stockroom Shuffle", "Push, drop and dig around", 3, MusicId.Level02Stockroom, false),
                GetOrCreateLevel("Level_03_WheelOfFortune", "level_03_wheel_of_fortune", "Level_03_WheelOfFortune", "Wheel of Fortune", "Spin the wheel, open the gate", 3, MusicId.Level03Wheel, false),
                GetOrCreateLevel("Level_04_LeakyBusiness", "level_04_leaky_business", "Level_04_LeakyBusiness", "Leaky Business", "Water softens tough cardboard", 3, MusicId.Level04Cleaning, false),
                GetOrCreateLevel("Level_05_TheGreatEscape", "level_05_the_great_escape", "Level_05_TheGreatEscape", "The Great Escape", "Past the cat and into the garden", 3, MusicId.Level05ShopFront, true)
            };

            gameConfig.SetLevels(levels);
            EditorUtility.SetDirty(gameConfig);
            EditorUtility.SetDirty(playerConfig);
            EditorUtility.SetDirty(cameraConfig);
            EditorUtility.SetDirty(audioCatalog);
            EditorUtility.SetDirty(uiTheme);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[DefaultAssetsCreator] Created/verified all default config and level definition assets.");
        }

        private static LevelDefinition GetOrCreateLevel(
            string assetName,
            string levelId,
            string sceneName,
            string displayTitle,
            string subtitle,
            int seedCount,
            MusicId musicId,
            bool isFinalLevel)
        {
            string path = $"{LevelsFolder}/{assetName}.asset";
            LevelDefinition def = GetOrCreate<LevelDefinition>(path);
            def.Configure(levelId, sceneName, displayTitle, subtitle, seedCount, musicId, isFinalLevel);
            EditorUtility.SetDirty(def);
            return def;
        }

        private static T GetOrCreate<T>(string assetPath) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            T instance = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(instance, assetPath);
            return instance;
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }
    }
}
