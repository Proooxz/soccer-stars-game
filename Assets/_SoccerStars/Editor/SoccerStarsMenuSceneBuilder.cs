#if UNITY_EDITOR
using System.IO;
using SoccerStars.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SoccerStars.EditorTools
{
    public static class SoccerStarsMenuSceneBuilder
    {
        const string MenuScenePath = "Assets/_SoccerStars/Scenes/SoccerStars_Menu.unity";
        const string ModeScenePath = "Assets/_SoccerStars/Scenes/SoccerStars_ModeSelect.unity";
        const string RankingScenePath = "Assets/_SoccerStars/Scenes/SoccerStars_Ranking.unity";
        const string GameplayScenePath = "Assets/Scenes/SampleScene.unity";

        const string MenuSceneName = "SoccerStars_Menu";
        const string ModeSceneName = "SoccerStars_ModeSelect";
        const string RankingSceneName = "SoccerStars_Ranking";
        const string GameplaySceneName = "SampleScene";

        static readonly Vector2 ReferenceResolution = new(1365f, 768f);

        [MenuItem("Soccer Stars/Build Menu Scenes", false, 6)]
        public static void BuildMenuScenes()
        {
            Directory.CreateDirectory("Assets/_SoccerStars/Scenes");
            AssetDatabase.Refresh();
            SoccerStarsArtImport.ConfigureAll();

            BuildMainMenu();
            BuildModeSelect();
            BuildRanking();
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Soccer Stars: menu scenes created and added to Build Settings.");
        }

        static Font BuiltinFont() => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        static Scene NewMenuScene(string sceneName, out Transform canvasRoot, out Text toastText)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.1f, 0.16f);
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.transform.position = new Vector3(0f, 0f, -10f);

            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();

            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<GraphicRaycaster>();
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;
            canvasRoot = canvasGo.transform;

            AddBackground(canvasRoot);
            toastText = AddToast(canvasRoot);
            scene.name = sceneName;
            return scene;
        }

        static void BuildMainMenu()
        {
            var scene = NewMenuScene(MenuSceneName, out var canvas, out _);
            AddLogo(canvas, new Vector2(0f, -42f), new Vector2(650f, 230f));

            AddMenuButton(canvas, "PlayButton", "JOGAR", ">   ", "   o", new Color(0.28f, 0.78f, 0.25f), new Vector2(0f, -84f), MenuButtonAction.MenuAction.LoadScene, ModeSceneName, null);
            AddMenuButton(canvas, "RankingButton", "RANKING", "", "  1 2 3", new Color(0.22f, 0.58f, 0.92f), new Vector2(0f, -198f), MenuButtonAction.MenuAction.LoadScene, RankingSceneName, null);
            AddMenuButton(canvas, "ExitButton", "SAIR", "", "  X", new Color(0.9f, 0.23f, 0.22f), new Vector2(0f, -312f), MenuButtonAction.MenuAction.QuitGame, "", null);

            EditorSceneManager.SaveScene(scene, MenuScenePath);
        }

        static void BuildModeSelect()
        {
            var scene = NewMenuScene(ModeSceneName, out var canvas, out var toast);
            AddLogo(canvas, new Vector2(0f, -50f), new Vector2(630f, 220f));

            AddMenuButton(canvas, "OfflineButton", "OFFLINE", "[ ]", "PAD", new Color(0.28f, 0.78f, 0.25f), new Vector2(0f, -112f), MenuButtonAction.MenuAction.LoadScene, GameplaySceneName, null);
            AddMenuButton(canvas, "MultiplayerButton", "MULTIPLAYER", "NET", "", new Color(0.22f, 0.58f, 0.92f), new Vector2(0f, -226f), MenuButtonAction.MenuAction.ShowMessage, "", toast);
            AddSmallButton(canvas, "BackButton", "VOLTAR", new Vector2(0f, -336f), MenuButtonAction.MenuAction.LoadScene, MenuSceneName);

            EditorSceneManager.SaveScene(scene, ModeScenePath);
        }

        static void BuildRanking()
        {
            var scene = NewMenuScene(RankingSceneName, out var canvas, out _);
            AddLogo(canvas, new Vector2(0f, -28f), new Vector2(470f, 150f));
            AddRankingPanel(canvas);
            AddSmallButton(canvas, "BackButton", "VOLTAR", new Vector2(0f, -338f), MenuButtonAction.MenuAction.LoadScene, MenuSceneName);

            EditorSceneManager.SaveScene(scene, RankingScenePath);
        }

        static void AddBackground(Transform parent)
        {
            var bg = LoadSprite("Assets/_SoccerStars/Art/PixelPack/CampoTorcida.png")
                ?? LoadSprite("Assets/_SoccerStars/Art/ImportedWhatsApp/SoccerStars_Backdrop.jpeg");
            var bgImage = AddImage(parent, "StadiumBackground", bg, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bgImage.preserveAspect = false;

            AddImage(parent, "BlueNightOverlay", null, new Color(0.03f, 0.05f, 0.13f, 0.42f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            AddImage(parent, "VignetteOverlay", null, new Color(0f, 0f, 0f, 0.18f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }

        static void AddLogo(Transform parent, Vector2 anchoredPosition, Vector2 size)
        {
            var logo = LoadSprite("Assets/_SoccerStars/Art/PixelPack/LogoSoccerStars.png");
            if (logo == null)
            {
                AddText(parent, "LogoText", "SOCCER STARS", 92, TextAnchor.MiddleCenter, Color.white, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), anchoredPosition, size);
                return;
            }

            var image = AddImage(parent, "Logo", logo, Color.white, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), anchoredPosition, size);
            image.preserveAspect = true;
        }

        static Text AddToast(Transform parent)
        {
            var text = AddText(parent, "MessageText", "", 32, TextAnchor.MiddleCenter, Color.white, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 82f), new Vector2(720f, 58f));
            text.gameObject.SetActive(false);
            var bg = AddImage(parent, "MessageBackground", null, new Color(0f, 0f, 0f, 0.55f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 82f), new Vector2(760f, 70f));
            bg.transform.SetSiblingIndex(text.transform.GetSiblingIndex());
            bg.gameObject.SetActive(false);
            return text;
        }

        static Button AddMenuButton(Transform parent, string name, string label, string leftIcon, string rightIcon, Color color, Vector2 anchoredPosition, MenuButtonAction.MenuAction action, string sceneName, Text toast)
        {
            var button = CreateButtonRoot(parent, name, color, anchoredPosition, new Vector2(420f, 88f), action, sceneName, toast);
            AddText(button.transform, "LeftIcon", leftIcon, 34, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(62f, 0f), new Vector2(105f, 64f));
            AddText(button.transform, "Label", label, 48, TextAnchor.MiddleCenter, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            AddText(button.transform, "RightIcon", rightIcon, 26, TextAnchor.MiddleCenter, Color.white, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-62f, 0f), new Vector2(120f, 64f));
            return button;
        }

        static Button AddSmallButton(Transform parent, string name, string label, Vector2 anchoredPosition, MenuButtonAction.MenuAction action, string sceneName)
        {
            var button = CreateButtonRoot(parent, name, new Color(0.42f, 0.82f, 0.28f), anchoredPosition, new Vector2(250f, 78f), action, sceneName, null);
            AddText(button.transform, "Label", label, 42, TextAnchor.MiddleCenter, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return button;
        }

        static Button CreateButtonRoot(Transform parent, string name, Color color, Vector2 anchoredPosition, Vector2 size, MenuButtonAction.MenuAction action, string sceneName, Text toast)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = size;

            var shadow = AddImage(parent, $"{name}_Shadow", null, new Color(0f, 0f, 0f, 0.48f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPosition + new Vector2(0f, -8f), size + new Vector2(12f, 8f));
            shadow.transform.SetSiblingIndex(go.transform.GetSiblingIndex());

            var image = go.AddComponent<Image>();
            image.color = color;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.04f, 0.18f, 0.2f, 1f);
            outline.effectDistance = new Vector2(5f, -5f);

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            var selectedTint = new Color(1.15f, 1.15f, 1.15f, 1f);
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = selectedTint,
                pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f),
                selectedColor = selectedTint,
                disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.7f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f
            };

            var actionComponent = go.AddComponent<MenuButtonAction>();
            actionComponent.action = action;
            actionComponent.sceneName = sceneName;
            actionComponent.messageText = toast;
            actionComponent.message = "MULTIPLAYER EM BREVE";
            return button;
        }

        static void AddRankingPanel(Transform parent)
        {
            var panel = AddImage(parent, "RankingPanel", null, new Color(0.78f, 0.93f, 0.96f, 0.94f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -28f), new Vector2(820f, 500f));
            var panelRt = (RectTransform)panel.transform;
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.1f, 0.28f, 0.36f, 1f);
            outline.effectDistance = new Vector2(6f, -6f);

            AddImage(panelRt, "Header", null, new Color(0.45f, 0.72f, 0.8f, 1f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -34f), new Vector2(0f, 68f));
            AddText(panelRt, "RankingHeader", "RANKING", 34, TextAnchor.MiddleLeft, Color.white, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(44f, -34f), new Vector2(360f, 60f));
            AddText(panelRt, "TrophiesHeader", "TROFEUS", 34, TextAnchor.MiddleRight, Color.white, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(-52f, -34f), new Vector2(360f, 60f));

            var names = new[] { "DANIEL", "CR7", "MESSI", "NEYMAR", "MBAPPE", "MODRIC", "RONALDO", "KAKA", "HAALAND", "VINICIUS", "PEDRI", "LOCAL BOT" };
            var trophies = new[] { 24, 21, 19, 15, 13, 10, 8, 7, 5, 4, 2, 1 };
            const float rowTop = -86f;
            const float rowHeight = 31f;
            for (var i = 0; i < names.Length; i++)
            {
                var y = rowTop - i * rowHeight;
                AddImage(panelRt, $"Row_{i:00}", null, i % 2 == 0 ? new Color(1f, 1f, 1f, 0.64f) : new Color(0.86f, 0.98f, 1f, 0.64f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(-18f, y), new Vector2(-72f, 24f));
                AddText(panelRt, $"Name_{i:00}", $"{i + 1}. {names[i]}", 23, TextAnchor.MiddleLeft, new Color(0.08f, 0.22f, 0.28f), new Vector2(0f, 1f), new Vector2(0.68f, 1f), new Vector2(42f, y), new Vector2(500f, 24f));
                AddText(panelRt, $"Trophy_{i:00}", trophies[i].ToString(), 23, TextAnchor.MiddleRight, new Color(0.08f, 0.22f, 0.28f), new Vector2(0.68f, 1f), new Vector2(1f, 1f), new Vector2(-78f, y), new Vector2(220f, 24f));
            }

            AddImage(panelRt, "ScrollbarTrack", null, new Color(0.11f, 0.33f, 0.42f, 1f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-26f, -34f), new Vector2(20f, -98f));
            AddImage(panelRt, "ScrollbarHandle", null, new Color(0.68f, 0.9f, 0.98f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-26f, -166f), new Vector2(15f, 165f));
        }

        static Image AddImage(Transform parent, string name, Sprite sprite, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = sizeDelta;
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            return image;
        }

        static Text AddText(Transform parent, string name, string value, int size, TextAnchor alignment, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = sizeDelta;
            var text = go.AddComponent<Text>();
            text.font = BuiltinFont();
            text.text = value;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = alignment;
            text.color = color;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(12, size - 16);
            text.resizeTextMaxSize = size;
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.72f);
            shadow.effectDistance = new Vector2(3f, -3f);
            return text;
        }

        static void UpdateBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(ModeScenePath, true),
                new EditorBuildSettingsScene(RankingScenePath, true),
                new EditorBuildSettingsScene(GameplayScenePath, true)
            };
        }
    }
}
#endif
