using HamsterEscape.Core;
using HamsterEscape.Data;
using HamsterEscape.ThreeD;
using HamsterEscape.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HamsterEscape.Editor
{
    /// <summary>
    /// One-click generator for the 3D third-person hamster horror prototype:
    /// Assets/_Project/Scenes/Levels/Level_3D_Horror_Box.unity
    /// Tiny Kittu navigates giant dark cardboard tunnels, chews barriers to escape,
    /// and hides from a towering human hand that stalks &amp; slams down in the open!
    /// </summary>
    public static class Horror3DSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Levels/Level_3D_Horror_Box.unity";
        private const string PipFbx = "Assets/_Project/Art/Characters/Hamster/Models/SM_Hamster_Pip.fbx";
        private const string HandFbx = "Assets/_Project/Art/Characters/HumanHand/Models/SM_HumanHand.fbx";
        private const string WheelFbx = "Assets/_Project/Art/Environment/Props/Models/SM_ExerciseWheel.fbx";
        private const string WheelStandFbx = "Assets/_Project/Art/Environment/Props/Models/SM_ExerciseWheel_Stand.fbx";
        private const string WaterBottleFbx = "Assets/_Project/Art/Environment/Props/Models/SM_WaterBottle.fbx";
        private const string GateFbx = "Assets/_Project/Art/Environment/Props/Models/SM_PuzzleGate.fbx";
        private const string TunnelFbx = "Assets/_Project/Art/Environment/Props/Models/SM_CardboardTunnel.fbx";
        private const string CageBarFbx = "Assets/_Project/Art/Environment/Props/Models/SM_HorrorCageBar.fbx";
        private const string CarrotFbx = "Assets/_Project/Art/Environment/Props/Models/SM_Carrot.fbx";
        private const string CucumberFbx = "Assets/_Project/Art/Environment/Props/Models/SM_Cucumber.fbx";
        private const string GrapesFbx = "Assets/_Project/Art/Environment/Props/Models/SM_Grapes.fbx";
        private const string HayFbx = "Assets/_Project/Art/Environment/Props/Models/SM_Hay_Sheaf.fbx";
        private const string StackAFbx = "Assets/_Project/Art/Environment/Cardboard/Models/SM_CardboardBox_Stack_A.fbx";
        private const string StackBFbx = "Assets/_Project/Art/Environment/Cardboard/Models/SM_CardboardBox_Stack_B.fbx";
        private const string SeedFbx = "Assets/_Project/Art/Environment/Props/Models/SM_SunflowerSeed.fbx";
        private const string LanternFbx = "Assets/_Project/Art/Environment/Props/Models/SM_CheckpointLantern.fbx";
        private const string ExitFbx = "Assets/_Project/Art/Environment/Props/Models/SM_ExitDoorway.fbx";
        private const string PipMatPath = "Assets/_Project/Art/Materials/MAT_Hamster_Pip.mat";

        [MenuItem("Hamster Escape/Build 3D Horror Prototype (Third-Person)")]
        public static void Build()
        {
            DefaultAssetsCreator.CreateAll();
            GameConfig gameConfig = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SetActiveScene(scene);

            // Creepy cozy dark pet-shop fog!
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.06f, 0.05f, 0.07f, 1f);
            RenderSettings.fogDensity = 0.055f;

            // Core services.
            var appRoot = new GameObject("AppRoot");
            var inputReader = appRoot.AddComponent<InputReader>();
            var sceneLoader = appRoot.AddComponent<SceneLoader>();
            var gameManager = appRoot.AddComponent<GameManager>();
            var gmSo = new SerializedObject(gameManager);
            gmSo.FindProperty("_gameConfig").objectReferenceValue = gameConfig;
            gmSo.FindProperty("_input").objectReferenceValue = inputReader;
            gmSo.FindProperty("_sceneLoader").objectReferenceValue = sceneLoader;
            gmSo.ApplyModifiedPropertiesWithoutUndo();
            gameManager.SetState(GameState.Playing);

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // Global soft light so Model2D + URP render cleanly.
            var light2D = new GameObject("GlobalLight2D").AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Global;
            light2D.intensity = 0.72f;
            light2D.color = new Color(0.85f, 0.78f, 0.72f);

            // Materials using HamsterEscape/Model2D (ZWrite On, baked moody facet shading!).
            Material matFloor = MakeModelMat(new Color(0.32f, 0.24f, 0.18f));
            Material matWallSolid = MakeModelMat(new Color(0.24f, 0.17f, 0.12f));
            Material matChew = MakeModelMat(new Color(0.76f, 0.55f, 0.30f));
            Material matRoof = MakeModelMat(new Color(0.30f, 0.22f, 0.16f));

            // Giant dark cardboard floor (26m long corridor).
            MakeBox("Floor", new Vector3(0f, -0.25f, 11f), new Vector3(14f, 0.5f, 28f), matFloor);
            // Outer enclosing box walls.
            MakeBox("Wall_Left", new Vector3(-7f, 2.5f, 11f), new Vector3(0.8f, 5.5f, 28f), matWallSolid);
            MakeBox("Wall_Right", new Vector3(7f, 2.5f, 11f), new Vector3(0.8f, 5.5f, 28f), matWallSolid);
            MakeBox("Wall_Back", new Vector3(0f, 2.5f, -3f), new Vector3(14.8f, 5.5f, 0.8f), matWallSolid);
            MakeBox("Wall_End", new Vector3(0f, 2.5f, 25f), new Vector3(14.8f, 5.5f, 0.8f), matWallSolid);

            // Safe roofed cardboard STARTING TUNNEL (hand can't reach you inside!).
            MakeBox("Tunnel1_Left", new Vector3(-1.8f, 0.85f, 1.5f), new Vector3(0.4f, 1.7f, 5.2f), matWallSolid);
            MakeBox("Tunnel1_Right", new Vector3(1.8f, 0.85f, 1.5f), new Vector3(0.4f, 1.7f, 5.2f), matWallSolid);
            MakeBox("Tunnel1_Roof", new Vector3(0f, 1.75f, 1.5f), new Vector3(4.0f, 0.25f, 5.2f), matRoof);

            // First chewable cardboard wall blocking the tunnel exit!
            MakeChewWall("ChewWall_1", new Vector3(0f, 0.72f, 4.0f), new Vector3(3.1f, 1.45f, 0.4f), matChew, 0.75f, false);

            // OPEN DANGER CLEARING (z = 4..14) — the giant human hand stalks & slams down here!
            // Small hiding cardboard cover tunnel midway so you can sprint & duck under it!
            MakeBox("HideBox_Left", new Vector3(-3.0f, 0.65f, 9.5f), new Vector3(0.35f, 1.3f, 2.6f), matWallSolid);
            MakeBox("HideBox_Right", new Vector3(-0.6f, 0.65f, 9.5f), new Vector3(0.35f, 1.3f, 2.6f), matWallSolid);
            MakeBox("HideBox_Roof", new Vector3(-1.8f, 1.35f, 9.5f), new Vector3(2.8f, 0.22f, 2.6f), matRoof);

            // Towering rusted pet-shop cage bars & atmospheric cardboard box stacks around the perimeter!
            SpawnModel(CageBarFbx, "CageBars_L", new Vector3(-6.4f, 0f, 8f), Quaternion.Euler(90f, 90f, 0f), Vector3.one, new Color(0.28f, 0.22f, 0.20f));
            SpawnModel(CageBarFbx, "CageBars_R", new Vector3(6.4f, 0f, 12f), Quaternion.Euler(90f, 90f, 0f), Vector3.one, new Color(0.28f, 0.22f, 0.20f));
            SpawnModel(StackAFbx, "BoxStack_A", new Vector3(-5.2f, 0f, 13.5f), Quaternion.Euler(90f, 20f, 0f), Vector3.one * 1.15f, new Color(0.45f, 0.30f, 0.18f));
            SpawnModel(StackBFbx, "BoxStack_B", new Vector3(5.3f, 0f, 6.2f), Quaternion.Euler(90f, -15f, 0f), Vector3.one * 1.15f, new Color(0.45f, 0.30f, 0.18f));
            SpawnModel(HayFbx, "Hay_1", new Vector3(-3.8f, 0f, 6.5f), Quaternion.Euler(90f, 0f, 0f), Vector3.one * 1.3f, new Color(0.68f, 0.54f, 0.22f));
            SpawnModel(HayFbx, "Hay_2", new Vector3(4.1f, 0f, 13.2f), Quaternion.Euler(90f, 40f, 0f), Vector3.one * 1.2f, new Color(0.68f, 0.54f, 0.22f));
            // Arched corrugated cardboard hiding tunnel right in the middle of the danger zone!
            SpawnModel(TunnelFbx, "ArchTunnel_Mid", new Vector3(-1.8f, 0f, 9.5f), Quaternion.Euler(90f, 0f, 0f), Vector3.one * 1.05f, new Color(0.55f, 0.35f, 0.17f));

            // Heavy Gate3D blocking the right side of the end divider — powered open by Wheel3D!
            var gateGo = MakeBox("PowerGate", new Vector3(0f, 1.05f, 15.8f), new Vector3(2.8f, 2.1f, 0.45f), MakeModelMat(new Color(0.38f, 0.42f, 0.46f)));
            var gate3D = gateGo.AddComponent<Gate3D>();

            // Working 3D HAMSTER WHEEL power generator!
            var wheelRoot = new GameObject("WorkingWheel3D");
            wheelRoot.transform.position = new Vector3(3.6f, 0.98f, 10.5f);
            SpawnModel(WheelStandFbx, "WheelStand", new Vector3(3.6f, 0.55f, 10.65f), Quaternion.Euler(90f, 0f, 0f), Vector3.one * 1.35f, new Color(0.79f, 0.62f, 0.43f));
            GameObject wheelDrum = SpawnModel(WheelFbx, "WheelDrum", new Vector3(3.6f, 1.08f, 10.45f), Quaternion.Euler(90f, 0f, 0f), Vector3.one * 1.35f, new Color(0.90f, 0.58f, 0.24f));

            // Working 3D WATER BOTTLE puzzle softening the sealed wall before the exit!
            Material matSealed = MakeModelMat(new Color(0.52f, 0.55f, 0.58f));
            Material matWet = MakeModelMat(new Color(0.28f, 0.42f, 0.48f));
            GameObject sealedWallGo = MakeBox("SealedWetWall", new Vector3(0f, 0.85f, 18.6f), new Vector3(3.2f, 1.7f, 0.42f), matSealed);
            var sealedWall = sealedWallGo.AddComponent<CardboardWall3D>();
            sealedWall.Configure(0.8f, unchewable: true);
            MakeBox("WetDivider_L", new Vector3(-4.2f, 1.2f, 18.6f), new Vector3(5.2f, 2.4f, 0.5f), matWallSolid);
            MakeBox("WetDivider_R", new Vector3(4.2f, 1.2f, 18.6f), new Vector3(5.2f, 2.4f, 0.5f), matWallSolid);

            var bottleRoot = new GameObject("WaterBottle3D");
            bottleRoot.transform.position = new Vector3(-1.45f, 1.45f, 17.5f);
            GameObject bottleMesh = SpawnModel(WaterBottleFbx, "BottleMesh", new Vector3(-1.45f, 1.55f, 17.5f), Quaternion.Euler(-90f, 0f, 0f), Vector3.one * 1.15f, new Color(0.37f, 0.71f, 0.78f));
            if (bottleMesh != null) bottleMesh.transform.SetParent(bottleRoot.transform, true);
            GameObject cradleGo = MakeBox("BottleCradle_ChewMe", new Vector3(-1.45f, 0.48f, 17.5f), new Vector3(0.75f, 0.72f, 0.55f), matChew);
            var cradleWall = cradleGo.AddComponent<CardboardWall3D>();
            cradleWall.Configure(0.55f, unchewable: false);
            bottleRoot.AddComponent<WaterBottle3D>().Configure(bottleMesh != null ? bottleMesh.transform : null, cradleWall, sealedWall, matWet);

            // Tiny Kittu (third-person hero, standing UPRIGHT facing +Z away from camera!).
            var playerGo = new GameObject("Kittu_3D");
            playerGo.tag = "Player";
            playerGo.transform.position = new Vector3(0f, 0.12f, 0.2f);
            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 0.48f;
            cc.radius = 0.22f;
            cc.center = new Vector3(0f, 0.24f, 0f);
            cc.stepOffset = 0.22f;

            var visRoot = new GameObject("VisualRoot");
            visRoot.transform.SetParent(playerGo.transform, false);
            GameObject pipAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PipFbx);
            Material pipMat = AssetDatabase.LoadAssetAtPath<Material>(PipMatPath);
            if (pipAsset != null)
            {
                var mesh = (GameObject)PrefabUtility.InstantiatePrefab(pipAsset, visRoot.transform);
                mesh.name = "KittuMesh";
                mesh.transform.localPosition = Vector3.zero;
                // Stand Kittu UPRIGHT (feet down -Y, ears up +Y, nose forward +Z away from camera!).
                mesh.transform.localRotation =
                    Quaternion.Euler(0f, -90f, 0f) *
                    Quaternion.Euler(90f, 0f, 0f) *
                    Quaternion.Euler(0f, 0f, -90f) *
                    Quaternion.Euler(0f, 90f, 0f) *
                    Quaternion.Euler(0f, 90f, -90f);
                mesh.transform.localScale = Vector3.one * 0.68f;
                StripCollidersAndApplyMat(mesh, pipMat, new Color(0.91f, 0.54f, 0.23f));
                // Ground feet cleanly onto y = 0.
                Renderer[] rends = mesh.GetComponentsInChildren<Renderer>(true);
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    mesh.transform.position += new Vector3(0f, playerGo.transform.position.y - b.min.y, 0f);
                }
            }

            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.05f, 0.07f, 1f);
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.08f;
            camGo.AddComponent<UniversalAdditionalCameraData>().renderShadows = false;
            var cam3D = camGo.AddComponent<Hamster3DCamera>();
            cam3D.Configure(playerGo.transform, 0f);

            var controller = playerGo.AddComponent<Hamster3DController>();
            controller.Configure(camGo.transform, visRoot.transform);
            var needs = playerGo.AddComponent<HamsterNeeds3D>();
            var chewer = playerGo.AddComponent<Hamster3DChewer>();

            var wheel3D = wheelRoot.AddComponent<Wheel3D>();
            wheel3D.Configure(wheelDrum != null ? wheelDrum.transform : null, gate3D, controller, cam3D);

            // Build crisp Horror HUD (Energy/Hunger bar + Wheel Charge bar + Chew bar).
            Horror3DHud hud = BuildHud(chewer, needs, wheel3D);

            // Checkpoints, Seeds, FOOD SNACKS (Carrot, Cucumber, Grapes), and Exit Doorway!
            SpawnObjective(LanternFbx, "Checkpoint_Start", new Vector3(-1.0f, 0.0f, 0.2f), Vector3.one * 0.9f, HorrorObjective3D.Kind.Checkpoint, hud, new Color32(0xFF, 0xD7, 0x66, 0xFF));
            SpawnObjective(LanternFbx, "Checkpoint_Hide", new Vector3(-1.8f, 0.0f, 9.5f), Vector3.one * 0.9f, HorrorObjective3D.Kind.Checkpoint, hud, new Color32(0xFF, 0xD7, 0x66, 0xFF));
            SpawnObjective(SeedFbx, "Seed_1", new Vector3(0.0f, 0.35f, 2.4f), Vector3.one * 1.15f, HorrorObjective3D.Kind.Seed, hud, new Color32(0xF6, 0xC4, 0x45, 0xFF));
            SpawnObjective(SeedFbx, "Seed_2", new Vector3(2.2f, 0.35f, 9.6f), Vector3.one * 1.15f, HorrorObjective3D.Kind.Seed, hud, new Color32(0xF6, 0xC4, 0x45, 0xFF));
            SpawnObjective(SeedFbx, "Seed_3", new Vector3(-2.6f, 0.35f, 14.0f), Vector3.one * 1.15f, HorrorObjective3D.Kind.Seed, hud, new Color32(0xF6, 0xC4, 0x45, 0xFF));
            // Snacks (Food System!) placed in tempting spots to restore energy & grant fast-chew boost!
            SpawnObjective(CarrotFbx, "Snack_Carrot", new Vector3(1.6f, 0.35f, 6.4f), Vector3.one * 1.6f, HorrorObjective3D.Kind.Snack, hud, new Color32(0xE8, 0x89, 0x3A, 0xFF));
            SpawnObjective(CucumberFbx, "Snack_Cucumber", new Vector3(-3.2f, 0.35f, 11.8f), Vector3.one * 1.4f, HorrorObjective3D.Kind.Snack, hud, new Color32(0x7D, 0xB2, 0x5E, 0xFF));
            SpawnObjective(GrapesFbx, "Snack_Grapes", new Vector3(2.4f, 0.35f, 14.2f), Vector3.one * 1.4f, HorrorObjective3D.Kind.Snack, hud, new Color32(0x9A, 0x4E, 0xB2, 0xFF));
            SpawnObjective(ExitFbx, "ExitDoorway", new Vector3(0.0f, 0.0f, 22.0f), Vector3.one * 2.1f, HorrorObjective3D.Kind.Exit, hud, new Color(0.45f, 0.92f, 0.50f));

            // GIANT STALKING HUMAN HAND towering over the clearing!
            var handRoot = new GameObject("GiantHorrorHand");
            handRoot.transform.position = new Vector3(0f, 4.6f, 10.5f);
            GameObject handVis = SpawnModel(HandFbx, "HandMesh", new Vector3(0f, 0.5f, 0f), Quaternion.Euler(-90f, 0f, 0f), Vector3.one * 2.8f, new Color32(0xE8, 0xB8, 0x92, 0xFF));
            if (handVis != null) handVis.transform.SetParent(handRoot.transform, false);

            var shadowGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shadowGo.name = "HandWarningShadow";
            shadowGo.transform.position = new Vector3(0f, 0.03f, 10.5f);
            shadowGo.transform.localScale = new Vector3(2.6f, 0.02f, 2.6f);
            Object.DestroyImmediate(shadowGo.GetComponent<Collider>());
            shadowGo.GetComponent<Renderer>().sharedMaterial = MakeModelMat(new Color(0.05f, 0.04f, 0.05f));

            handRoot.AddComponent<HorrorHandStalker3D>().Configure(controller, cam3D, handVis != null ? handVis.transform : null, shadowGo.transform);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Horror3DSceneBuilder] Built 3D third-person horror prototype at " + ScenePath);
        }

        private static GameObject MakeBox(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static void MakeChewWall(string name, Vector3 pos, Vector3 scale, Material mat, float duration, bool unchewable)
        {
            GameObject go = MakeBox(name, pos, scale, mat);
            go.AddComponent<CardboardWall3D>().Configure(duration, unchewable);
        }

        private static GameObject SpawnModel(string fbxPath, string name, Vector3 pos, Quaternion rot, Vector3 scale, Color fallback)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (asset == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = scale;
            StripCollidersAndApplyMat(go, null, fallback);
            return go;
        }

        private static void SpawnObjective(string fbxPath, string name, Vector3 pos, Vector3 scale, HorrorObjective3D.Kind kind, Horror3DHud hud, Color tint)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var sphere = go.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = kind == HorrorObjective3D.Kind.Exit ? 1.2f : 0.65f;
            GameObject vis = SpawnModel(fbxPath, name + "_Mesh", pos, Quaternion.Euler(90f, 0f, 0f), scale, tint);
            if (vis != null) vis.transform.SetParent(go.transform, true);
            go.AddComponent<HorrorObjective3D>().Configure(kind, hud);
        }

        private static void StripCollidersAndApplyMat(GameObject root, Material overrideMat, Color fallback)
        {
            Collider[] cols = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) Object.DestroyImmediate(cols[i]);

            Shader modelShader = Shader.Find("HamsterEscape/Model2D") ?? Shader.Find("Universal Render Pipeline/Unlit");
            Renderer[] rends = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                if (overrideMat != null)
                {
                    rends[i].sharedMaterial = overrideMat;
                    continue;
                }

                Material[] src = rends[i].sharedMaterials;
                var dst = new Material[src.Length];
                for (int m = 0; m < src.Length; m++)
                {
                    Color c = fallback;
                    if (src[m] != null)
                    {
                        if (src[m].HasProperty("_BaseColor")) c = src[m].GetColor("_BaseColor");
                        else if (src[m].HasProperty("_Color")) c = src[m].GetColor("_Color");
                    }

                    dst[m] = MakeModelMat(c, modelShader);
                }

                rends[i].sharedMaterials = dst;
            }
        }

        private static Material MakeModelMat(Color color, Shader shader = null)
        {
            Shader s = shader ?? Shader.Find("HamsterEscape/Model2D") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var m = new Material(s);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_LightDir")) m.SetVector("_LightDir", new Vector4(-0.35f, 0.72f, -0.58f, 0f));
            if (m.HasProperty("_ShadeColor")) m.SetColor("_ShadeColor", new Color(color.r * 0.45f, color.g * 0.42f, color.b * 0.52f, 1f));
            if (m.HasProperty("_ShadeContrast")) m.SetFloat("_ShadeContrast", 1.4f);
            return m;
        }

        private static Horror3DHud BuildHud(Hamster3DChewer chewer, HamsterNeeds3D needs, Wheel3D wheel)
        {
            var canvasGo = new GameObject("HorrorHUD_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            scaler.dynamicPixelsPerUnit = 2f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Text seedText = MakeText(canvasGo.transform, "SeedText", font, "Seeds: 0 / 3", 32, TextAnchor.UpperRight, new Vector2(1f, 1f), new Vector2(-42f, -30f), new Vector2(320f, 52f), new Color32(0xF6, 0xC4, 0x45, 0xFF));
            MakeText(canvasGo.transform, "EnergyLabel", font, "ENERGY", 22, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(40f, -26f), new Vector2(180f, 32f), new Color32(0xFF, 0xF6, 0xE5, 0xFF));
            Image energyFill = MakeBar(canvasGo.transform, "EnergyBar", new Vector2(0f, 1f), new Vector2(150f, -66f), new Vector2(220f, 20f), new Color32(0x7D, 0xB2, 0x5E, 0xFF), out _);

            Text captionText = MakeText(canvasGo.transform, "CaptionText", font, "Chew out. Eat snacks. Spin the wheel. Soak the sealed wall. Escape the hand!", 28, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(1080f, 52f), new Color32(0xFF, 0xF6, 0xE5, 0xFF));
            MakeText(canvasGo.transform, "ControlsHint", font, "WASD: Move   |   Mouse: Look   |   Shift: Sprint   |   Space: Jump   |   E: Use Wheel   |   Hold J / Click: Chew   |   Esc: Cursor", 20, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(1460f, 36f), new Color(0.95f, 0.90f, 0.84f, 0.78f));

            Image chewFill = MakeBar(canvasGo.transform, "ChewBar", new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(280f, 22f), new Color32(0xF6, 0xC4, 0x45, 0xFF), out GameObject barRoot);
            barRoot.SetActive(false);

            Image wheelFill = MakeBar(canvasGo.transform, "WheelChargeBar", new Vector2(0.5f, 0f), new Vector2(0f, 128f), new Vector2(320f, 24f), new Color32(0xE8, 0x89, 0x3A, 0xFF), out GameObject wheelRoot);
            wheelRoot.SetActive(false);

            var banner = new GameObject("EscapeBanner");
            banner.transform.SetParent(canvasGo.transform, false);
            var bannerRt = banner.AddComponent<RectTransform>();
            bannerRt.anchorMin = bannerRt.anchorMax = new Vector2(0.5f, 0.5f);
            bannerRt.sizeDelta = new Vector2(680f, 170f);
            banner.AddComponent<Image>().color = new Color(0.08f, 0.07f, 0.09f, 0.94f);
            MakeText(banner.transform, "Label", font, "YOU ESCAPED THE BOX!", 44, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 130f), new Color32(0xF6, 0xC4, 0x45, 0xFF));
            banner.SetActive(false);

            var hud = canvasGo.AddComponent<Horror3DHud>();
            hud.Configure(chewer, needs, wheel, seedText, captionText, chewFill, barRoot, energyFill, wheelFill, wheelRoot, banner, 3);
            return hud;
        }

        private static Image MakeBar(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color fillColor, out GameObject root)
        {
            root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var rt = root.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            root.AddComponent<Image>().color = new Color(0.12f, 0.09f, 0.08f, 0.88f);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(root.transform, false);
            var fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(3f, 3f);
            fillRt.offsetMax = new Vector2(-3f, -3f);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = fillColor;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 1f;
            return fillImg;
        }

        private static Text MakeText(Transform parent, string name, Font font, string text, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 dims, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            var t = go.AddComponent<Text>();
            CrispTextFactory.ApplyCrispFormatting(t, font, text, size, align, color, dims, true);
            return t;
        }
    }
}
