using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HamsterEscape.Editor
{
    /// <summary>
    /// Creates and binds an Android 60 FPS tuned UniversalRenderPipelineAsset
    /// (Assets/Settings/Android_URP.asset) to QualitySettings levels 0, 1, and 2
    /// (Very Low, Low, Medium — Android default) while leaving desktop
    /// UniversalRP.asset and levels 3, 4, and 5 untouched.
    /// </summary>
    public static class AndroidUrpSetup
    {
        public const string AndroidUrpPath = "Assets/Settings/Android_URP.asset";
        private const string DesktopUrpPath = "Assets/Settings/UniversalRP.asset";
        private const string Renderer3DPath = "Assets/Settings/SqueakOut_Renderer3D.asset";
        private const string QualitySettingsPath = "ProjectSettings/QualitySettings.asset";

        [MenuItem("Hamster Escape/Setup Android URP Asset")]
        public static void EnsureAndroidUrpMenu()
        {
            EnsureAndroidUrp();
        }

        public static UniversalRenderPipelineAsset EnsureAndroidUrp()
        {
            UniversalRendererData renderer3D = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Renderer3DPath);
            if (renderer3D == null)
            {
                renderer3D = SqueakOutRendererSetup.Ensure3DRenderer();
            }

            if (renderer3D == null)
            {
                Debug.LogError($"[AndroidUrpSetup] Missing 3D renderer data at '{Renderer3DPath}'.");
                return null;
            }

            UniversalRenderPipelineAsset androidUrp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AndroidUrpPath);
            if (androidUrp == null)
            {
                androidUrp = UniversalRenderPipelineAsset.Create(renderer3D);
                androidUrp.name = "Android_URP";
                EnsureSettingsFolder();
                AssetDatabase.CreateAsset(androidUrp, AndroidUrpPath);
            }

            ConfigureAndroidUrpProperties(androidUrp, renderer3D);
            EditorUtility.SetDirty(androidUrp);

            UniversalRenderPipelineAsset desktopUrp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(DesktopUrpPath);
            BindQualityLevels(androidUrp, desktopUrp);

            AssetDatabase.SaveAssets();
            Debug.Log($"[AndroidUrpSetup] Configured '{AndroidUrpPath}' and bound Quality levels 0-2 (Android 60 FPS).");
            return androidUrp;
        }

        private static void ConfigureAndroidUrpProperties(UniversalRenderPipelineAsset urp, UniversalRendererData renderer3D)
        {
            var so = new SerializedObject(urp);

            // Ensure SqueakOut_Renderer3D is registered and selected as the default renderer.
            SerializedProperty listProp = so.FindProperty("m_RendererDataList");
            if (listProp != null)
            {
                int foundIndex = -1;
                for (int i = 0; i < listProp.arraySize; i++)
                {
                    if (listProp.GetArrayElementAtIndex(i).objectReferenceValue == renderer3D)
                    {
                        foundIndex = i;
                        break;
                    }
                }

                if (foundIndex < 0)
                {
                    foundIndex = listProp.arraySize;
                    listProp.InsertArrayElementAtIndex(foundIndex);
                    listProp.GetArrayElementAtIndex(foundIndex).objectReferenceValue = renderer3D;
                }

                SetInt(so, "m_DefaultRendererIndex", foundIndex);
            }

            // Android & WebGL (itch.io) 60 FPS tuning (verified against URP 17.7 serialized field names).
            SetFloat(so, "m_RenderScale", 0.8f);
            SetBool(so, "m_SupportsHDR", false);
            SetInt(so, "m_MSAA", 1);

            SetBool(so, "m_MainLightShadowsSupported", true);
            SetInt(so, "m_MainLightShadowmapResolution", 1024);
            SetFloat(so, "m_ShadowDistance", 24f);
            SetInt(so, "m_ShadowCascadeCount", 1);
            SetBool(so, "m_SoftShadowsSupported", false);

            SetInt(so, "m_AdditionalLightsRenderingMode", (int)LightRenderingMode.PerVertex);
            SetInt(so, "m_AdditionalLightsPerObjectLimit", 4);
            SetBool(so, "m_AdditionalLightShadowsSupported", false);

            SetBool(so, "m_RequireDepthTexture", false);
            SetBool(so, "m_RequireOpaqueTexture", false);
            SetBool(so, "m_UseSRPBatcher", true);

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindQualityLevels(UniversalRenderPipelineAsset androidUrp, UniversalRenderPipelineAsset desktopUrp)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(QualitySettingsPath);
            if (assets == null || assets.Length == 0 || assets[0] == null)
            {
                Debug.LogWarning($"[AndroidUrpSetup] Could not load '{QualitySettingsPath}' to bind quality levels.");
                return;
            }

            var qsSo = new SerializedObject(assets[0]);
            SerializedProperty levelsProp = qsSo.FindProperty("m_QualitySettings");
            if (levelsProp == null || !levelsProp.isArray)
            {
                Debug.LogWarning("[AndroidUrpSetup] 'm_QualitySettings' array not found on QualitySettings asset.");
                return;
            }

            bool changed = false;
            for (int i = 0; i < levelsProp.arraySize; i++)
            {
                SerializedProperty levelProp = levelsProp.GetArrayElementAtIndex(i);
                SerializedProperty rpProp = levelProp.FindPropertyRelative("customRenderPipeline");
                if (rpProp == null) continue;

                // Levels 0, 1, 2 (Very Low, Low, Medium — Android default is 2) -> Android_URP.asset
                // Levels 3, 4, 5 (High, Very High, Ultra) -> keep UniversalRP.asset untouched
                if (i <= 2)
                {
                    if (rpProp.objectReferenceValue != androidUrp)
                    {
                        rpProp.objectReferenceValue = androidUrp;
                        changed = true;
                    }
                }
                else if (desktopUrp != null && rpProp.objectReferenceValue == null)
                {
                    rpProp.objectReferenceValue = desktopUrp;
                    changed = true;
                }
            }

            if (changed)
            {
                qsSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(assets[0]);
            }
        }

        private static void EnsureSettingsFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Settings"))
            {
                AssetDatabase.CreateFolder("Assets", "Settings");
            }
        }

        private static void SetFloat(SerializedObject so, string name, float value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null && p.propertyType == SerializedPropertyType.Float)
            {
                p.floatValue = value;
            }
        }

        private static void SetInt(SerializedObject so, string name, int value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null && (p.propertyType == SerializedPropertyType.Integer || p.propertyType == SerializedPropertyType.Enum))
            {
                p.intValue = value;
            }
        }

        private static void SetBool(SerializedObject so, string name, bool value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p != null && p.propertyType == SerializedPropertyType.Boolean)
            {
                p.boolValue = value;
            }
        }
    }
}
