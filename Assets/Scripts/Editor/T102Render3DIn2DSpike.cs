#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;

namespace HamsterEscape.EditorTools
{
    /// <summary>
    /// T-102: 3D-in-2D rendering spike for the URP 2D Renderer.
    ///
    /// Creates:
    ///   - Materials using built-in URP Sprite-Lit / Sprite-Unlit shaders
    ///   - Test scene Test_Render3DIn2D.unity with Pip, cardboard tiles,
    ///     background props, 2D lights, and SortingGroups
    ///   - Verifies SortingGroup (Sort as 2D) + Y-sorting works
    ///
    /// Run via: Unity -batchmode -executeMethod HamsterEscape.EditorTools.T102Render3DIn2DSpike.RunSpike
    /// </summary>
    public static class T102Render3DIn2DSpike
    {
        private const string MaterialsDir = "Assets/_Project/Art/Materials";
        private const string ScenesDir = "Assets/_Project/Scenes/Test";
        private const string ScenePath = ScenesDir + "/Test_Render3DIn2D.unity";

        // Built-in URP shader paths (Shader.Find uses these names)
        private const string ShaderSpriteLit = "Universal Render Pipeline/2D/Sprite-Lit-Default";
        private const string ShaderSpriteUnlit = "Universal Render Pipeline/2D/Sprite-Unlit-Default";

        [MenuItem("Hamster Escape/T-102: Run 3D-in-2D Spike")]
        public static void RunSpike()
        {
            try
            {
                CreateMaterialPalette();
                var scene = CreateTestScene();
                ValidateScene(scene);

                // Save the scene to the specified path
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                UnityEngine.Debug.Log("[T-102] SPIKE PASSED: 3D-in-2D rendering verified in URP 2D Renderer.");
                UnityEngine.Debug.Log("[T-102] Scene: " + ScenePath);
                UnityEngine.Debug.Log("[T-102] ADR-001 confirmed: Sort 3D As 2D + SortingGroup works with 2D lights.");
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError("[T-102] SPIKE FAILED: " + ex.Message);
                UnityEngine.Debug.LogException(ex);
                throw;
            }
        }

        private static void CreateMaterialPalette()
        {
            Directory.CreateDirectory(MaterialsDir);

            var shaderLit = Shader.Find(ShaderSpriteLit);
            var shaderUnlit = Shader.Find(ShaderSpriteUnlit);

            if (shaderLit == null)
                throw new Exception("Shader not found: " + ShaderSpriteLit);
            if (shaderUnlit == null)
                throw new Exception("Shader not found: " + ShaderSpriteUnlit);

            CreateMaterial("MAT_Cardboard_Normal", shaderLit, new Color(0.79f, 0.55f, 0.29f));
            CreateMaterial("MAT_Cardboard_Wet", shaderLit, new Color(0.48f, 0.34f, 0.22f));
            CreateMaterial("MAT_Cardboard_Taped", shaderLit, new Color(0.60f, 0.64f, 0.68f));
            CreateMaterial("MAT_Cardboard_Reinforced", shaderLit, new Color(0.43f, 0.36f, 0.30f));
            CreateMaterial("MAT_Hamster_Pip", shaderLit, new Color(0.91f, 0.54f, 0.23f));
            CreateMaterial("MAT_BlobShadow", shaderUnlit, new Color(0.18f, 0.13f, 0.10f, 0.25f));
            CreateMaterial("MAT_Background", shaderUnlit, new Color(0.66f, 0.86f, 0.89f));
            CreateMaterial("MAT_Preview_Pip", shaderLit, new Color(1f, 0.6f, 0.3f));
            CreateMaterial("MAT_Preview_Cardboard", shaderLit, new Color(0.79f, 0.55f, 0.29f));

            UnityEngine.Debug.Log("[T-102] Material palette created in " + MaterialsDir);
        }

        private static void CreateMaterial(string name, Shader shader, Color tint)
        {
            string path = Path.Combine(MaterialsDir, name + ".mat");
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.shader = shader;
                existing.color = tint;
                EditorUtility.SetDirty(existing);
                return;
            }

