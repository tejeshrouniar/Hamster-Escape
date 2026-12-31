using System.Collections.Generic;
using HamsterEscape.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HamsterEscape.Editor
{
    /// <summary>
    /// 3D project health validator: checks Level_Main single-scene Build Settings, GameConfig refs,
    /// prefab directories, DeathFX + Effects shaders, Android URP binding, WebGL decompression fallback,
    /// landscape orientation, stale removed prefabs, Pip Bilinear import, all 25 SqueakOut textures,
    /// all 10 rounded UI sprites, all 25 SFX clips, PF_ShowcaseHUD rounded sprite wiring &amp; raycastTarget
    /// hygiene, and missing scripts in scene &amp; prefabs.
    /// </summary>
    public static class ProjectValidator
    {
        private const string MainSceneName = "Level_Main";
        private const string AndroidUrpPath = "Assets/Settings/Android_URP.asset";
        private const string QualitySettingsPath = "ProjectSettings/QualitySettings.asset";
        private const string StalePushToSocketPrefab = "Assets/Prefabs/Puzzles/PF_Puzzle_PushToSocket.prefab";
        private const string PipTexPath = "Assets/_Project/Art/Characters/Hamster/Textures/TEX_Hamster_Pip.png";
        private const string TexDir = "Assets/_Project/Art/Textures/SqueakOut/";
        private const string UiDir = "Assets/_Project/Art/UI/";
        private const string AudDir = "Assets/_Project/Audio/SqueakOut/";
        private const string HudPrefabPath = "Assets/Prefabs/UI/PF_ShowcaseHUD.prefab";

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

        private static readonly string[] RequiredTextures =
        {
            "TEX_Cardboard_Dry.png", "TEX_Cardboard_Dry_Normal.png",
            "TEX_Cardboard_Wet.png", "TEX_Cardboard_Wet_Normal.png",
            "TEX_Cardboard_Reinforced.png", "TEX_Kitchen_Tile.png",
            "TEX_Glue_Amber.png", "TEX_Glue_Amber_Normal.png",
            "TEX_Water_Ripple.png", "TEX_Water_Ripple_Normal.png",
            "TEX_Showroom_Floor.png", "TEX_Showroom_Floor_Normal.png",
            "TEX_Wood_Oak.png", "TEX_Wood_Oak_Normal.png",
            "TEX_Brushed_Metal.png", "TEX_Brushed_Metal_Normal.png",
            "TEX_Blood_Splat.png", "TEX_TV_Static.png", "TEX_XRay_Ribs.png",
            "TEX_VFX_Droplet.png", "TEX_VFX_SoftPuff.png", "TEX_VFX_WindRibbon.png",
            "TEX_VFX_Spark.png", "TEX_VFX_DustMote.png"
        };

        private static readonly string[] RequiredUiSprites =
        {
            "UI_RoundedPanel.png", "UI_RoundedBorder.png", "UI_PillButton.png",
            "UI_CircleSoft.png", "UI_CircleButton.png", "UI_RingJoystick.png",
            "UI_IconHeart.png", "UI_IconPause.png", "UI_IconSkull.png", "UI_WheelZones.png"
        };

        private static readonly string[] RequiredSfx =
        {
            "sfx_blender_whir.wav", "sfx_blood_splat.wav", "sfx_book_slam.wav",
            "sfx_cardboard_rip.wav", "sfx_chew_crunch.wav", "sfx_electric_zap.wav",
            "sfx_footstep_patter.wav", "sfx_glue_squelch.wav", "sfx_hairdryer_pop.wav",
            "sfx_hand_slam.wav", "sfx_jump_boing.wav", "sfx_land_soft.wav",
            "sfx_mouse_snap.wav", "sfx_plug_click.wav", "sfx_reinforced_thud.wav",
            "sfx_roomba_bonk.wav", "sfx_sad_kazoo.wav", "sfx_squeak_happy.wav",
            "sfx_squeak_scared.wav", "sfx_thunder_boom.wav", "sfx_tv_scare.wav",
            "sfx_ui_tap.wav", "sfx_vacuum_roar.wav", "sfx_water_drip.wav",
            "sfx_wheel_spin.wav"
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

            // 6. Landscape-only autorotation & WebGL itch.io decompression fallback.
            if (PlayerSettings.allowedAutorotateToPortrait || PlayerSettings.allowedAutorotateToPortraitUpsideDown)
            {
                Debug.LogError("[ProjectValidator] Portrait autorotation must be disabled (allowedAutorotateToPortrait and UpsideDown must be false).");
                errors++;
            }

            if (!PlayerSettings.WebGL.decompressionFallback)
            {
                Debug.LogWarning("[ProjectValidator] PlayerSettings.WebGL.decompressionFallback should be enabled for itch.io Brotli builds.");
                warnings++;
            }

            // 7. Stale removed prefab must not exist.
            if (AssetDatabase.LoadAssetAtPath<Object>(StalePushToSocketPrefab) != null)
            {
                Debug.LogError($"[ProjectValidator] Stale removed prefab still exists: '{StalePushToSocketPrefab}'.");
                errors++;
            }

            // 8. TEX_Hamster_Pip uses FilterMode.Bilinear for smooth organic fur & eye catchlights.
            var pipImporter = AssetImporter.GetAtPath(PipTexPath) as TextureImporter;
            if (pipImporter != null)
            {
                if (pipImporter.filterMode != FilterMode.Bilinear)
                {
                    Debug.LogWarning($"[ProjectValidator] '{PipTexPath}' should use FilterMode.Bilinear (found {pipImporter.filterMode}).");
                    warnings++;
                }
            }
            else
            {
                Texture2D pipTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PipTexPath);
                if (pipTex != null && pipTex.filterMode != FilterMode.Bilinear)
                {
                    Debug.LogWarning($"[ProjectValidator] '{PipTexPath}' should use FilterMode.Bilinear (found {pipTex.filterMode}).");
                    warnings++;
                }
            }

            // 9. Required SqueakOut textures, UI sprites, and SFX clips.
            for (int i = 0; i < RequiredTextures.Length; i++)
            {
                string path = TexDir + RequiredTextures[i];
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null)
                {
                    Debug.LogError($"[ProjectValidator] Missing required texture: '{path}'.");
                    errors++;
                }
            }

            for (int i = 0; i < RequiredUiSprites.Length; i++)
            {
                string path = UiDir + RequiredUiSprites[i];
                if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
                {
                    Debug.LogWarning($"[ProjectValidator] UI sprite missing or not yet imported as Sprite: '{path}' (run ShowcaseGymBuilder).");
                    warnings++;
                }
            }

            for (int i = 0; i < RequiredSfx.Length; i++)
            {
                string path = AudDir + RequiredSfx[i];
                if (AssetDatabase.LoadAssetAtPath<AudioClip>(path) == null)
                {
                    Debug.LogError($"[ProjectValidator] Missing required SFX clip: '{path}'.");
                    errors++;
                }
            }

            // 10. PF_ShowcaseHUD rounded sprites & raycastTarget check.
            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath);
            if (hudPrefab != null)
            {
                int sharpCount = 0;
                Image[] imgs = hudPrefab.GetComponentsInChildren<Image>(true);
                for (int i = 0; i < imgs.Length; i++)
                {
                    if (imgs[i].color.a > 0.05f && imgs[i].sprite == null)
                    {
                        sharpCount++;
                    }
                }

                if (sharpCount > 0)
                {
                    Debug.LogWarning($"[ProjectValidator] '{HudPrefabPath}' has {sharpCount} visible Image(s) without a rounded sprite (re-run ShowcaseGymBuilder).");
                    warnings++;
                }

                Text[] texts = hudPrefab.GetComponentsInChildren<Text>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    if (texts[i].raycastTarget)
                    {
                        Debug.LogWarning($"[ProjectValidator] Text '{texts[i].name}' in HUD has raycastTarget=true.");
                        warnings++;
                    }
                }
            }

            // 11. ParticleSystem presence check in active scene.
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid())
            {
                int psCount = 0;
                GameObject[] roots = activeScene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    warnings += CheckMissingScriptsRecursive(roots[i].transform, activeScene.name);
                    psCount += roots[i].GetComponentsInChildren<ParticleSystem>(true).Length;
                }

                if (psCount == 0 && activeScene.name == MainSceneName)
                {
                    Debug.LogWarning("[ProjectValidator] No ParticleSystem rigs found in Level_Main (re-run ShowcaseGymBuilder).");
                    warnings++;
                }
            }

            // 12. Missing scripts across Player, Deaths, Hazards, Puzzles, and UI prefabs.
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
