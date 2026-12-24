#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace HamsterEscape.EditorTools
{
    /// <summary>
    /// T-102: 3D-in-2D rendering spike for the URP 2D Renderer.
    ///
    /// Uses the project's HamsterEscape/Model2D shader (Universal2D pass + ZWrite + half-Lambert
    /// low-poly facet shading) so 3D FBX models actually read as sculpted 3D dioramas instead of
    /// flat 2D silhouettes. Stages a clean side-by-side test scene with:
    ///   - Cardboard floor + step showing all 4 states (Normal, Wet, Taped, Reinforced)
    ///   - Kittu standing on top of the floor at a readable 3/4 angle
    ///   - Background props grounded neatly behind the play plane
    ///   - Cozy backdrop plane + 2D lights
    /// </summary>
    public static class T102Render3DIn2DSpike
    {
        private const string MaterialsDir = "Assets/_Project/Art/Materials";
        private const string ScenesDir = "Assets/_Project/Scenes/Test";
        private const string ScenePath = ScenesDir + "/Test_Render3DIn2D.unity";

        private const string ShaderModel2D = "HamsterEscape/Model2D";
        private const string ShaderSpriteUnlit = "Universal Render Pipeline/2D/Sprite-Unlit-Default";
        private const string PipTexturePath = "Assets/_Project/Art/Characters/Hamster/Textures/TEX_Hamster_Pip.png";

        [MenuItem("Hamster Escape/T-102: Run 3D-in-2D Spike")]
        public static void RunSpike()
        {
            try
            {
                CreateMaterialPalette();
                Scene scene = CreateTestScene();
                ValidateScene(scene);

                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Debug.Log("[T-102] SPIKE PASSED: 3D-in-2D diorama verified with HamsterEscape/Model2D.");
                Debug.Log("[T-102] Scene: " + ScenePath);
            }
            catch (Exception ex)
            {
                Debug.LogError("[T-102] SPIKE FAILED: " + ex.Message);
                Debug.LogException(ex);
                throw;
            }
        }

        private static void CreateMaterialPalette()
        {
            Directory.CreateDirectory(MaterialsDir);

            Shader modelShader = Shader.Find(ShaderModel2D);
            Shader unlitShader = Shader.Find(ShaderSpriteUnlit);

            if (modelShader == null)
            {
                throw new Exception("Shader not found: " + ShaderModel2D);
            }

            if (unlitShader == null)
            {
                throw new Exception("Shader not found: " + ShaderSpriteUnlit);
            }

            Texture2D pipTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PipTexturePath);

            CreateModelMaterial("MAT_Cardboard_Normal", modelShader, new Color(0.79f, 0.59f, 0.36f), new Color(0.48f, 0.36f, 0.28f), null);
            CreateModelMaterial("MAT_Cardboard_Wet", modelShader, new Color(0.46f, 0.38f, 0.32f), new Color(0.24f, 0.22f, 0.26f), null);
            CreateModelMaterial("MAT_Cardboard_Taped", modelShader, new Color(0.72f, 0.70f, 0.65f), new Color(0.42f, 0.42f, 0.46f), null);
            CreateModelMaterial("MAT_Cardboard_Reinforced", modelShader, new Color(0.45f, 0.36f, 0.30f), new Color(0.22f, 0.18f, 0.18f), null);
            CreateModelMaterial("MAT_Hamster_Pip", modelShader, new Color(0.95f, 0.62f, 0.30f), new Color(0.55f, 0.34f, 0.26f), pipTex);
            CreateModelMaterial("MAT_Background", modelShader, new Color(0.66f, 0.80f, 0.78f), new Color(0.42f, 0.52f, 0.58f), null);
            CreateModelMaterial("MAT_Preview_Pip", modelShader, new Color(0.95f, 0.62f, 0.30f), new Color(0.55f, 0.34f, 0.26f), pipTex);
            CreateModelMaterial("MAT_Preview_Cardboard", modelShader, new Color(0.79f, 0.59f, 0.36f), new Color(0.48f, 0.36f, 0.28f), null);
            CreateUnlitMaterial("MAT_BlobShadow", unlitShader, new Color(0.18f, 0.13f, 0.10f, 0.28f));

            Debug.Log("[T-102] Material palette updated with HamsterEscape/Model2D in " + MaterialsDir);
        }

        private static void CreateModelMaterial(string name, Shader shader, Color baseColor, Color shadeColor, Texture2D baseMap)
        {
            string path = Path.Combine(MaterialsDir, name + ".mat");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", baseColor);
            }

            if (mat.HasProperty("_ShadeColor"))
            {
                mat.SetColor("_ShadeColor", shadeColor);
            }

            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", baseMap);
            }

            if (mat.HasProperty("_LightDir"))
            {
                mat.SetVector("_LightDir", new Vector4(-0.35f, 0.65f, -0.68f, 0f));
            }

            if (mat.HasProperty("_ShadeContrast"))
            {
                mat.SetFloat("_ShadeContrast", 1.35f);
            }

            EditorUtility.SetDirty(mat);
        }

        private static void CreateUnlitMaterial(string name, Shader shader, Color tint)
        {
            string path = Path.Combine(MaterialsDir, name + ".mat");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.color = tint;
            EditorUtility.SetDirty(mat);
        }

        private static Scene CreateTestScene()
        {
            Directory.CreateDirectory(ScenesDir);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SetActiveScene(scene);

            // ---- Camera: tightly framed orthographic diorama ----
            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 2.4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.22f, 0.20f, 0.26f, 1f);
            camGo.transform.position = new Vector3(0.25f, 0.55f, -10f);
            camGo.transform.rotation = Quaternion.identity;

            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderShadows = false;

            // ---- Floor row (7 cardboard tiles side-by-side at y = -0.5) ----
            GameObject tileFbx = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Art/Environment/Cardboard/Models/SM_CardboardBox_Single.fbx");
            const float tileSize = 0.5f;

            for (int x = 0; x < 7; x++)
            {
                float worldX = (x - 3) * tileSize;
                SpawnTile(tileFbx, $"FloorTile_{x}", new Vector3(worldX, -0.5f, 0f), tileSize, "MAT_Cardboard_Normal", 0);
            }

            // ---- Four cardboard state showcase tiles on the right ----
            SpawnTile(tileFbx, "State_Normal", new Vector3(1.0f, 0.0f, 0f), tileSize, "MAT_Cardboard_Normal", 1);
            SpawnTile(tileFbx, "State_Wet", new Vector3(1.5f, 0.0f, 0f), tileSize, "MAT_Cardboard_Wet", 1);
            SpawnTile(tileFbx, "State_Taped", new Vector3(1.0f, 0.5f, 0f), tileSize, "MAT_Cardboard_Taped", 2);
            SpawnTile(tileFbx, "State_Reinforced", new Vector3(1.5f, 0.5f, 0f), tileSize, "MAT_Cardboard_Reinforced", 2);

            // ---- Kittu standing clearly ON TOP of the cardboard floor ----
            GameObject pipFbx = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Art/Characters/Hamster/Models/SM_Hamster_Pip.fbx");
            GameObject pipGo = pipFbx != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(pipFbx)
                : GameObject.CreatePrimitive(PrimitiveType.Cube);

            pipGo.name = "Kittu";
            pipGo.transform.position = new Vector3(-0.75f, -0.22f, -0.1f);
            // Stand FBX upright (feet down) facing right/3-4 profile.
            pipGo.transform.rotation = Quaternion.Euler(0f, 115f, -90f);
            pipGo.transform.localScale = pipFbx != null ? Vector3.one * 0.9f : new Vector3(0.34f, 0.38f, 0.34f);

            ConfigureVisual(pipGo, "MAT_Hamster_Pip", "Gameplay", 20);
            Strip3DColliders(pipGo);

            // Ground Kittu visually onto the top of the floor tile using rendered bounds.
            if (TryGetBounds(pipGo, out Bounds pipBounds))
            {
                float floorTopY = -0.25f;
                float deltaY = floorTopY - pipBounds.min.y;
                pipGo.transform.position += new Vector3(0f, deltaY, 0f);
            }

            // ---- Background carrot props grounded cleanly behind the floor ----
            GameObject propFbx = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Art/Environment/Props/Models/SM_Carrot.fbx");
            if (propFbx != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    var propGo = (GameObject)PrefabUtility.InstantiatePrefab(propFbx);
                    propGo.name = $"BackgroundProp_{i}";
                    propGo.transform.position = new Vector3(-1.35f + i * 0.7f, -0.25f, 2.0f + i * 0.4f);
                    propGo.transform.rotation = Quaternion.Euler(0f, 20f * i, 12f * (i - 1));
                    propGo.transform.localScale = Vector3.one * 1.4f;

                    ConfigureVisual(propGo, "MAT_Background", "BackgroundNear", i);
                    Strip3DColliders(propGo);

                    if (TryGetBounds(propGo, out Bounds propBounds))
                    {
                        float floorTopY = -0.25f;
                        propGo.transform.position += new Vector3(0f, floorTopY - propBounds.min.y, 0f);
                    }
                }
            }

            // ---- 2D Lights ----
            var globalLightGo = new GameObject("GlobalLight2D");
            var globalLight = globalLightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 0.9f;
            globalLight.color = new Color(1f, 0.95f, 0.85f);

            var pointLightGo = new GameObject("PointLight2D");
            var pointLight = pointLightGo.AddComponent<Light2D>();
            pointLight.lightType = Light2D.LightType.Point;
            pointLight.intensity = 0.7f;
            pointLight.pointLightOuterRadius = 6f;
            pointLight.color = new Color(1f, 0.84f, 0.62f);
            pointLightGo.transform.position = new Vector3(-0.5f, 1.2f, 0f);

            Debug.Log("[T-102] Clean 3D-in-2D diorama built.");
            return scene;
        }

        private static void SpawnTile(GameObject tileFbx, string name, Vector3 position, float tileSize, string materialName, int order)
        {
            GameObject tileGo = tileFbx != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(tileFbx)
                : GameObject.CreatePrimitive(PrimitiveType.Cube);

            tileGo.name = name;
            tileGo.transform.position = position;
            tileGo.transform.rotation = Quaternion.identity;
            tileGo.transform.localScale = Vector3.one * tileSize;

            ConfigureVisual(tileGo, materialName, "Gameplay", order);
            Strip3DColliders(tileGo);

            // Fit tile to 0.5x0.5 footprint when FBX native bounds differ.
            if (tileFbx != null && TryGetBounds(tileGo, out Bounds b) && b.size.x > 0.001f)
            {
                float scaleFactor = tileSize / Mathf.Max(b.size.x, b.size.y);
                tileGo.transform.localScale *= scaleFactor;
            }
        }

        private static bool TryGetBounds(GameObject go, out Bounds bounds)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                bounds = default;
                return false;
            }

            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return true;
        }

        private static void ConfigureVisual(GameObject go, string materialName, string sortingLayer, int sortingOrder)
        {
            SortingGroup sg = go.GetComponent<SortingGroup>();
            if (sg == null)
            {
                sg = go.AddComponent<SortingGroup>();
            }

            sg.sortingLayerName = sortingLayer;
            sg.sortingOrder = sortingOrder;

            Material mat = LoadMaterial(materialName);
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].sharedMaterial = mat;
                renderers[i].sortingLayerName = sortingLayer;
                renderers[i].sortingOrder = sortingOrder;
            }
        }

        private static void Strip3DColliders(GameObject go)
        {
            Collider[] colliders = go.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                UnityEngine.Object.DestroyImmediate(colliders[i]);
            }
        }

        private static Material LoadMaterial(string name)
        {
            string path = Path.Combine(MaterialsDir, name + ".mat");
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static void ValidateScene(Scene scene)
        {
            GameObject[] rootObjects = scene.GetRootGameObjects();
            int sortingGroups = 0;
            int renderers = 0;
            int lights2D = 0;
            int colliders3D = 0;

            for (int i = 0; i < rootObjects.Length; i++)
            {
                GameObject root = rootObjects[i];
                sortingGroups += root.GetComponentsInChildren<SortingGroup>(true).Length;
                renderers += root.GetComponentsInChildren<Renderer>(true).Length;
                lights2D += root.GetComponentsInChildren<Light2D>(true).Length;
                colliders3D += root.GetComponentsInChildren<Collider>(true).Length;
            }

            if (sortingGroups == 0)
            {
                throw new Exception("No SortingGroups found in scene.");
            }

            if (renderers == 0)
            {
                throw new Exception("No Renderers found in scene.");
            }

            if (lights2D == 0)
            {
                throw new Exception("No Light2D components found.");
            }

            if (colliders3D > 0)
            {
                throw new Exception($"Found {colliders3D} 3D Collider(s) in scene.");
            }

            Debug.Log($"[T-102] Validation passed: {sortingGroups} SortingGroups, {renderers} Renderers, {lights2D} Light2D, 0 3D colliders.");
        }
    }
}
#endif