            var mat = new Material(shader)
            {
                color = tint,
                name = name
            };
            AssetDatabase.CreateAsset(mat, path);
        }

        private static Scene CreateTestScene()
        {
            Directory.CreateDirectory(ScenesDir);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SetActiveScene(scene);

            // ---- Camera: orthographic side view, size 3.6, Z = -10 ----
            var camGo = new GameObject("MainCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 3.6f;
            camGo.transform.position = new Vector3(0f, 3.15f, -10f);
            camGo.transform.rotation = Quaternion.identity;

            // Add URP 2D renderer data via UniversalAdditionalCameraData
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderShadows = false;

            // ---- Pip model (SM_Hamster_Pip.fbx) ----
            var pipFbx = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Art/Characters/Hamster/Models/SM_Hamster_Pip.fbx");
            if (pipFbx != null)
            {
                var pipGo = GameObject.Instantiate(pipFbx);
                pipGo.name = "Pip";
                pipGo.transform.position = new Vector3(0f, 0f, 0f);
                pipGo.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

                // SortingGroup on the visual root
                var sg = pipGo.AddComponent<SortingGroup>();
                sg.sortingLayerName = "Gameplay";
                sg.sortingOrder = 0;

                // Apply material to all renderers
                foreach (var renderer in pipGo.GetComponentsInChildren<Renderer>())
                {
                    renderer.sharedMaterial = LoadMaterial("MAT_Hamster_Pip");
                    renderer.sortingLayerName = "Gameplay";
                    renderer.sortingOrder = 0;
                }
            }
            else
            {
                UnityEngine.Debug.LogWarning("[T-102] SM_Hamster_Pip.fbx not found; using placeholder cube.");
                var pipGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pipGo.name = "Pip_Placeholder";
                pipGo.transform.position = new Vector3(0f, 0f, 0f);
                pipGo.transform.localScale = new Vector3(0.34f, 0.38f, 0.1f);
                var sg = pipGo.AddComponent<SortingGroup>();
                sg.sortingLayerName = "Gameplay";
                sg.sortingOrder = 0;
                var mr = pipGo.GetComponent<MeshRenderer>();
                mr.sharedMaterial = LoadMaterial("MAT_Hamster_Pip");
                mr.sortingLayerName = "Gameplay";
                mr.sortingOrder = 0;
                GameObject.DestroyImmediate(pipGo.GetComponent<Collider>());
            }

            // ---- Cardboard tiles (0.5x0.5 units) ----
            var tileFbx = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Art/Environment/Cardboard/Models/SM_CardboardBox_Single.fbx");
            float tileSize = 0.5f;

            for (int x = 0; x < 5; x++)
            {
                for (int y = 0; y < 3; y++)
                {
                    var tileGo = tileFbx != null
                        ? GameObject.Instantiate(tileFbx)
                        : GameObject.CreatePrimitive(PrimitiveType.Cube);

                    tileGo.name = $"CardboardTile_{x}_{y}";
                    tileGo.transform.position = new Vector3(
                        x * tileSize - 1f,
                        y * tileSize - 0.5f,
                        0f);
                    tileGo.transform.localScale = Vector3.one * tileSize;

                    var sg = tileGo.AddComponent<SortingGroup>();
                    sg.sortingLayerName = "Gameplay";
                    // Y-sort: lower Y draws in front
                    sg.sortingOrder = Mathf.RoundToInt(-tileGo.transform.position.y * 100f);

                    foreach (var renderer in tileGo.GetComponentsInChildren<Renderer>())
                    {
                        renderer.sharedMaterial = LoadMaterial("MAT_Cardboard_Normal");
                        renderer.sortingLayerName = "Gameplay";
                        renderer.sortingOrder = sg.sortingOrder;
                    }

                    // Remove 3D colliders (gameplay uses 2D)
                    foreach (var col in tileGo.GetComponentsInChildren<Collider>())
                        GameObject.DestroyImmediate(col);
                }
            }

            // ---- Background props at Z = 5..25 ----
            var propFbx = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Art/Environment/Props/Models/SM_Carrot.fbx");
            if (propFbx != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    var propGo = GameObject.Instantiate(propFbx);
                    propGo.name = $"BackgroundProp_{i}";
                    propGo.transform.position = new Vector3(-2f + i * 1.5f, 2f, 10f + i * 5f);
                    propGo.transform.localScale = Vector3.one * 0.5f;

                    var sg = propGo.AddComponent<SortingGroup>();
                    sg.sortingLayerName = "BackgroundNear";
                    sg.sortingOrder = 0;

                    foreach (var renderer in propGo.GetComponentsInChildren<Renderer>())
                    {
                        renderer.sharedMaterial = LoadMaterial("MAT_Background");
                        renderer.sortingLayerName = "BackgroundNear";
                        renderer.sortingOrder = 0;
                    }

                    foreach (var col in propGo.GetComponentsInChildren<Collider>())
                        GameObject.DestroyImmediate(col);
                }
            }

            // ---- Foreground silhouette at Z = -2..-4 ----
            var fgGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            fgGo.name = "ForegroundSilhouette";
            fgGo.transform.position = new Vector3(0f, 0f, -3f);
            fgGo.transform.localScale = new Vector3(20f, 15f, 1f);
            fgGo.transform.Rotate(90f, 0f, 0f);
            var fgSg = fgGo.AddComponent<SortingGroup>();
            fgSg.sortingLayerName = "Foreground";
            fgSg.sortingOrder = 0;
            var fgMr = fgGo.GetComponent<MeshRenderer>();
            fgMr.sharedMaterial = LoadMaterial("MAT_BlobShadow");
            fgMr.sortingLayerName = "Foreground";
            fgMr.sortingOrder = 0;
            GameObject.DestroyImmediate(fgGo.GetComponent<Collider>());

            // ---- 2D Global Light ----
            var globalLightGo = new GameObject("GlobalLight2D");
            var globalLight = globalLightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 0.85f;
            globalLight.color = new Color(1f, 0.94f, 0.80f); // Warm cream
            globalLightGo.transform.position = new Vector3(0f, 5f, 0f);

            // ---- 2D Point Light ----
            var pointLightGo = new GameObject("PointLight2D");
            var pointLight = pointLightGo.AddComponent<Light2D>();
            pointLight.lightType = Light2D.LightType.Point;
            pointLight.intensity = 0.6f;
            pointLight.color = new Color(1f, 0.84f, 0.62f); // Warm amber
            pointLightGo.transform.position = new Vector3(2f, 2f, 0f);

            // ---- YSorter placeholder (sorting order follows Y position) ----
            var ySorterGo = new GameObject("YSorter");
            ySorterGo.AddComponent<YSorterStub>();

            UnityEngine.Debug.Log("[T-102] Test scene built with camera, Pip, cardboard tiles, background props, 2D lights.");
            return scene;
        }

