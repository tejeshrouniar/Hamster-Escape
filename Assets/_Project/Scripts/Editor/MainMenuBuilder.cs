using HamsterEscape.Core;
using HamsterEscape.Data;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HamsterEscape.Editor
{
    /// <summary>
    /// One-click Main Menu scene builder (T-501). Creates Assets/_Project/Scenes/MainMenu.unity
    /// with AppRoot, EventSystem, Title, Play/Continue, and Quit buttons wired to GameManager.
    /// </summary>
    public static class MainMenuBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/MainMenu.unity";

        [MenuItem("Hamster Escape/Build Main Menu Scene")]
        public static void BuildMainMenu()
        {
            DefaultAssetsCreator.CreateAll();
            GameConfig gameConfig = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SetActiveScene(scene);

            var appRoot = new GameObject("AppRoot");
            var inputReader = appRoot.AddComponent<InputReader>();
            var sceneLoader = appRoot.AddComponent<SceneLoader>();
            var gameManager = appRoot.AddComponent<GameManager>();
            var gmSo = new SerializedObject(gameManager);
            gmSo.FindProperty("_gameConfig").objectReferenceValue = gameConfig;
            gmSo.FindProperty("_input").objectReferenceValue = inputReader;
            gmSo.FindProperty("_sceneLoader").objectReferenceValue = sceneLoader;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x2E, 0x22, 0x1B, 0xFF);

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            var canvasGo = new GameObject("MainMenu_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            CreateLabel(canvasGo.transform, "GameTitle", font, "HAMSTER ESCAPE", 76, new Vector2(0f, 170f), new Vector2(1000f, 110f), new Color32(0xF2, 0xC1, 0x4E, 0xFF));
            CreateLabel(canvasGo.transform, "Subtitle", font, "Help Kittu chew out of the box!", 34, new Vector2(0f, 85f), new Vector2(900f, 55f), new Color32(0xF8, 0xEF, 0xDF, 0xFF));

            Button playBtn = CreateButton(canvasGo.transform, "PlayButton", font, "PLAY", new Vector2(0f, -40f), new Vector2(360f, 84f), new Color32(0xE8, 0x9B, 0x3C, 0xFF));
            UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(playBtn.onClick, gameManager.ContinueGame);

            Button quitBtn = CreateButton(canvasGo.transform, "QuitButton", font, "QUIT", new Vector2(0f, -150f), new Vector2(360f, 70f), new Color32(0xC9, 0x9F, 0x6E, 0xFF));
#if UNITY_ANDROID || UNITY_IOS
            quitBtn.gameObject.SetActive(false);
#else
            UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(quitBtn.onClick, Application.Quit);
#endif

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MainMenuBuilder] Built MainMenu at " + ScenePath);
        }

        private static void CreateLabel(Transform parent, string name, Font font, string text, int size, Vector2 pos, Vector2 dims, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = dims;
            var t = go.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = color;
        }

        private static Button CreateButton(Transform parent, string name, Font font, string label, Vector2 pos, Vector2 dims, Color bgColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = dims;
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            CreateLabel(go.transform, "Label", font, label, 34, Vector2.zero, dims, new Color32(0x2E, 0x22, 0x1B, 0xFF));
            return btn;
        }
    }
}
