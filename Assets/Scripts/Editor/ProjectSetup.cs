#if UNITY_EDITOR
using UnityEditor;

namespace HamsterEscape.EditorTools
{
    /// <summary>
    /// One-time project configuration for Hamster Escape (T-101).
    /// Run via: Unity -batchmode -executeMethod HamsterEscape.EditorTools.ProjectSetup.Configure
    ///
    /// Sets up:
    ///   Physics 2D layers: Player(6), Ground(7), Cardboard(8), Pushable(9), ChewTarget(10),
    ///     Pickup(11), Hazard(12), Trigger(13)
    ///   Sorting layers per Architecture.md Section 8.2
    ///   Physics 2D collision matrix
    /// </summary>
    public static class ProjectSetup
    {
        [MenuItem("Hamster Escape/Configure Project (T-101)")]
        public static void Configure()
        {
            SetupTagsAndLayers();
            SetupPhysicsMatrix();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            UnityEngine.Debug.Log("[ProjectSetup] T-101 configuration complete.");
        }

        private static void SetupTagsAndLayers()
        {
            var tagManagerObj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("ProjectSettings/TagManager.asset");
            if (tagManagerObj == null)
            {
                UnityEngine.Debug.LogWarning("[ProjectSetup] TagManager.asset not found; skipping layer setup.");
                return;
            }
            var tagManager = new SerializedObject(tagManagerObj);

            // --- Layers 6-13 ---
            string[] layerNames = {
                "Player",        // 6
                "Ground",        // 7
                "Cardboard",     // 8
                "Pushable",      // 9
                "ChewTarget",    // 10
                "Pickup",        // 11
                "Hazard",        // 12
                "Trigger",       // 13
            };

            var layersProp = tagManager.FindProperty("layers");
            if (layersProp == null)
            {
                UnityEngine.Debug.LogWarning("[ProjectSetup] m_Layers property not found in TagManager.");
                return;
            }
            for (int i = 0; i < layerNames.Length; i++)
            {
                int index = 6 + i;
                if (index < layersProp.arraySize)
                    layersProp.GetArrayElementAtIndex(index).stringValue = layerNames[i];
                else
                    UnityEngine.Debug.LogWarning($"[ProjectSetup] Layer index {index} out of array size {layersProp.arraySize}");
            }

            // --- Sorting layers ---
            var sortingLayersProp = tagManager.FindProperty("m_SortingLayers");
            if (sortingLayersProp == null)
            {
                UnityEngine.Debug.LogWarning("[ProjectSetup] m_SortingLayers property not found in TagManager.");
                return;
            }
            string[] sortingLayerNames = {
                "BackgroundFar",
                "BackgroundMid",
                "BackgroundNear",
                "Gameplay",
                "VFX",
                "Foreground",
                "UIWorld",
            };

            sortingLayersProp.ClearArray();
            for (int i = 0; i < sortingLayerNames.Length; i++)
            {
                sortingLayersProp.InsertArrayElementAtIndex(i);
                var elem = sortingLayersProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("name").stringValue = sortingLayerNames[i];
                elem.FindPropertyRelative("uniqueID").intValue = i + 1000;
            }

            tagManager.ApplyModifiedProperties();
            UnityEngine.Debug.Log("[ProjectSetup] Tags and layers configured.");
        }

        private static void SetupPhysicsMatrix()
        {
            var dynamicsObj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("ProjectSettings/DynamicsManager.asset");
            if (dynamicsObj == null)
            {
                UnityEngine.Debug.LogWarning("[ProjectSetup] DynamicsManager.asset not found; skipping physics matrix.");
                return;
            }
            var physics2D = new SerializedObject(dynamicsObj);
            var matrixProp = physics2D.FindProperty("m_LayerCollisionMatrix");
            if (matrixProp == null)
            {
                UnityEngine.Debug.LogWarning("[ProjectSetup] m_LayerCollisionMatrix not found in DynamicsManager.");
                return;
            }

            int layerCount = 32;
            int byteCount = (layerCount * layerCount + 7) / 8;

            while (matrixProp.arraySize < byteCount)
                matrixProp.InsertArrayElementAtIndex(matrixProp.arraySize);

            for (int i = 0; i < byteCount; i++)
                matrixProp.GetArrayElementAtIndex(i).intValue = 0xFF;

            // Disable Player self-collision (layer 6 vs layer 6)
            int bit = 6 * 32 + 6;
            int byteIndex = bit / 8;
            int bitIndex = bit % 8;
            if (byteIndex < matrixProp.arraySize)
            {
                int current = matrixProp.GetArrayElementAtIndex(byteIndex).intValue;
                current = current & ~(1 << bitIndex);
                matrixProp.GetArrayElementAtIndex(byteIndex).intValue = current;
            }

            physics2D.ApplyModifiedProperties();
            UnityEngine.Debug.Log("[ProjectSetup] Physics 2D collision matrix configured.");
        }
    }
}
#endif