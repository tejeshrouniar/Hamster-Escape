using System.Collections.Generic;
using HamsterEscape.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HamsterEscape.Editor
{
    /// <summary>
    /// Project health validator (T-107): checks layers, sorting layers, config references,
    /// duplicate level IDs, Build Settings scenes, and missing scripts in open scenes.
    /// </summary>
    public static class ProjectValidator
    {
        private static readonly string[] RequiredPhysicsLayers =
        {
            "Player",
            "Ground",
            "Cardboard",
            "Pushable",
            "ChewTarget",
            "Pickup",
            "Hazard",
            "Trigger"
        };

        private static readonly string[] RequiredSortingLayers =
        {
            "BackgroundFar",
            "BackgroundMid",
            "BackgroundNear",
            "Gameplay",
            "VFX",
            "Foreground",
            "UIWorld"
        };

        [MenuItem("Hamster Escape/Validate Project")]
        public static void Validate()
        {
            int errors = 0;
            int warnings = 0;

            // 1. Physics layers.
            for (int i = 0; i < RequiredPhysicsLayers.Length; i++)
            {
                string layerName = RequiredPhysicsLayers[i];
                if (LayerMask.NameToLayer(layerName) < 0)
                {
                    Debug.LogError($"[ProjectValidator] Missing physics layer: '{layerName}'");
                    errors++;
                }
            }

            // 2. Sorting layers.
            var existingSortingLayers = new HashSet<string>();
            SortingLayer[] sortingLayers = SortingLayer.layers;
            for (int i = 0; i < sortingLayers.Length; i++)
            {
                existingSortingLayers.Add(sortingLayers[i].name);
            }

            for (int i = 0; i < RequiredSortingLayers.Length; i++)
            {
                string layerName = RequiredSortingLayers[i];
                if (!existingSortingLayers.Contains(layerName))
                {
                    Debug.LogError($"[ProjectValidator] Missing sorting layer: '{layerName}'");
                    errors++;
                }
            }

            // 2.5 Physics 2D matrix sanity check (Architecture 9.2).
            int playerLayer = LayerMask.NameToLayer("Player");
            int groundLayer = LayerMask.NameToLayer("Ground");
            int cardboardLayer = LayerMask.NameToLayer("Cardboard");
            int chewTargetLayer = LayerMask.NameToLayer("ChewTarget");
            if (playerLayer >= 0 && groundLayer >= 0 && Physics2D.GetIgnoreLayerCollision(playerLayer, groundLayer))
            {
                Debug.LogError("[ProjectValidator] Physics2D: Player vs Ground should be enabled.");
                errors++;
            }

            if (chewTargetLayer >= 0 && groundLayer >= 0 && !Physics2D.GetIgnoreLayerCollision(chewTargetLayer, groundLayer))
            {
                Debug.LogWarning("[ProjectValidator] Physics2D: ChewTarget vs Ground should be disabled (run 'Hamster Escape/Configure Project (T-101)').");
                warnings++;
            }

            if (cardboardLayer >= 0 && groundLayer >= 0 && !Physics2D.GetIgnoreLayerCollision(cardboardLayer, groundLayer))
            {
                Debug.LogWarning("[ProjectValidator] Physics2D: Cardboard vs Ground should be disabled (run 'Hamster Escape/Configure Project (T-101)').");
                warnings++;
            }

            // 3. GameConfig and LevelDefinitions.
            GameConfig gameConfig = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            if (gameConfig == null)
            {
                Debug.LogWarning("[ProjectValidator] GameConfig.asset not found. Run 'Hamster Escape/Create Default Config Assets'.");
                warnings++;
            }
            else
            {
                var seenIds = new HashSet<string>();
                for (int i = 0; i < gameConfig.Levels.Count; i++)
                {
                    LevelDefinition def = gameConfig.Levels[i];
                    if (def == null)
                    {
                        Debug.LogError($"[ProjectValidator] GameConfig.Levels[{i}] is null.");
                        errors++;
                        continue;
                    }

                    if (string.IsNullOrEmpty(def.LevelId))
                    {
                        Debug.LogError($"[ProjectValidator] LevelDefinition '{def.name}' has an empty LevelId.");
                        errors++;
                    }
                    else if (!seenIds.Add(def.LevelId))
                    {
                        Debug.LogError($"[ProjectValidator] Duplicate LevelId: '{def.LevelId}'.");
                        errors++;
                    }

                    if (!IsSceneInBuildSettings(def.SceneName))
                    {
                        Debug.LogWarning($"[ProjectValidator] Scene '{def.SceneName}' is not yet in Build Settings.");
                        warnings++;
                    }
                }
            }

            // 4. Missing scripts in active scene.
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid())
            {
                GameObject[] roots = activeScene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    warnings += CheckMissingScriptsRecursive(roots[i].transform);
                }
            }

            if (errors == 0 && warnings == 0)
            {
                Debug.Log("[ProjectValidator] PASSED with 0 errors and 0 warnings.");
            }
            else
            {
                Debug.Log($"[ProjectValidator] Finished with {errors} error(s) and {warnings} warning(s).");
            }
        }

        private static bool IsSceneInBuildSettings(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                return false;
            }

            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (!scenes[i].enabled)
                {
                    continue;
                }

                string path = scenes[i].path;
                string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
                if (fileName == sceneName)
                {
                    return true;
                }
            }

            return false;
        }

        private static int CheckMissingScriptsRecursive(Transform t)
        {
            int count = 0;
            Component[] components = t.GetComponents<Component>();
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] == null)
                {
                    Debug.LogWarning($"[ProjectValidator] Missing script on '{t.name}'.", t.gameObject);
                    count++;
                }
            }

            for (int i = 0; i < t.childCount; i++)
            {
                count += CheckMissingScriptsRecursive(t.GetChild(i));
            }

            return count;
        }
    }
}