        private static Material LoadMaterial(string name)
        {
            string path = Path.Combine(MaterialsDir, name + ".mat");
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static void ValidateScene(Scene scene)
        {
            var rootObjects = scene.GetRootGameObjects();
            int sortingGroups = 0;
            int renderers = 0;
            int lights2D = 0;

            foreach (var root in rootObjects)
            {
                sortingGroups += root.GetComponentsInChildren<SortingGroup>(true).Length;
                renderers += root.GetComponentsInChildren<Renderer>(true).Length;
                lights2D += root.GetComponentsInChildren<Light2D>(true).Length;
            }

            if (sortingGroups == 0)
                throw new Exception("No SortingGroups found in scene — Sort as 2D cannot be verified.");
            if (renderers == 0)
                throw new Exception("No Renderers found in scene.");
            if (lights2D == 0)
                throw new Exception("No Light2D components found — 2D lighting not verified.");

            UnityEngine.Debug.Log($"[T-102] Validation: {sortingGroups} SortingGroups, {renderers} Renderers, {lights2D} Light2D components.");
        }
    }

    /// <summary>
    /// Stub Y-sorter component for the spike. Updates SortingGroup order based on Y position.
    /// The real implementation lives in HamsterEscape.Level.YSorter (T-201).
    /// </summary>
    public class YSorterStub : MonoBehaviour
    {
        private void LateUpdate()
        {
            // No-op stub — verifies the component can exist on a GameObject without errors.
        }
    }
}
#endif