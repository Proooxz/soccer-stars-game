using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SoccerStars.UI
{
    [ExecuteAlways]
    public sealed class MenuSceneController : MonoBehaviour
    {
        public enum MenuScreen
        {
            Main,
            ModeSelect,
            Ranking
        }

        public MenuScreen screen;
        public Sprite background;
        public Sprite logo;
        public string menuSceneName = "SoccerStars_Menu";
        public string modeSceneName = "SoccerStars_ModeSelect";
        public string rankingSceneName = "SoccerStars_Ranking";
        public string gameplaySceneName = "SampleScene";
        public string lobbyMusicResource = "Audio/LobbyLoop";
        public string optionSelectResource = "Audio/OptionSelect";
        [Range(0f, 1f)] public float lobbyMusicVolume = 0.35f;
        [Range(0f, 1f)] public float optionSelectVolume = 0.75f;

        Transform _canvas;
        Text _messageText;
        GameObject _messagePanel;
        AudioClip _optionSelectClip;

        static readonly Vector2 ReferenceResolution = new(1408f, 768f);
        static AudioSource _lobbyMusicSource;
        bool _usingScreenArt;

        void OnEnable()
        {
            if (!Application.isPlaying)
                Build();
        }

        void Start()
        {
            if (Application.isPlaying)
                Build();
        }

        void Build()
        {
            ClearGeneratedUi();
            EnsureCamera();
            EnsureEventSystem();
            EnsureMenuAudio();
            CreateCanvas();
            AddBackground();

            switch (screen)
            {
                case MenuScreen.Main:
                    BuildMain();
                    break;
                case MenuScreen.ModeSelect:
                    BuildModeSelect();
                    break;
                case MenuScreen.Ranking:
                    BuildRanking();
                    break;
            }

            Canvas.ForceUpdateCanvases();
        }

        void ClearGeneratedUi()
        {
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                if (canvas != null && canvas.name == "MenuCanvas")
                    DisableAndDestroy(canvas.gameObject);
            }

            foreach (var rt in FindObjectsByType<RectTransform>(FindObjectsInactive.Include))
            {
                if (rt == null || rt.GetComponentInParent<Canvas>() != null)
                    continue;
                if (IsOldGeneratedUiName(rt.name))
                    DisableAndDestroy(rt.gameObject);
            }
        }

        static bool IsOldGeneratedUiName(string objectName)
        {
            return objectName == "StadiumBackground"
                || objectName == "BlueOverlay"
                || objectName == "BottomFade"
                || objectName == "Logo"
                || objectName == "LogoText"
                || objectName == "RankingPanel"
                || objectName == "PlayButton"
                || objectName == "RankingButton"
                || objectName == "ExitButton"
                || objectName == "OfflineButton"
                || objectName == "MultiplayerButton"
                || objectName == "BackButton"
                || objectName.EndsWith("_Shadow", System.StringComparison.Ordinal);
        }

        static void DisableAndDestroy(GameObject go)
        {
            if (go == null)
                return;
            go.SetActive(false);
            if (Application.isPlaying)
                Destroy(go);
            else
                DestroyImmediate(go);
        }

        void EnsureCamera()
        {
            if (Camera.main != null)
                return;

            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.1f, 0.16f);
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            go.AddComponent<AudioListener>();
            go.transform.position = new Vector3(0f, 0f, -10f);
        }

        void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
                return;

            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        void CreateCanvas()
        {
            var go = new GameObject("MenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvas = go.transform;
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
            rt.localScale = Vector3.one;

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            canvas.overrideSorting = true;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;
        }

        void AddBackground()
        {
            var screenArt = ResolveScreenArt();
            _usingScreenArt = screenArt != null;

            var bg = AddImage(_canvas, "MenuArtwork", _usingScreenArt ? screenArt : background, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.preserveAspect = false;
            bg.raycastTarget = false;

            if (!_usingScreenArt)
            {
                AddImage(_canvas, "BlueOverlay", null, new Color(0.03f, 0.05f, 0.13f, 0.42f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).raycastTarget = false;
                AddImage(_canvas, "BottomFade", null, new Color(0f, 0f, 0f, 0.16f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).raycastTarget = false;
            }
        }

        void BuildMain()
        {
            if (_usingScreenArt)
            {
                AddHitButton("PlayHitbox", new Vector2(0f, -40f), new Vector2(440f, 100f), () => LoadScene(modeSceneName));
                AddHitButton("RankingHitbox", new Vector2(0f, -166f), new Vector2(440f, 100f), () => LoadScene(rankingSceneName));
                AddHitButton("ExitHitbox", new Vector2(0f, -292f), new Vector2(440f, 100f), QuitGame);
                return;
            }

            AddLogo(new Vector2(0f, -42f), new Vector2(650f, 230f));
            AddMenuButton("PlayButton", "JOGAR", ">   ", "   o", new Color(0.28f, 0.78f, 0.25f), new Vector2(0f, -84f), () => LoadScene(modeSceneName));
            AddMenuButton("RankingButton", "RANKING", "", "  1 2 3", new Color(0.22f, 0.58f, 0.92f), new Vector2(0f, -198f), () => LoadScene(rankingSceneName));
            AddMenuButton("ExitButton", "SAIR", "", "  X", new Color(0.9f, 0.23f, 0.22f), new Vector2(0f, -312f), QuitGame);
        }

        void BuildModeSelect()
        {
            if (_usingScreenArt)
            {
                AddMessageBox();
                AddHitButton("OfflineHitbox", new Vector2(0f, -42f), new Vector2(440f, 100f), () => LoadScene(gameplaySceneName));
                AddHitButton("MultiplayerHitbox", new Vector2(0f, -168f), new Vector2(440f, 100f), () => ShowMessage("MULTIPLAYER EM BREVE"));
                return;
            }

            AddLogo(new Vector2(0f, -50f), new Vector2(630f, 220f));
            AddMessageBox();
            AddMenuButton("OfflineButton", "OFFLINE", "[ ]", "PAD", new Color(0.28f, 0.78f, 0.25f), new Vector2(0f, -112f), () => LoadScene(gameplaySceneName));
            AddMenuButton("MultiplayerButton", "MULTIPLAYER", "NET", "", new Color(0.22f, 0.58f, 0.92f), new Vector2(0f, -226f), () => ShowMessage("MULTIPLAYER EM BREVE"));
            AddSmallButton("BackButton", "VOLTAR", new Vector2(0f, -336f), () => LoadScene(menuSceneName));
        }

        void BuildRanking()
        {
            if (_usingScreenArt)
            {
                AddHitButton("BackHitbox", new Vector2(0f, -330f), new Vector2(250f, 82f), () => LoadScene(menuSceneName));
                return;
            }

            AddLogo(new Vector2(0f, -28f), new Vector2(470f, 150f));
            AddRankingPanel();
            AddSmallButton("BackButton", "VOLTAR", new Vector2(0f, -338f), () => LoadScene(menuSceneName));
        }

        Sprite ResolveScreenArt()
        {
            var resourcePath = screen switch
            {
                MenuScreen.Main => "Menu/MenuInicial",
                MenuScreen.ModeSelect => "Menu/MenuModos",
                MenuScreen.Ranking => "Menu/MenuRanking",
                _ => ""
            };

            if (!string.IsNullOrEmpty(resourcePath))
            {
                var resourceSprite = Resources.Load<Sprite>(resourcePath);
                if (resourceSprite != null)
                    return resourceSprite;

                var texture = Resources.Load<Texture2D>(resourcePath);
                if (texture != null)
                    return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            }

#if UNITY_EDITOR
            var path = screen switch
            {
                MenuScreen.Main => "Assets/_SoccerStars/Art/Menu/MenuInicial.png",
                MenuScreen.ModeSelect => "Assets/_SoccerStars/Art/Menu/MenuModos.png",
                MenuScreen.Ranking => "Assets/_SoccerStars/Art/Menu/MenuRanking.png",
                _ => ""
            };

            if (!string.IsNullOrEmpty(path))
            {
                EnsureSpriteImport(path);
                var sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null)
                    return sprite;
            }
#endif
            return null;
        }

#if UNITY_EDITOR
        static void EnsureSpriteImport(string path)
        {
            var importer = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.TextureImporter;
            if (importer == null)
                return;

            var changed = false;
            if (importer.textureType != UnityEditor.TextureImporterType.Sprite)
            {
                importer.textureType = UnityEditor.TextureImporterType.Sprite;
                changed = true;
            }
            if (importer.spriteImportMode != UnityEditor.SpriteImportMode.Single)
            {
                importer.spriteImportMode = UnityEditor.SpriteImportMode.Single;
                changed = true;
            }
            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                changed = true;
            }
            if (importer.filterMode != FilterMode.Bilinear)
            {
                importer.filterMode = FilterMode.Bilinear;
                changed = true;
            }
            if (changed)
                importer.SaveAndReimport();
        }
#endif

        void LoadScene(string sceneName)
        {
            if (!string.IsNullOrEmpty(sceneName))
            {
                if (sceneName == gameplaySceneName)
                    StopLobbyMusic();
                SceneManager.LoadScene(sceneName);
            }
        }

        void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void ShowMessage(string text)
        {
            if (_messageText == null || _messagePanel == null)
                return;

            _messageText.text = text;
            _messagePanel.SetActive(true);
            CancelInvoke(nameof(HideMessage));
            Invoke(nameof(HideMessage), 1.5f);
        }

        void HideMessage()
        {
            if (_messagePanel != null)
                _messagePanel.SetActive(false);
        }

        void AddMessageBox()
        {
            _messagePanel = AddImage(_canvas, "MessagePanel", null, new Color(0f, 0f, 0f, 0.58f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 88f), new Vector2(760f, 72f)).gameObject;
            _messageText = AddText(_messagePanel.transform, "MessageText", "", 32, TextAnchor.MiddleCenter, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _messagePanel.SetActive(false);
        }

        void AddLogo(Vector2 anchoredPosition, Vector2 size)
        {
            if (logo == null)
            {
                AddText(_canvas, "LogoText", "SOCCER STARS", 92, TextAnchor.MiddleCenter, Color.white, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), anchoredPosition, size);
                return;
            }

            var image = AddImage(_canvas, "Logo", logo, Color.white, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), anchoredPosition, size);
            image.preserveAspect = true;
        }

        Button AddMenuButton(string name, string label, string leftIcon, string rightIcon, Color color, Vector2 anchoredPosition, UnityEngine.Events.UnityAction onClick)
        {
            var button = CreateButtonRoot(name, color, anchoredPosition, new Vector2(420f, 88f), onClick);
            AddText(button.transform, "LeftIcon", leftIcon, 34, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(62f, 0f), new Vector2(105f, 64f));
            AddText(button.transform, "Label", label, 48, TextAnchor.MiddleCenter, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            AddText(button.transform, "RightIcon", rightIcon, 26, TextAnchor.MiddleCenter, Color.white, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-62f, 0f), new Vector2(120f, 64f));
            return button;
        }

        Button AddSmallButton(string name, string label, Vector2 anchoredPosition, UnityEngine.Events.UnityAction onClick)
        {
            var button = CreateButtonRoot(name, new Color(0.42f, 0.82f, 0.28f), anchoredPosition, new Vector2(250f, 78f), onClick);
            AddText(button.transform, "Label", label, 42, TextAnchor.MiddleCenter, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return button;
        }

        Button AddHitButton(string name, Vector2 anchoredPosition, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var normalColor = new Color(0f, 0f, 0f, 0.22f);
            var highlightedColor = new Color(1f, 0.92f, 0.28f, 0.42f);
            var pressedColor = new Color(1f, 0.78f, 0.12f, 0.56f);

            var go = new GameObject(name);
            go.transform.SetParent(_canvas, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = size;

            var hitArea = go.AddComponent<Image>();
            hitArea.color = new Color(1f, 1f, 1f, 0f);
            hitArea.raycastTarget = true;

            var visualGo = new GameObject("SelectionBackground");
            visualGo.transform.SetParent(go.transform, false);
            var visualRt = visualGo.AddComponent<RectTransform>();
            visualRt.anchorMin = new Vector2(0.5f, 0.5f);
            visualRt.anchorMax = new Vector2(0.5f, 0.5f);
            visualRt.pivot = new Vector2(0.5f, 0.5f);
            visualRt.anchoredPosition = Vector2.zero;
            visualRt.sizeDelta = new Vector2(Mathf.Max(80f, size.x - 44f), Mathf.Max(48f, size.y - 32f));

            var image = visualGo.AddComponent<Image>();
            image.color = normalColor;
            image.raycastTarget = false;

            var outline = visualGo.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.96f, 0.72f, 0.5f);
            outline.effectDistance = new Vector2(2f, -2f);

            var shadow = visualGo.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.38f);
            shadow.effectDistance = new Vector2(0f, -4f);

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = normalColor,
                highlightedColor = highlightedColor,
                pressedColor = pressedColor,
                selectedColor = highlightedColor,
                disabledColor = new Color(0f, 0f, 0f, 0.12f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f
            };
            button.onClick.AddListener(onClick);
            AddOptionAudioFeedback(go);
            return button;
        }

        Button CreateButtonRoot(string name, Color color, Vector2 anchoredPosition, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            AddImage(_canvas, $"{name}_Shadow", null, new Color(0f, 0f, 0f, 0.48f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPosition + new Vector2(0f, -8f), size + new Vector2(12f, 8f));

            var go = new GameObject(name);
            go.transform.SetParent(_canvas, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = size;

            var image = go.AddComponent<Image>();
            image.color = color;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.04f, 0.18f, 0.2f, 1f);
            outline.effectDistance = new Vector2(5f, -5f);

            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            var selectedTint = new Color(1.12f, 1.12f, 1.12f, 1f);
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = selectedTint,
                pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f),
                selectedColor = selectedTint,
                disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.7f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f
            };
            button.onClick.AddListener(onClick);
            AddOptionAudioFeedback(go);
            return button;
        }

        void EnsureMenuAudio()
        {
            _optionSelectClip = Resources.Load<AudioClip>(optionSelectResource);

            var musicClip = Resources.Load<AudioClip>(lobbyMusicResource);
            if (musicClip == null)
                return;

            if (_lobbyMusicSource == null)
            {
                var go = new GameObject("SoccerStars_LobbyMusic");
                DontDestroyOnLoad(go);
                _lobbyMusicSource = go.AddComponent<AudioSource>();
                _lobbyMusicSource.loop = true;
                _lobbyMusicSource.playOnAwake = false;
                _lobbyMusicSource.spatialBlend = 0f;
            }

            _lobbyMusicSource.clip = musicClip;
            _lobbyMusicSource.volume = lobbyMusicVolume;
            if (!_lobbyMusicSource.isPlaying)
                _lobbyMusicSource.Play();
        }

        static void StopLobbyMusic()
        {
            if (_lobbyMusicSource == null)
                return;

            _lobbyMusicSource.Stop();
        }

        void AddOptionAudioFeedback(GameObject go)
        {
            if (_optionSelectClip == null)
                return;

            var feedback = go.GetComponent<MenuOptionAudio>();
            if (feedback == null)
                feedback = go.AddComponent<MenuOptionAudio>();
            feedback.clip = _optionSelectClip;
            feedback.volume = optionSelectVolume;
        }

        void AddRankingPanel()
        {
            var panel = AddImage(_canvas, "RankingPanel", null, new Color(0.78f, 0.93f, 0.96f, 0.94f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -28f), new Vector2(820f, 500f));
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

        Image AddImage(Transform parent, string name, Sprite sprite, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            if (anchorMin != anchorMax)
            {
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                rt.anchoredPosition = anchoredPosition;
                rt.sizeDelta = sizeDelta;
            }
            else
            {
                rt.anchoredPosition = anchoredPosition;
                rt.sizeDelta = sizeDelta;
            }
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            return image;
        }

        Text AddText(Transform parent, string name, string value, int size, TextAnchor alignment, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            if (anchorMin != anchorMax)
            {
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                rt.anchoredPosition = anchoredPosition;
                rt.sizeDelta = sizeDelta;
            }
            else
            {
                rt.anchoredPosition = anchoredPosition;
                rt.sizeDelta = sizeDelta;
            }
            var text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
    }
}
