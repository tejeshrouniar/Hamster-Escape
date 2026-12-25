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
                GetOrCreateLevel("Level_3D_Horror_Box", "level_3d_horror_box", "Level_3D_Horror_Box", "The Dark Box", "Hide from the giant hand and chew your way out", 3, MusicId.Level01Box, true)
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
