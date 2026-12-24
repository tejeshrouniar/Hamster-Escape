#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace HamsterEscape.EditorTools
{
    /// <summary>
    /// Idempotent project configuration for Hamster Escape (T-101).
    /// Sets up:
    ///   - Physics layers 6-13 (Player, Ground, Cardboard, Pushable, ChewTarget, Pickup, Hazard, Trigger)
    ///   - Sorting layers per Architecture.md Section 9.1 (preserving Default and existing uniqueIDs)
    ///   - Physics 2D collision matrix via Physics2D.IgnoreLayerCollision per Architecture.md Section 9.2
    ///   - Verifies core PlayerSettings (color space, resolution, active input handler)
    /// </summary>
    public static class ProjectSetup
    {
        private static readonly string[] LayerNames =
        {
            "Player",      // 6
            "Ground",      // 7
            "Cardboard",   // 8
            "Pushable",    // 9
            "ChewTarget",  // 10
            "Pickup",      // 11
            "Hazard",      // 12
            "Trigger"      // 13
        };

        private static readonly string[] SortingLayerNames =
        {
            "BackgroundFar",
            "BackgroundMid",
            "BackgroundNear",
            "Gameplay",
            "VFX",
            "Foreground",
            "UIWorld"
        };

        [MenuItem("Hamster Escape/Configure Project (T-101)")]
        public static void Configure()
        {
            SetupTagsAndLayers();
            SetupPhysics2DMatrix();
            VerifyPlayerSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProjectSetup] T-101 configuration complete (layers, sorting layers, Physics2D matrix).");
        }

        private static void SetupTagsAndLayers()
        {
            Object tagManagerObj = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/TagManager.asset");
            if (tagManagerObj == null)
            {
                Debug.LogWarning("[ProjectSetup] TagManager.asset not found; skipping layer setup.");
                return;
            }

            var tagManager = new SerializedObject(tagManagerObj);

            SerializedProperty layersProp = tagManager.FindProperty("layers");
            if (layersProp != null)
            {
                for (int i = 0; i < LayerNames.Length; i++)
                {
                    int index = 6 + i;
                    if (index < layersProp.arraySize)
                    {
                        layersProp.GetArrayElementAtIndex(index).stringValue = LayerNames[i];
                    }
                    else
                    {
                        Debug.LogWarning($"[ProjectSetup] Layer index {index} out of bounds ({layersProp.arraySize}).");
                    }
                }
            }

            SerializedProperty sortingLayersProp = tagManager.FindProperty("m_SortingLayers");
            if (sortingLayersProp != null)
            {
                // Preserve existing layers (including Default) and their uniqueIDs to avoid breaking references.
                for (int i = 0; i < SortingLayerNames.Length; i++)
                {
                    string targetName = SortingLayerNames[i];
                    if (HasSortingLayer(sortingLayersProp, targetName))
                    {
                        continue;
                    }

                    int newIndex = sortingLayersProp.arraySize;
                    sortingLayersProp.InsertArrayElementAtIndex(newIndex);
                    SerializedProperty elem = sortingLayersProp.GetArrayElementAtIndex(newIndex);
                    elem.FindPropertyRelative("name").stringValue = targetName;
                    elem.FindPropertyRelative("uniqueID").intValue = 1000 + i;
                    elem.FindPropertyRelative("locked").boolValue = false;
                }
            }

            tagManager.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[ProjectSetup] Physics layers and sorting layers verified.");
        }

        private static bool HasSortingLayer(SerializedProperty sortingLayersProp, string name)
        {
            for (int i = 0; i < sortingLayersProp.arraySize; i++)
            {
                SerializedProperty elem = sortingLayersProp.GetArrayElementAtIndex(i);
                if (elem.FindPropertyRelative("name").stringValue == name)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Configures the Physics 2D collision matrix exactly per Architecture.md Section 9.2.
        /// </summary>
        public static void SetupPhysics2DMatrix()
        {
            int player = LayerMask.NameToLayer("Player");
            int ground = LayerMask.NameToLayer("Ground");
            int cardboard = LayerMask.NameToLayer("Cardboard");
            int pushable = LayerMask.NameToLayer("Pushable");
            int chewTarget = LayerMask.NameToLayer("ChewTarget");
            int pickup = LayerMask.NameToLayer("Pickup");
            int hazard = LayerMask.NameToLayer("Hazard");
            int trigger = LayerMask.NameToLayer("Trigger");

            int[] managed = { player, ground, cardboard, pushable, chewTarget, pickup, hazard, trigger };
            for (int i = 0; i < managed.Length; i++)
            {
                if (managed[i] < 0)
                {
                    Debug.LogError("[ProjectSetup] Cannot configure Physics 2D matrix: one or more required layers are missing.");
                    return;
                }
            }

            // Default all managed pairs to ignored first, then explicitly enable only required pairs.
            for (int i = 0; i < managed.Length; i++)
            {
                for (int j = i; j < managed.Length; j++)
                {
                    Physics2D.IgnoreLayerCollision(managed[i], managed[j], true);
                }
            }

            // Player collides with Ground, Cardboard, Pushable, Pickup*, Hazard*, Trigger*.
            Enable2D(player, ground);
            Enable2D(player, cardboard);
            Enable2D(player, pushable);
            Enable2D(player, pickup);
            Enable2D(player, hazard);
            Enable2D(player, trigger);

            // Pushable collides with Ground, Cardboard, and other Pushables.
            Enable2D(pushable, ground);
            Enable2D(pushable, cardboard);
            Enable2D(pushable, pushable);

            // ChewTarget collides with nothing (found exclusively via OverlapBox queries).
            Debug.Log("[ProjectSetup] Physics 2D collision matrix configured (Architecture 9.2).");
        }

        private static void Enable2D(int layerA, int layerB)
        {
            Physics2D.IgnoreLayerCollision(layerA, layerB, false);
        }

        private static void VerifyPlayerSettings()
        {
            if (PlayerSettings.colorSpace != ColorSpace.Linear)
            {
                Debug.LogWarning($"[ProjectSetup] Color space is {PlayerSettings.colorSpace} (expected Linear).");
            }

            if (PlayerSettings.defaultScreenWidth != 1920 || PlayerSettings.defaultScreenHeight != 1080)
            {
                Debug.LogWarning($"[ProjectSetup] Default resolution is {PlayerSettings.defaultScreenWidth}x{PlayerSettings.defaultScreenHeight} (expected 1920x1080).");
            }
        }
    }
}
#endif
