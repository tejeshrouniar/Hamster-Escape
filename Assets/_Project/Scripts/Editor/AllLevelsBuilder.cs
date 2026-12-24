using System.Collections.Generic;
using HamsterEscape.Core;
using HamsterEscape.Data;
using HamsterEscape.Interaction;
using HamsterEscape.Level;
using HamsterEscape.Player;
using HamsterEscape.Puzzle;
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
    /// One-click generator for ALL 5 playable top-down 3D cardboard maze levels (T-401..T-405)
    /// and automatic Build Settings registration (clearing ProjectValidator scene warnings).
    /// Expandable: adding a new story level is just adding one LevelSpec entry.
    /// </summary>
    public static class AllLevelsBuilder
    {
        private const string ScenesFolder = "Assets/_Project/Scenes/Levels";
        private const string MaterialsDir = "Assets/_Project/Art/Materials";
        private const string PipFbxPath = "Assets/_Project/Art/Characters/Hamster/Models/SM_Hamster_Pip.fbx";

        [MenuItem("Hamster Escape/Build All 5 Levels + Register Build Settings")]
        public static void BuildAll()
        {
            DefaultAssetsCreator.CreateAll();
            EnsureFolder(ScenesFolder);

            GameConfig gameConfig = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            PlayerConfig playerConfig = AssetDatabase.LoadAssetAtPath<PlayerConfig>("Assets/_Project/Data/Config/PlayerConfig.asset");
            CameraConfig cameraConfig = AssetDatabase.LoadAssetAtPath<CameraConfig>("Assets/_Project/Data/Config/CameraConfig.asset");

            var buildScenes = new List<EditorBuildSettingsScene>();

            BuildLevel01(gameConfig, playerConfig, cameraConfig, buildScenes);
            BuildLevel02(gameConfig, playerConfig, cameraConfig, buildScenes);
            BuildLevel03(gameConfig, playerConfig, cameraConfig, buildScenes);
            BuildLevel04(gameConfig, playerConfig, cameraConfig, buildScenes);
            BuildLevel05(gameConfig, playerConfig, cameraConfig, buildScenes);

            EditorBuildSettings.scenes = buildScenes.ToArray();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[AllLevelsBuilder] Built all 5 playable levels and registered them in Build Settings.");
        }

        private static void BuildLevel01(GameConfig gc, PlayerConfig pc, CameraConfig cc, List<EditorBuildSettingsScene> buildScenes)
        {
            string[] pattern =
            {
                "RRRRRRRRRRRRRRRRRRRRRR",
                "R....N......R...A....R",
                "R....N..NN..R...A....R",
                "R....N......N...A..N.R",
                "R..NNNNN....N...A..N.R",
                "R....N......R...A..N.R",
                "R....N..NN..R...A....R",
                "R....N......N...A....R",
                "R....N......R...A....R",
                "RRRRRRRRRRRRRRRRRRRRRR"
            };

            LevelContext ctx = CreateBaseLevel("Level_01_TheBox", "level_01_the_box", "The Box", pattern, true, new Vector3(1.25f, 2.5f, 0f), gc, pc, cc);
            AddSeed(ctx, "Seed_1", new Vector3(4.5f, 3.9f, 0f));
            AddSeed(ctx, "Seed_2", new Vector3(7.0f, 1.2f, 0f));
            AddSeed(ctx, "Seed_3", new Vector3(9.2f, 4.1f, 0f));
            AddCheckpoint("Checkpoint_1", new Vector3(4.5f, 2.5f, 0f));
            AddExit(ctx, new Vector3(9.8f, 2.5f, 0f), isGarden: false);
            AddHint("Hint_Start", new Vector3(1.25f, 2.5f, 0f), "Scurry: {Move}  •  Gold box = chew ({Chew})  •  Dark = solid");
            AddHint("Hint_Tape", new Vector3(7.6f, 2.5f, 0f), "Taped seam! Hold {Chew} to peel.");
            SaveAndRegister(ctx.Scene, "Level_01_TheBox", buildScenes);
        }

        private static void BuildLevel02(GameConfig gc, PlayerConfig pc, CameraConfig cc, List<EditorBuildSettingsScene> buildScenes)
        {
            string[] pattern =
            {
                "RRRRRRRRRRRRRRRRRRRRRR",
                "R.....R.....N...A....R",
                "R..N..R.....N...A....R",
                "R..N..R..R..N...A..N.R",
                "R..N..N..R..N...A..N.R",
                "R..N.....R..N...A..N.R",
                "R..N..R..R..N...A....R",
                "R..N..R.....N...A....R",
                "R.....R.....N...A....R",
                "RRRRRRRRRRRRRRRRRRRRRR"
            };

            LevelContext ctx = CreateBaseLevel("Level_02_StockroomShuffle", "level_02_stockroom_shuffle", "Stockroom Shuffle", pattern, true, new Vector3(1.0f, 2.5f, 0f), gc, pc, cc);
            AddPushableBox("Crate_1", new Vector3(2.5f, 2.5f, 0f));
            AddDroppingBox("DropBlock_1", ctx.Grid, new Vector2Int(6, 4), new Vector3(4.5f, 3.0f, 0f), new Vector3(0f, -0.5f, 0f));
            AddSeed(ctx, "Seed_1", new Vector3(2.5f, 4.1f, 0f));
            AddSeed(ctx, "Seed_2", new Vector3(5.2f, 1.2f, 0f));
            AddSeed(ctx, "Seed_3", new Vector3(8.8f, 3.9f, 0f));
            AddCheckpoint("Checkpoint_1", new Vector3(4.0f, 2.5f, 0f));
            AddCheckpoint("Checkpoint_2", new Vector3(7.0f, 2.5f, 0f));
            AddExit(ctx, new Vector3(9.8f, 2.5f, 0f), isGarden: false);
            AddHint("Hint_Push", new Vector3(2.2f, 2.5f, 0f), "Push crates with {Move} and chew supports!");
            SaveAndRegister(ctx.Scene, "Level_02_StockroomShuffle", buildScenes);
        }

        private static void BuildLevel03(GameConfig gc, PlayerConfig pc, CameraConfig cc, List<EditorBuildSettingsScene> buildScenes)
        {
            string[] pattern =
            {
                "RRRRRRRRRRRRRRRRRRRRRR",
                "R........R......A....R",
                "R..NN....R..NN..A....R",
                "R........R......A....R",
                "R........R......A..N.R",
                "R........R......A..N.R",
                "R..NN....R..NN..A....R",
                "R........R......A....R",
                "R........R......A....R",
                "RRRRRRRRRRRRRRRRRRRRRR"
            };

            LevelContext ctx = CreateBaseLevel("Level_03_WheelOfFortune", "level_03_wheel_of_fortune", "Wheel of Fortune", pattern, true, new Vector3(1.25f, 2.5f, 0f), gc, pc, cc);
            PuzzleGate gate = AddGate("Gate_Main", new Vector3(4.75f, 2.5f, 0f), new Vector3(0f, 1.6f, 0f));
            AddWheel("Wheel_Main", new Vector3(3.1f, 2.5f, 0f), gate, withJamWedge: true);
            AddSeed(ctx, "Seed_1", new Vector3(1.8f, 4.1f, 0f));
            AddSeed(ctx, "Seed_2", new Vector3(6.2f, 1.2f, 0f));
            AddSeed(ctx, "Seed_3", new Vector3(9.2f, 4.1f, 0f));
            AddCheckpoint("Checkpoint_1", new Vector3(2.2f, 2.5f, 0f));
            AddCheckpoint("Checkpoint_2", new Vector3(6.5f, 2.5f, 0f));
            AddExit(ctx, new Vector3(9.8f, 2.5f, 0f), isGarden: false);
            AddHint("Hint_Wheel", new Vector3(3.1f, 2.5f, 0f), "Chew the wedge, then press {Interact} to spin!");
            SaveAndRegister(ctx.Scene, "Level_03_WheelOfFortune", buildScenes);
        }

        private static void BuildLevel04(GameConfig gc, PlayerConfig pc, CameraConfig cc, List<EditorBuildSettingsScene> buildScenes)
        {
            string[] pattern =
            {
                "RRRRRRRRRRRRRRRRRRRRRR",
                "R.....A.....N...A....R",
                "R.....A.....N...A....R",
                "R..N..A.....N...A....R",
                "R..N..A..R..N...A..N.R",
                "R..N..A..R..N...A..N.R",
                "R..N..A.....N...A....R",
                "R.....A.....N...A....R",
                "R.....A.....N...A....R",
                "RRRRRRRRRRRRRRRRRRRRRR"
            };

            // Tape is unpeelable directly — player must tip the WaterBottle to soak & auto-peel!
            LevelContext ctx = CreateBaseLevel("Level_04_LeakyBusiness", "level_04_leaky_business", "Leaky Business", pattern, false, new Vector3(1.0f, 2.5f, 0f), gc, pc, cc);
            AddWaterBottlePuzzle("Bottle_1", new Vector3(2.6f, 3.6f, 0f), ctx.Grid, new Vector2(3.0f, 5.0f));
            AddPushableBox("Crate_1", new Vector3(2.0f, 1.5f, 0f));
            AddSeed(ctx, "Seed_1", new Vector3(4.2f, 4.1f, 0f));
            AddSeed(ctx, "Seed_2", new Vector3(6.5f, 1.2f, 0f));
            AddSeed(ctx, "Seed_3", new Vector3(9.2f, 4.1f, 0f));
            AddCheckpoint("Checkpoint_1", new Vector3(4.2f, 2.5f, 0f));
            AddCheckpoint("Checkpoint_2", new Vector3(7.0f, 2.5f, 0f));
            AddExit(ctx, new Vector3(9.8f, 2.5f, 0f), isGarden: false);
            AddHint("Hint_Water", new Vector3(2.6f, 2.8f, 0f), "Unpeelable tape! Chew the bottle cradle to soak it.");
            SaveAndRegister(ctx.Scene, "Level_04_LeakyBusiness", buildScenes);
        }

        private static void BuildLevel05(GameConfig gc, PlayerConfig pc, CameraConfig cc, List<EditorBuildSettingsScene> buildScenes)
        {
            string[] pattern =
            {
                "RRRRRRRRRRRRRRRRRRRRRR",
                "R...N...R...A.......NR",
                "R...N...R...A.......NR",
                "R...N...R...A.......NR",
                "R...N.......A.......NR",
                "R...N...R...A.......NR",
                "R...N...R...A.......NR",
                "R...N...R...A.......NR",
                "R...N...R...A.......NR",
                "RRRRRRRRRRRRRRRRRRRRRR"
            };

            LevelContext ctx = CreateBaseLevel("Level_05_TheGreatEscape", "level_05_the_great_escape", "The Great Escape", pattern, false, new Vector3(1.0f, 2.5f, 0f), gc, pc, cc);
            PuzzleGate gate = AddGate("Gate_Shutter", new Vector3(4.25f, 2.5f, 0f), new Vector3(0f, 1.6f, 0f));
            AddWheel("Wheel_Escape", new Vector3(3.0f, 2.5f, 0f), gate, withJamWedge: false);
            AddWaterBottlePuzzle("Bottle_Shutter", new Vector3(5.6f, 3.6f, 0f), ctx.Grid, new Vector2(2.6f, 5.0f));
            AddCatPawHazard("CatPaw_1", new Vector3(8.0f, 3.4f, 0f), ctx.Controller);
            AddSeed(ctx, "Seed_1", new Vector3(3.0f, 4.1f, 0f));
            AddSeed(ctx, "Seed_2", new Vector3(6.8f, 1.2f, 0f));
            AddSeed(ctx, "Seed_3", new Vector3(8.0f, 4.1f, 0f));
            AddCheckpoint("Checkpoint_1", new Vector3(2.8f, 2.5f, 0f));
            AddCheckpoint("Checkpoint_2", new Vector3(6.8f, 2.5f, 0f));
            AddCheckpoint("Checkpoint_3", new Vector3(9.0f, 2.5f, 0f));
            AddExit(ctx, new Vector3(9.9f, 2.5f, 0f), isGarden: true);
            AddHint("Hint_Cat", new Vector3(7.0f, 2.5f, 0f), "Watch the cat paw! Cross during the safe window.");
            SaveAndRegister(ctx.Scene, "Level_05_TheGreatEscape", buildScenes);
        }

        private sealed class LevelContext
        {
            public Scene Scene;
            public CardboardGrid Grid;
            public LevelController Controller;
        }

        private static LevelContext CreateBaseLevel(
            string sceneName,
            string levelId,
            string title,
            string[] pattern,
            bool tapePeelable,
            Vector3 spawnPos,
            GameConfig gameConfig,
            PlayerConfig playerConfig,
            CameraConfig cameraConfig)
        {
            LevelDefinition levelDef = gameConfig != null ? gameConfig.GetLevelById(levelId) : null;
            Material matNormal = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/MAT_Cardboard_Normal.mat");
            Material matWet = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/MAT_Cardboard_Wet.mat");
            Material matTaped = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/MAT_Cardboard_Taped.mat");
            Material matReinforced = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/MAT_Cardboard_Reinforced.mat");
            Material matPip = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/MAT_Hamster_Pip.mat");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SetActiveScene(scene);

            // AppRoot (InputReader automatically creates runtime InputActionAsset if unassigned).
            var appRoot = new GameObject("AppRoot");
            var inputReader = appRoot.AddComponent<InputReader>();
            var sceneLoader = appRoot.AddComponent<SceneLoader>();
            var gameManager = appRoot.AddComponent<GameManager>();
            var gmSo = new SerializedObject(gameManager);
            gmSo.FindProperty("_gameConfig").objectReferenceValue = gameConfig;
            gmSo.FindProperty("_input").objectReferenceValue = inputReader;
            gmSo.FindProperty("_sceneLoader").objectReferenceValue = sceneLoader;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<InputSystemUIInputModule>();

            var gridGo = new GameObject("CardboardGrid");
            var grid = gridGo.AddComponent<CardboardGrid>();
            grid.Configure(pattern, matNormal, matWet, matTaped, matReinforced, tapePeelable);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "EnclosureFloor";
            floor.transform.position = new Vector3(5.5f, 2.5f, 0.55f);
            floor.transform.localScale = new Vector3(11.4f, 5.4f, 0.25f);
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            if (matNormal != null)
            {
                var floorMat = new Material(matNormal);
                if (floorMat.HasProperty("_BaseColor"))
                {
                    floorMat.SetColor("_BaseColor", new Color(0.58f, 0.45f, 0.30f));
                }

                floor.GetComponent<Renderer>().sharedMaterial = floorMat;
            }

            // Kittu.
            var playerGo = new GameObject("Kittu");
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0)
            {
                playerGo.layer = playerLayer;
            }

            playerGo.tag = "Player";
            playerGo.transform.position = spawnPos;

            var rb = playerGo.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            var col = playerGo.AddComponent<BoxCollider2D>();
            col.size = playerConfig != null ? playerConfig.ColliderSize : new Vector2(0.34f, 0.38f);

            var visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(playerGo.transform, false);
            var sg = visualRoot.AddComponent<SortingGroup>();
            sg.sortingLayerName = "Gameplay";
            sg.sortingOrder = 50;

            GameObject pipFbx = AssetDatabase.LoadAssetAtPath<GameObject>(PipFbxPath);
            if (pipFbx != null)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(pipFbx, visualRoot.transform);
                model.name = "KittuMesh";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation =
                    Quaternion.Euler(0f, 0f, -90f) *
                    Quaternion.Euler(0f, 90f, 0f) *
                    Quaternion.Euler(0f, 90f, -90f);
                model.transform.localScale = Vector3.one * 0.72f;

                Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (matPip != null)
                    {
                        renderers[i].sharedMaterial = matPip;
                    }

                    renderers[i].sortingLayerName = "Gameplay";
                    renderers[i].sortingOrder = 50;
                }

                Collider[] cols3D = model.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols3D.Length; i++)
                {
                    Object.DestroyImmediate(cols3D[i]);
                }

                if (renderers.Length > 0)
                {
                    Bounds b = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++)
                    {
                        b.Encapsulate(renderers[i].bounds);
                    }

                    model.transform.position += new Vector3(0f, 0f, 0.42f - b.max.z);
                }
            }

            var controller = playerGo.AddComponent<PlayerController>();
            controller.SetTopDownMode(true);
            controller.SetConfig(playerConfig);
            var ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("_visualRoot").objectReferenceValue = visualRoot.transform;
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            var animator = playerGo.AddComponent<ProceduralHamsterAnimator>();
            animator.SetTarget(controller, visualRoot.transform, 0f);

            var chewer = playerGo.AddComponent<PlayerChewer>();
            chewer.SetConfig(playerConfig);
            var chewerSo = new SerializedObject(chewer);
            chewerSo.FindProperty("_animator").objectReferenceValue = animator;
            chewerSo.ApplyModifiedPropertiesWithoutUndo();
            playerGo.AddComponent<PlayerRespawner>();

            // Overhead 3D pet-box camera.
            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = 38f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.14f, 0.19f, 1f);
            camGo.transform.position = new Vector3(spawnPos.x, spawnPos.y - 3.6f, -6.2f);
            camGo.transform.rotation = Quaternion.Euler(-30f, 0f, 0f);
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderShadows = false;

            var camFollow = camGo.AddComponent<CameraFollow2D>();
            camFollow.SetTarget(playerGo.transform, controller, cameraConfig);
            camFollow.SetBounds(new Rect(0f, 0f, 11f, 5f));

            var lightGo = new GameObject("GlobalLight2D");
            var globalLight = lightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 0.9f;
            globalLight.color = new Color(1f, 0.95f, 0.85f);

            var levelCtrlGo = new GameObject("LevelController");
            var levelCtrl = levelCtrlGo.AddComponent<LevelController>();
            levelCtrl.Configure(levelDef, controller, chewer, camFollow);

            BuildHud(chewer, title);

            return new LevelContext { Scene = scene, Grid = grid, Controller = levelCtrl };
        }

        private static void SaveAndRegister(Scene scene, string sceneName, List<EditorBuildSettingsScene> buildScenes)
        {
            string path = $"{ScenesFolder}/{sceneName}.unity";
            EditorSceneManager.SaveScene(scene, path);
            buildScenes.Add(new EditorBuildSettingsScene(path, true));
        }

        private static void AddSeed(LevelContext ctx, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            int pickupLayer = LayerMask.NameToLayer("Pickup");
            if (pickupLayer >= 0) go.layer = pickupLayer;
            go.transform.position = pos;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.25f;

            var visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = new Vector3(0.22f, 0.30f, 0.16f);
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.GetComponent<Renderer>().sharedMaterial = UnlitMat(new Color32(0xF2, 0xC1, 0x4E, 0xFF));
            go.AddComponent<SunflowerSeed>().SetController(ctx.Controller);
        }

        private static void AddCheckpoint(string name, Vector3 pos)
        {
            var go = new GameObject(name);
            int triggerLayer = LayerMask.NameToLayer("Trigger");
            if (triggerLayer >= 0) go.layer = triggerLayer;
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.8f, 0.8f);
            go.AddComponent<Checkpoint>();
        }

        private static void AddExit(LevelContext ctx, Vector3 pos, bool isGarden)
        {
            var go = new GameObject("LevelExit");
            int triggerLayer = LayerMask.NameToLayer("Trigger");
            if (triggerLayer >= 0) go.layer = triggerLayer;
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.8f, 1.2f);
            go.AddComponent<LevelExit>().SetController(ctx.Controller);

            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.transform.SetParent(go.transform, false);
            marker.transform.localScale = new Vector3(0.6f, 1.1f, 0.3f);
            Object.DestroyImmediate(marker.GetComponent<Collider>());
            marker.GetComponent<Renderer>().sharedMaterial = UnlitMat(isGarden ? new Color(0.95f, 0.88f, 0.30f) : new Color(0.35f, 0.85f, 0.45f));
        }

        private static void AddHint(string name, Vector3 pos, string template)
        {
            var go = new GameObject(name);
            int triggerLayer = LayerMask.NameToLayer("Trigger");
            if (triggerLayer >= 0) go.layer = triggerLayer;
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.4f, 1.4f);
            go.AddComponent<HintTrigger>().Configure(template, false);
        }

        private static void AddPushableBox(string name, Vector3 pos)
        {
            var go = new GameObject(name);
            int layer = LayerMask.NameToLayer("Pushable");
            if (layer >= 0) go.layer = layer;
            go.transform.position = pos;
            go.AddComponent<BoxCollider2D>().size = new Vector2(0.48f, 0.48f);
            var box = go.AddComponent<PushableBox>();
            box.SetTopDownMode(true);

            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = new Vector3(0.48f, 0.48f, 0.55f);
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.GetComponent<Renderer>().sharedMaterial = UnlitMat(new Color(0.65f, 0.45f, 0.25f));
        }

        private static void AddDroppingBox(string name, CardboardGrid grid, Vector2Int supportCell, Vector3 pos, Vector3 offset)
        {
            var go = new GameObject(name);
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0) go.layer = groundLayer;
            go.transform.position = pos;
            go.AddComponent<BoxCollider2D>().size = new Vector2(0.5f, 0.5f);
            go.AddComponent<DroppingBox>().Configure(grid, new[] { supportCell }, DroppingBox.SupportMode.AllRemoved, offset, 0.35f);

            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = new Vector3(0.5f, 0.5f, 0.6f);
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.GetComponent<Renderer>().sharedMaterial = UnlitMat(new Color(0.52f, 0.36f, 0.22f));
        }

        private static PuzzleGate AddGate(string name, Vector3 pos, Vector3 openOffset)
        {
            var go = new GameObject(name);
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0) go.layer = groundLayer;
            go.transform.position = pos;
            go.AddComponent<BoxCollider2D>().size = new Vector2(0.4f, 1.4f);
            var gate = go.AddComponent<PuzzleGate>();
            var so = new SerializedObject(gate);
            so.FindProperty("_openOffset").vector3Value = openOffset;
            so.ApplyModifiedPropertiesWithoutUndo();

            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = new Vector3(0.35f, 1.4f, 0.7f);
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.GetComponent<Renderer>().sharedMaterial = UnlitMat(new Color(0.55f, 0.58f, 0.62f));
            return gate;
        }

        private static void AddWheel(string name, Vector3 pos, PuzzleGate gate, bool withJamWedge)
        {
            var go = new GameObject(name);
            int triggerLayer = LayerMask.NameToLayer("Trigger");
            if (triggerLayer >= 0) go.layer = triggerLayer;
            go.transform.position = pos;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.65f;

            // Readable overhead turntable wheel (outer rim + 4 dark cross-spokes + center hub).
            var wheelVis = new GameObject("WheelVisual");
            wheelVis.transform.SetParent(go.transform, false);
            wheelVis.transform.localPosition = new Vector3(0f, 0f, 0.25f);

            var rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rim.transform.SetParent(wheelVis.transform, false);
            rim.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            rim.transform.localScale = new Vector3(1.1f, 0.08f, 1.1f);
            Object.DestroyImmediate(rim.GetComponent<Collider>());
            rim.GetComponent<Renderer>().sharedMaterial = UnlitMat(new Color(0.90f, 0.58f, 0.24f));

            var spokeA = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spokeA.transform.SetParent(wheelVis.transform, false);
            spokeA.transform.localPosition = new Vector3(0f, 0f, -0.09f);
            spokeA.transform.localScale = new Vector3(1.0f, 0.12f, 0.06f);
            Object.DestroyImmediate(spokeA.GetComponent<Collider>());
            spokeA.GetComponent<Renderer>().sharedMaterial = UnlitMat(new Color(0.24f, 0.18f, 0.14f));

            var spokeB = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spokeB.transform.SetParent(wheelVis.transform, false);
            spokeB.transform.localPosition = new Vector3(0f, 0f, -0.09f);
            spokeB.transform.localScale = new Vector3(0.12f, 1.0f, 0.06f);
            Object.DestroyImmediate(spokeB.GetComponent<Collider>());
            spokeB.GetComponent<Renderer>().sharedMaterial = UnlitMat(new Color(0.24f, 0.18f, 0.14f));

            var hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hub.transform.SetParent(wheelVis.transform, false);
            hub.transform.localPosition = new Vector3(0f, 0f, -0.14f);
            hub.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            hub.transform.localScale = new Vector3(0.28f, 0.08f, 0.28f);
            Object.DestroyImmediate(hub.GetComponent<Collider>());
            hub.GetComponent<Renderer>().sharedMaterial = UnlitMat(new Color(0.96f, 0.90f, 0.78f));

            ChewableTrigger wedge = null;
            if (withJamWedge)
            {
                var wedgeGo = new GameObject("JamWedge");
                int chewLayer = LayerMask.NameToLayer("ChewTarget");
                if (chewLayer >= 0) wedgeGo.layer = chewLayer;
                wedgeGo.transform.SetParent(go.transform, false);
                wedgeGo.transform.localPosition = new Vector3(-0.45f, 0f, 0f);
                var wCol = wedgeGo.AddComponent<BoxCollider2D>();
                wCol.isTrigger = true;
                wCol.size = new Vector2(0.35f, 0.35f);
                wedge = wedgeGo.AddComponent<ChewableTrigger>();

                var wVis = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wVis.transform.SetParent(wedgeGo.transform, false);
                wVis.transform.localScale = new Vector3(0.28f, 0.28f, 0.35f);
                Object.DestroyImmediate(wVis.GetComponent<Collider>());
                wVis.GetComponent<Renderer>().sharedMaterial = UnlitMat(new Color(0.79f, 0.59f, 0.36f));
            }

            var wheel = go.AddComponent<ExerciseWheel>();
            var so = new SerializedObject(wheel);
            so.FindProperty("_targetGate").objectReferenceValue = gate;
            so.FindProperty("_wheelVisual").objectReferenceValue = wheelVis.transform;
            so.FindProperty("_jamWedge").objectReferenceValue = wedge;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddWaterBottlePuzzle(string name, Vector3 pos, CardboardGrid grid, Vector2 soakSize)
        {
            var go = new GameObject(name);
            go.transform.position = pos;

            var soaker = go.AddComponent<WaterSoaker>();
            soaker.Configure(grid, soakSize, new Vector2(0.4f, -1.0f));

            var bottle = go.AddComponent<WaterBottle>();
            bottle.Configure(soaker, -75f, 0.45f);

            var vis = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            vis.transform.SetParent(go.transform, false);
            vis.transform.localScale = new Vector3(0.35f, 0.45f, 0.35f);
            Object.DestroyImmediate(vis.GetComponent<Collider>());
            vis.GetComponent<Renderer>().sharedMaterial = UnlitMat(new Color(0.35f, 0.65f, 0.92f));

            var cradleGo = new GameObject("BottleCradle");
            int chewLayer = LayerMask.NameToLayer("ChewTarget");
            if (chewLayer >= 0) cradleGo.layer = chewLayer;
            cradleGo.transform.SetParent(go.transform, false);
            cradleGo.transform.localPosition = new Vector3(0f, -0.45f, 0f);
            var cCol = cradleGo.AddComponent<BoxCollider2D>();
            cCol.isTrigger = true;
            cCol.size = new Vector2(0.4f, 0.3f);
            var trigger = cradleGo.AddComponent<ChewableTrigger>();
            UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(
                GetUnityEvent(trigger), bottle.Tip);
        }

        private static UnityEngine.Events.UnityEvent GetUnityEvent(ChewableTrigger trigger)
        {
            var field = typeof(ChewableTrigger).GetField("_onChewCompleted",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var ev = field?.GetValue(trigger) as UnityEngine.Events.UnityEvent;
            if (ev == null)
            {
                ev = new UnityEngine.Events.UnityEvent();
                field?.SetValue(trigger, ev);
            }

            return ev;
        }

        private static void AddCatPawHazard(string name, Vector3 pos, LevelController ctrl)
        {
            var go = new GameObject(name);
            int hazardLayer = LayerMask.NameToLayer("Hazard");
            if (hazardLayer >= 0) go.layer = hazardLayer;
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.0f, 1.8f);

            var pawVis = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            pawVis.name = "PawVisual";
            pawVis.transform.SetParent(go.transform, false);
            pawVis.transform.localScale = new Vector3(0.55f, 0.8f, 0.4f);
            Object.DestroyImmediate(pawVis.GetComponent<Collider>());
            pawVis.GetComponent<Renderer>().sharedMaterial = UnlitMat(new Color(0.82f, 0.42f, 0.22f));

            var paw = go.AddComponent<CatPawHazard>();
            var so = new SerializedObject(paw);
            so.FindProperty("_levelController").objectReferenceValue = ctrl;
            so.FindProperty("_pawVisual").objectReferenceValue = pawVis.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material UnlitMat(Color color)
        {
            return new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")) { color = color };
        }

        private static void BuildHud(PlayerChewer chewer, string title)
        {
            var canvasGo = new GameObject("HUD_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Text titleText = MakeText(canvasGo.transform, "TitleText", font, title, 34, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(560f, 50f), new Color32(0xF8, 0xEF, 0xDF, 0xFF));
            Text seedText = MakeText(canvasGo.transform, "SeedText", font, "Seeds: 0 / 3", 32, TextAnchor.UpperRight,
                new Vector2(1f, 1f), new Vector2(-40f, -30f), new Vector2(360f, 50f), new Color32(0xF2, 0xC1, 0x4E, 0xFF));
            Text captionText = MakeText(canvasGo.transform, "CaptionText", font, "", 28, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(760f, 44f), new Color32(0xF8, 0xEF, 0xDF, 0xFF));
            Text promptText = MakeText(canvasGo.transform, "PromptText", font, "Scurry with [WASD / arrows]  •  Hold [J / Click] to chew!", 28, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0f), new Vector2(0f, 95f), new Vector2(1100f, 48f), new Color32(0xF8, 0xEF, 0xDF, 0xFF));
            MakeText(canvasGo.transform, "ControlsStrip", font, "WASD / Arrows: Scurry   |   J / Click: Chew   |   Space: Hop   |   E: Interact   |   R: Reset   |   Esc: Pause", 20, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(1200f, 36f), new Color(0.95f, 0.90f, 0.82f, 0.65f));

            var barRoot = new GameObject("ChewBarRoot");
            barRoot.transform.SetParent(canvasGo.transform, false);
            var barRt = barRoot.AddComponent<RectTransform>();
            barRt.anchorMin = barRt.anchorMax = new Vector2(0.5f, 0f);
            barRt.anchoredPosition = new Vector2(0f, 150f);
            barRt.sizeDelta = new Vector2(280f, 22f);
            barRoot.AddComponent<Image>().color = new Color(0.18f, 0.13f, 0.10f, 0.85f);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(barRoot.transform, false);
            var fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(3f, 3f);
            fillRt.offsetMax = new Vector2(-3f, -3f);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = new Color32(0xE8, 0x9B, 0x3C, 0xFF);
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 0f;
            barRoot.SetActive(false);

            var bannerGo = new GameObject("CompleteBanner");
            bannerGo.transform.SetParent(canvasGo.transform, false);
            var bannerRt = bannerGo.AddComponent<RectTransform>();
            bannerRt.anchorMin = bannerRt.anchorMax = new Vector2(0.5f, 0.5f);
            bannerRt.sizeDelta = new Vector2(640f, 160f);
            bannerGo.AddComponent<Image>().color = new Color(0.18f, 0.13f, 0.10f, 0.92f);
            MakeText(bannerGo.transform, "BannerLabel", font, "LEVEL COMPLETE!\nKittu escaped!", 38, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 130f), new Color32(0xF2, 0xC1, 0x4E, 0xFF));
            bannerGo.SetActive(false);

            canvasGo.AddComponent<MinimalHudView>().Configure(titleText, seedText, promptText, captionText, fillImg, barRoot, bannerGo, chewer, title);
        }

        private static Text MakeText(Transform parent, string name, Font font, string content, int size, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 dims, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = dims;
            var t = go.AddComponent<Text>();
            t.font = font;
            t.text = content;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;
            return t;
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
