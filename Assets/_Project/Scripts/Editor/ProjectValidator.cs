using System.Collections.Generic;
using HamsterEscape.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace HamsterEscape.Editor
{
    /// <summary>
    /// 3D project health validator: checks Level_Main in Build Settings, GameConfig refs,
    /// prefab directories, DeathFX + Effects shaders, Android URP binding, landscape orientation,
    /// stale removed prefabs, Pip point-filter import, and missing scripts in scene &amp; prefabs.
    /// </summary>
    public static class ProjectValidator
    {
        private const string MainSceneName = "Level_Main";
        private const string AndroidUrpPath = "Assets/Settings/Android_URP.asset";
        private const string QualitySettingsPath = "ProjectSettings/QualitySettings.asset";
        private const string StalePushToSocketPrefab = "Assets/Prefabs/Puzzles/PF_Puzzle_PushToSocket.prefab";
        private const string PipTexPath = "Assets/_Project/Art/Characters/Hamster/Textures/TEX_Hamster_Pip.png";

        private static readonly string[] RequiredPrefabFolders =
        {
            "Assets/Prefabs/Player",
            "Assets/Prefabs/Deaths",
            "Assets/Prefabs/Hazards",
            "Assets/Prefabs/Puzzles",
            "Assets/Prefabs/Props",
            "Assets/Prefabs/UI"
        };

        private static readonly string[] MissingScriptScanFolders =
        {
            "Assets/Prefabs/Player",
            "Assets/Prefabs/Deaths",
            "Assets/Prefabs/Hazards",
            "Assets/Prefabs/Puzzles",
            "Assets/Prefabs/UI"
        };

        private static readonly string[] RequiredDeathShaders =
        {
            "Kittu/ComicSquashFlat",
            "Kittu/WetFurDarken",
            "Kittu/SmearStretchTrail",
            "Kittu/FadeToDepthFog",
            "Kittu/XRaySkeletonBlink",
            "Kittu/CheekPuffThermal",
            "Kittu/CaramelToastRamp",
            "Kittu/SwirlSilhouetteMask",
            "Kittu/FreezeOutlineHighContrast",
            "Kittu/RibbonBookmarkProp",
            "Kittu/ToxicGreenRim",
            "Kittu/WindStretchSoot"
        };

        private static readonly string[] RequiredEffectShaders =
        {
            "Kittu/MeshHighlightURP",
            "Kittu/VacuumVortexURP",
            "Kittu/AirVentStreamURP",
            "Kittu/WaterRippleURP"
        };

        [MenuItem("Hamster Escape/Validate Project")]
        public static void Validate()
        {
            int errors = 0;
            int warnings = 0;

            // 1. Build Settings single-scene mandate (Level_Main only).
            if (!IsSceneInBuildSettings(MainSceneName))
            {
                Debug.LogError("[ProjectValidator] 'Level_Main' must be enabled in Build Settings.");
                errors++;
            }

            if (EditorBuildSettings.scenes.Length != 1)
            {
                Debug.LogWarning($"[ProjectValidator] Expected exactly 1 Build Settings scene (Level_Main), found {EditorBuildSettings.scenes.Length}.");
                warnings++;
            }

            // 2. GameConfig and LevelDefinitions.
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
                        Debug.LogWarning($"[ProjectValidator] Scene '{def.SceneName}' is not in Build Settings (run ShowcaseGymBuilder).");
                        warnings++;
                    }
                }
            }

            // 3. Prefab folders.
            for (int i = 0; i < RequiredPrefabFolders.Length; i++)
            {
                if (!AssetDatabase.IsValidFolder(RequiredPrefabFolders[i]))
                {
                    Debug.LogWarning($"[ProjectValidator] Missing prefab folder '{RequiredPrefabFolders[i]}' (run ShowcaseGymBuilder).");
                    warnings++;
                }
            }

            // 4. DeathFX & Effects shaders.
            for (int i = 0; i < RequiredDeathShaders.Length; i++)
            {
                if (Shader.Find(RequiredDeathShaders[i]) == null)
                {
                    Debug.LogError($"[ProjectValidator] Missing DeathFX shader: '{RequiredDeathShaders[i]}'.");
                    errors++;
                }
            }

            for (int i = 0; i < RequiredEffectShaders.Length; i++)
            {
                if (Shader.Find(RequiredEffectShaders[i]) == null)
                {
                    Debug.LogError($"[ProjectValidator] Missing Effects shader: '{RequiredEffectShaders[i]}'.");
                    errors++;
                }
            }

            // 5. Android URP asset exists & is assigned to Android default Quality level.
            UniversalRenderPipelineAsset androidUrp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AndroidUrpPath);
            if (androidUrp == null)
            {
                Debug.LogError($"[ProjectValidator] Missing Android URP asset at '{AndroidUrpPath}'. Run 'Hamster Escape/Setup Android URP Asset'.");
                errors++;
            }
            else if (!IsAndroidDefaultQualityAssigned(androidUrp, out string qualityDetail))
            {
                Debug.LogError($"[ProjectValidator] Android URP asset is not assigned to Android default Quality level: {qualityDetail}");
                errors++;
            }

            // 6. Landscape-only autorotation check.
            if (PlayerSettings.allowedAutorotateToPortrait || PlayerSettings.allowedAutorotateToPortraitUpsideDown)
            {
                Debug.LogError("[ProjectValidator] Portrait autorotation must be disabled (allowedAutorotateToPortrait and UpsideDown must be false).");
                errors++;
            }

            // 7. Stale removed prefab must not exist.
            if (AssetDatabase.LoadAssetAtPath<Object>(StalePushToSocketPrefab) != null)
            {
                Debug.LogError($"[ProjectValidator] Stale removed prefab still exists: '{StalePushToSocketPrefab}'.");
                errors++;
            }

            // 8. TEX_Hamster_Pip keeps FilterMode.Point.
            var pipImporter = AssetImporter.GetAtPath(PipTexPath) as TextureImporter;
            if (pipImporter != null)
            {
                if (pipImporter.filterMode != FilterMode.Point)
                {
                    Debug.LogWarning($"[ProjectValidator] '{PipTexPath}' should use FilterMode.Point (found {pipImporter.filterMode}).");
                    warnings++;
                }
            }
            else
            {
                Texture2D pipTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PipTexPath);
                if (pipTex != null && pipTex.filterMode != FilterMode.Point)
                {
                    Debug.LogWarning($"[ProjectValidator] '{PipTexPath}' should use FilterMode.Point (found {pipTex.filterMode}).");
                    warnings++;
                }
            }

            // 9. Missing scripts across Player, Deaths, Hazards, Puzzles, and UI prefabs.
            for (int f = 0; f < MissingScriptScanFolders.Length; f++)
            {
                if (!AssetDatabase.IsValidFolder(MissingScriptScanFolders[f])) continue;
                string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { MissingScriptScanFolders[f] });
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab != null)
                    {
                        warnings += CheckMissingScriptsRecursive(prefab.transform, path);
                    }
                }
            }

            // 10. Missing scripts in active scene.
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid())
            {
                GameObject[] roots = activeScene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    warnings += CheckMissingScriptsRecursive(roots[i].transform, activeScene.name);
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

        private static bool IsAndroidDefaultQualityAssigned(UniversalRenderPipelineAsset androidUrp, out string detail)
        {
            Object[] qsAssets = AssetDatabase.LoadAllAssetsAtPath(QualitySettingsPath);
            if (qsAssets == null || qsAssets.Length == 0 || qsAssets[0] == null)
            {
                detail = $"Could not load '{QualitySettingsPath}'.";
                return false;
            }

            var qsSo = new SerializedObject(qsAssets[0]);
            SerializedProperty levelsProp = qsSo.FindProperty("m_QualitySettings");
            if (levelsProp == null || !levelsProp.isArray || levelsProp.arraySize == 0)
            {
                detail = "'m_QualitySettings' array is missing or empty.";
                return false;
            }

            int androidQualityIndex = 2; // Fallback matching ProjectSettings default Medium tier.
            SerializedProperty perPlatform = qsSo.FindProperty("m_PerPlatformDefaultQuality");
            if (perPlatform != null && perPlatform.isArray)
            {
                for (int i = 0; i < perPlatform.arraySize; i++)
                {
                    SerializedProperty entry = perPlatform.GetArrayElementAtIndex(i);
                    SerializedProperty first = entry.FindPropertyRelative("first");
                    SerializedProperty second = entry.FindPropertyRelative("second");
                    if (first != null && second != null && first.stringValue == "Android")
                    {
                        androidQualityIndex = second.intValue;
                        break;
                    }
                }
            }

            if (androidQualityIndex < 0 || androidQualityIndex >= levelsProp.arraySize)
            {
                detail = $"Android default quality index {androidQualityIndex} out of range (0..{levelsProp.arraySize - 1}).";
                return false;
            }

            SerializedProperty levelProp = levelsProp.GetArrayElementAtIndex(androidQualityIndex);
            SerializedProperty rpProp = levelProp.FindPropertyRelative("customRenderPipeline");
            if (rpProp == null || rpProp.objectReferenceValue != androidUrp)
            {
                string currentName = rpProp != null && rpProp.objectReferenceValue != null ? rpProp.objectReferenceValue.name : "null";
                detail = $"Quality level {androidQualityIndex} uses '{currentName}' instead of '{androidUrp.name}'.";
                return false;
            }

            detail = "OK";
            return true;
        }

        private static bool IsSceneInBuildSettings(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return false;
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (!scenes[i].enabled) continue;
                string fileName = System.IO.Path.GetFileNameWithoutExtension(scenes[i].path);
                if (fileName == sceneName) return true;
            }

            return false;
        }

        private static int CheckMissingScriptsRecursive(Transform t, string contextLabel)
        {
            int count = 0;
            Component[] components = t.GetComponents<Component>();
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] == null)
                {
                    Debug.LogWarning($"[ProjectValidator] Missing script on '{t.name}' ({contextLabel}).", t.gameObject);
                    count++;
                }
            }

            for (int i = 0; i < t.childCount; i++)
            {
                count += CheckMissingScriptsRecursive(t.GetChild(i), contextLabel);
            }

            return count;
        }
    }
}
