using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HamsterEscape.Editor
{
    /// <summary>
    /// Upgrades UniversalRP.asset to use a proper 3D UniversalRendererData so real 3D lights,
    /// shadows, exponential fog, and URP/Lit PBR materials render cleanly on PC and Android.
    /// </summary>
    public static class SqueakOutRendererSetup
    {
        private const string UrpAssetPath = "Assets/Settings/UniversalRP.asset";
        private const string Renderer3DPath = "Assets/Settings/SqueakOut_Renderer3D.asset";

        [MenuItem("Hamster Escape/Setup 3D URP Renderer & Lighting")]
        public static UniversalRendererData Ensure3DRenderer()
        {
            UniversalRendererData renderer3D = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Renderer3DPath);
            if (renderer3D == null)
            {
                renderer3D = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer3D.name = "SqueakOut_Renderer3D";
                AssetDatabase.CreateAsset(renderer3D, Renderer3DPath);
                AssetDatabase.SaveAssets();
            }

            UniversalRenderPipelineAsset urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urp != null)
            {
                var so = new SerializedObject(urp);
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

                    SerializedProperty defaultIdx = so.FindProperty("m_DefaultRendererIndex");
                    if (defaultIdx != null) defaultIdx.intValue = foundIndex;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(urp);
                }

                // Make sure real-time shadows are crisp and supported on PC & Android.
                var qSo = new SerializedObject(urp);
                SerializedProperty mainShadow = qSo.FindProperty("m_MainLightShadowsSupported");
                if (mainShadow != null) mainShadow.boolValue = true;
                SerializedProperty shadowDist = qSo.FindProperty("m_ShadowDistance");
                if (shadowDist != null) shadowDist.floatValue = 45f;
                qSo.ApplyModifiedPropertiesWithoutUndo();
            }

            GraphicsSettings.defaultRenderPipeline = urp;
            QualitySettings.renderPipeline = urp;
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SqueakOutRendererSetup] Enabled 3D UniversalRendererData on UniversalRP.asset!");
            return renderer3D;
        }
    }
}
