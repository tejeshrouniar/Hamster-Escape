using System.IO;
using HamsterEscape.Core;
using HamsterEscape.Data;
using HamsterEscape.Interaction;
using HamsterEscape.Level;
using HamsterEscape.Player;
using HamsterEscape.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HamsterEscape.Editor
{
    /// <summary>
    /// One-click playable Level 1 vertical slice builder (T-207).
    /// Creates Level_01_TheBox.unity with AppRoot, InputReader, CameraFollow2D, Kittu,
    /// CardboardGrid, 3 seeds, checkpoint, exit, hint triggers, kill line, and HUD.
    /// </summary>
    public static class Level01Builder
    {
        private const string ScenesFolder = "Assets/_Project/Scenes/Levels";
        private const string ScenePath = ScenesFolder + "/Level_01_TheBox.unity";
        private const string MaterialsDir = "Assets/_Project/Art/Materials";
        private const string InputActionsPath = "Assets/_Project/Input/HamsterControls.inputactions";
        private const string PipFbxPath = "Assets/_Project/Art/Characters/Hamster/Models/SM_Hamster_Pip.fbx";
        private const string TileFbxPath = "Assets/_Project/Art/Environment/Cardboard/Models/SM_CardboardBox_Single.fbx";

        [MenuItem("Hamster Escape/Build Playable Level 1 (Vertical Slice)")]
        public static void Build()
        {
            DefaultAssetsCreator.CreateAll();
            EnsureFolder(ScenesFolder);

            GameConfig gameConfig = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            PlayerConfig playerConfig = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset") != null
                ? AssetDatabase.LoadAssetAtPath<PlayerConfig>("Assets/_Project/Data/Config/PlayerConfig.asset")
                : null;
            CameraConfig cameraConfig = AssetDatabase.LoadAssetAtPath<CameraConfig>("Assets/_Project/Data/Config/CameraConfig.asset");
            LevelDefinition levelDef = AssetDatabase.LoadAssetAtPath<LevelDefinition>("Assets/_Project/Data/Levels/Level_01_TheBox.asset");
            InputActionAsset inputAsset = LoadInputActionAsset(InputActionsPath);

            Material matNormal = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/MAT_Cardboard_Normal.mat");
            Material matWet = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/MAT_Cardboard_Wet.mat");
            Material matTaped = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/MAT_Cardboard_Taped.mat");
            Material matReinforced = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/MAT_Cardboard_Reinforced.mat");
            Material matPip = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/MAT_Hamster_Pip.mat");
            GameObject tileFbx = AssetDatabase.LoadAssetAtPath<GameObject>(TileFbxPath);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SetActiveScene(scene);

            // 1. AppRoot (GameManager + InputReader + SceneLoader).
            var appRoot = new GameObject("AppRoot");
            var inputReader = appRoot.AddComponent<InputReader>();
            var sceneLoader = appRoot.AddComponent<SceneLoader>();
            var gameManager = appRoot.AddComponent<GameManager>();

            if (inputAsset != null)
            {
                inputReader.SetActionsAsset(inputAsset);
                var inputSo = new SerializedObject(inputReader);
                inputSo.FindProperty("_actionsAsset").objectReferenceValue = inputAsset;
                inputSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(inputReader);
                Debug.Log("[Level01Builder] Wired InputActionAsset: " + inputAsset.name);
            }
            else
            {
                Debug.Log("[Level01Builder] Using InputReader's built-in runtime InputActionAsset (HamsterControls.inputactions not loaded by importer).");
            }

            var gmSo = new SerializedObject(gameManager);
            gmSo.FindProperty("_gameConfig").objectReferenceValue = gameConfig;
            gmSo.FindProperty("_input").objectReferenceValue = inputReader;
            gmSo.FindProperty("_sceneLoader").objectReferenceValue = sceneLoader;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            // 2. EventSystem with Input System UI module.
            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            var uiModule = eventSystemGo.AddComponent<InputSystemUIInputModule>();
            if (inputAsset != null)
            {
                uiModule.actionsAsset = inputAsset;
            }

            // 3. Top-down 3D cardboard enclosure maze (0.5 unit cells, 22 wide x 10 tall = 11.0 x 5.0 units).
            //    '.' = open floor, 'N' = Normal chewable cardboard wall, 'A' = Peelable tape seam, 'R' = Outer box wall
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

            var gridGo = new GameObject("CardboardGrid");
            var grid = gridGo.AddComponent<CardboardGrid>();
            grid.Configure(pattern, matNormal, matWet, matTaped, matReinforced, tapePeelable: true);

            // Cozy kraft-paper bedding floor directly underneath the maze (z = +0.48).
            var backWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backWall.name = "EnclosureFloor";
            backWall.transform.position = new Vector3(5.5f, 2.5f, 0.55f);
            backWall.transform.localScale = new Vector3(11.4f, 5.4f, 0.25f);
            Object.DestroyImmediate(backWall.GetComponent<Collider>());
            if (matNormal != null)
            {
                Material floorMat = new Material(matNormal);
                if (floorMat.HasProperty("_BaseColor"))
                {
                    floorMat.SetColor("_BaseColor", new Color(0.58f, 0.45f, 0.30f));
                }

                backWall.GetComponent<Renderer>().sharedMaterial = floorMat;
            }

            // Set tile visual prefab if available via serialized field.
            var gridSo = new SerializedObject(grid);
            if (tileFbx != null)
            {
                // Leave null to use clean scaled cubes for crisp collision alignment during vertical slice.
                gridSo.FindProperty("_tileVisualPrefab").objectReferenceValue = null;
            }
            gridSo.ApplyModifiedPropertiesWithoutUndo();

            // 4. Player (Kittu).
            var playerGo = new GameObject("Kittu");
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0)
            {
                playerGo.layer = playerLayer;
            }

            playerGo.tag = "Player";
            // Spawn cleanly in the center of the opening room (col 2, row 4).
            playerGo.transform.position = new Vector3(1.25f, 2.5f, 0f);

            var rb = playerGo.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            var col = playerGo.AddComponent<BoxCollider2D>();
            col.size = playerConfig != null ? playerConfig.ColliderSize : new Vector2(0.34f, 0.38f);

            var visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(playerGo.transform, false);
            visualRoot.transform.localPosition = Vector3.zero;

            var sg = visualRoot.AddComponent<SortingGroup>();
            sg.sortingLayerName = "Gameplay";
            sg.sortingOrder = 50;

            GameObject pipFbx = AssetDatabase.LoadAssetAtPath<GameObject>(PipFbxPath);
            if (pipFbx != null)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(pipFbx, visualRoot.transform);
                model.name = "KittuMesh";
                model.transform.localPosition = Vector3.zero;
                // Overhead pet-hamster orientation: back toward camera (-Z), paws on floor (+Z), nose facing right (+X).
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

                // Rest Kittu's paws cleanly against the bedding floor plane (z = +0.42).
                if (renderers.Length > 0)
                {
                    Bounds b = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++)
                    {
                        b.Encapsulate(renderers[i].bounds);
                    }

                    float floorPlaneZ = 0.42f;
                    model.transform.position += new Vector3(0f, 0f, floorPlaneZ - b.max.z);
                }
            }
            else
            {
                GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                fallback.transform.SetParent(visualRoot.transform, false);
                fallback.transform.localScale = new Vector3(0.32f, 0.22f, 0.32f);
                Object.DestroyImmediate(fallback.GetComponent<Collider>());
                if (matPip != null)
                {
                    fallback.GetComponent<Renderer>().sharedMaterial = matPip;
                }
            }

            var controller = playerGo.AddComponent<PlayerController>();
            controller.SetTopDownMode(true);
            controller.SetConfig(playerConfig);
            var ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("_visualRoot").objectReferenceValue = visualRoot.transform;
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            var animator = playerGo.AddComponent<ProceduralHamsterAnimator>();
            animator.SetTarget(controller, visualRoot.transform, baseYawOffset: 0f);

            var chewer = playerGo.AddComponent<PlayerChewer>();
            chewer.SetConfig(playerConfig);
            var chewerSo = new SerializedObject(chewer);
            chewerSo.FindProperty("_animator").objectReferenceValue = animator;
            chewerSo.ApplyModifiedPropertiesWithoutUndo();

            playerGo.AddComponent<PlayerRespawner>();

            // 5. Overhead 3D "human watching pet hamster from above" camera.
            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = 38f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.14f, 0.19f, 1f);
            camGo.transform.position = new Vector3(1.25f, -1.1f, -6.2f);
            camGo.transform.rotation = Quaternion.Euler(-30f, 0f, 0f);
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderShadows = false;

            var camFollow = camGo.AddComponent<CameraFollow2D>();
            camFollow.SetTarget(playerGo.transform, controller, cameraConfig);
            camFollow.SetBounds(new Rect(0f, 0f, 11f, 5f));

            // 6. 2D Lights.
            var globalLightGo = new GameObject("GlobalLight2D");
            var globalLight = globalLightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 0.9f;
            globalLight.color = new Color(1f, 0.95f, 0.85f);

            // 7. LevelController.
            var levelCtrlGo = new GameObject("LevelController");
            var levelCtrl = levelCtrlGo.AddComponent<LevelController>();
            levelCtrl.Configure(levelDef, controller, chewer, camFollow);

            // 8. Seeds (3), Checkpoint (1), Exit (1), HintTriggers, KillLine.
            SpawnSeed("Seed_1", new Vector3(4.5f, 3.9f, 0f), levelCtrl);
            SpawnSeed("Seed_2", new Vector3(7.0f, 1.2f, 0f), levelCtrl);
            SpawnSeed("Seed_3", new Vector3(9.2f, 4.1f, 0f), levelCtrl);

            SpawnTrigger<Checkpoint>("Checkpoint_1", new Vector3(4.5f, 2.5f, 0f), new Vector2(0.8f, 0.8f), "Trigger");
            var exitGo = SpawnTrigger<LevelExit>("LevelExit", new Vector3(9.8f, 2.5f, 0f), new Vector2(0.8f, 1.2f), "Trigger");
            exitGo.GetComponent<LevelExit>().SetController(levelCtrl);

            // Add a visible glowing arch on the Exit.
            GameObject exitMarker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            exitMarker.name = "ExitDoorVisual";
            exitMarker.transform.SetParent(exitGo.transform, false);
            exitMarker.transform.localScale = new Vector3(0.6f, 1.1f, 0.15f);
            Object.DestroyImmediate(exitMarker.GetComponent<Collider>());
            var exitMat = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"))
            {
                color = new Color(0.35f, 0.85f, 0.45f, 0.85f)
            };
            exitMarker.GetComponent<Renderer>().sharedMaterial = exitMat;

            SpawnHint("Hint_Move", new Vector3(1.0f, 1.0f, 0f), "Move with {Move}  •  Jump with {Jump}", false);
            SpawnHint("Hint_Chew", new Vector3(2.5f, 1.0f, 0f), "Hold {Chew} to chew through cardboard!", false);
            SpawnHint("Hint_Tape", new Vector3(6.6f, 1.0f, 0f), "Taped seam! Hold {Chew} to peel the tape.", false);

            var killLineGo = SpawnTrigger<KillLine>("KillLine", new Vector3(5.5f, -3.5f, 0f), new Vector2(30f, 1f), "Hazard");
            killLineGo.GetComponent<BoxCollider2D>().isTrigger = true;

            // 9. Minimal HUD Canvas (works immediately with built-in fonts).
            BuildMinimalHud(chewer, levelDef != null ? levelDef.DisplayTitle : "The Box");

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Level01Builder] Playable Level 1 created and opened at " + ScenePath + ". Press Play!");
        }

        private static void SpawnSeed(string name, Vector3 pos, LevelController levelCtrl)
        {
            var go = new GameObject(name);
            int pickupLayer = LayerMask.NameToLayer("Pickup");
            if (pickupLayer >= 0)
            {
                go.layer = pickupLayer;
            }

            go.transform.position = pos;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.25f;

            var visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            visual.name = "SeedVisual";
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = new Vector3(0.22f, 0.30f, 0.16f);
            Object.DestroyImmediate(visual.GetComponent<Collider>());

            var mat = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"))
            {
                color = new Color32(0xF2, 0xC1, 0x4E, 0xFF)
            };
            visual.GetComponent<Renderer>().sharedMaterial = mat;

            var sg = visual.AddComponent<SortingGroup>();
            sg.sortingLayerName = "Gameplay";
            sg.sortingOrder = 40;

            var seed = go.AddComponent<SunflowerSeed>();
            seed.SetController(levelCtrl);
        }

        private static GameObject SpawnTrigger<T>(string name, Vector3 pos, Vector2 size, string layerName) where T : Component
        {
            var go = new GameObject(name);
            int layer = LayerMask.NameToLayer(layerName);
            if (layer >= 0)
            {
                go.layer = layer;
            }

            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = size;
            go.AddComponent<T>();
            return go;
        }

        private static void SpawnHint(string name, Vector3 pos, string template, bool showOnce)
        {
            GameObject go = SpawnTrigger<HintTrigger>(name, pos, new Vector2(1.4f, 2.0f), "Trigger");
            go.GetComponent<HintTrigger>().Configure(template, showOnce);
        }

        private static void BuildMinimalHud(PlayerChewer chewer, string title)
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

            // Top-left title.
            Text titleText = CreateText(canvasGo.transform, "TitleText", font, title, 34, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(520f, 50f),
                new Color32(0xF8, 0xEF, 0xDF, 0xFF));

            // Top-right seeds counter.
            Text seedText = CreateText(canvasGo.transform, "SeedText", font, "Seeds: 0 / 3", 32, TextAnchor.UpperRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -30f), new Vector2(360f, 50f),
                new Color32(0xF2, 0xC1, 0x4E, 0xFF));

            // Center-top caption.
            Text captionText = CreateText(canvasGo.transform, "CaptionText", font, "", 28, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -95f), new Vector2(700f, 44f),
                new Color32(0xE8, 0x9B, 0x3C, 0xFF));

            // Bottom-center contextual prompt.
            Text promptText = CreateText(canvasGo.transform, "PromptText", font, "Scurry with [WASD / arrows]  •  Hold [J / Click] to chew!", 28, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 95f), new Vector2(1100f, 48f),
                new Color32(0xF8, 0xEF, 0xDF, 0xFF));

            // Bottom controls strip (always visible).
            CreateText(canvasGo.transform, "ControlsStrip", font, "WASD / Arrows: Scurry   |   J / Left Click: Chew   |   Space: Hop   |   E: Interact   |   Esc: Pause", 20, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(1200f, 36f),
                new Color(0.95f, 0.90f, 0.82f, 0.65f));

            // Chew progress bar.
            var barRoot = new GameObject("ChewBarRoot");
            barRoot.transform.SetParent(canvasGo.transform, false);
            var barRt = barRoot.AddComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.5f, 0f);
            barRt.anchorMax = new Vector2(0.5f, 0f);
            barRt.anchoredPosition = new Vector2(0f, 150f);
            barRt.sizeDelta = new Vector2(280f, 22f);
            var barBg = barRoot.AddComponent<Image>();
            barBg.color = new Color(0.18f, 0.13f, 0.10f, 0.85f);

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

            // Level complete banner.
            var bannerGo = new GameObject("CompleteBanner");
            bannerGo.transform.SetParent(canvasGo.transform, false);
            var bannerRt = bannerGo.AddComponent<RectTransform>();
            bannerRt.anchorMin = new Vector2(0.5f, 0.5f);
            bannerRt.anchorMax = new Vector2(0.5f, 0.5f);
            bannerRt.sizeDelta = new Vector2(640f, 160f);
            var bannerImg = bannerGo.AddComponent<Image>();
            bannerImg.color = new Color(0.18f, 0.13f, 0.10f, 0.92f);
            CreateText(bannerGo.transform, "BannerLabel", font, "LEVEL COMPLETE!\nKittu escaped the box!", 38, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 130f),
                new Color32(0xF2, 0xC1, 0x4E, 0xFF));
            bannerGo.SetActive(false);

            var hud = canvasGo.AddComponent<MinimalHudView>();
            hud.Configure(titleText, seedText, promptText, captionText, fillImg, barRoot, bannerGo, chewer, title);
        }

        private static Text CreateText(
            Transform parent,
            string name,
            Font font,
            string content,
            int fontSize,
            TextAnchor align,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPos,
            Vector2 size,
            Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(anchorMin.x, anchorMin.y);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var text = go.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = align;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        private static InputActionAsset LoadInputActionAsset(string assetPath)
        {
            InputActionAsset asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(assetPath);
            if (asset != null)
            {
                return asset;
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(assetPath);
            if (asset != null)
            {
                return asset;
            }

            Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is InputActionAsset found)
                {
                    return found;
                }
            }

            return null;
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }
    }
}
