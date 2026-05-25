using System.Collections;
using SoccerStars.Core;
using SoccerStars.Match;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SoccerStars.UI
{
    public sealed class MatchHud : MonoBehaviour
    {
        public MatchController match;
        public Text scoreText;
        public Text timeText;
        public GameObject endPanel;
        public Text endSummaryText;
        public Button restartButton;
        public Button pauseButton;
        public GameObject pausePanel;
        public Button continueButton;
        public Button quitButton;
        public string menuSceneName = "SoccerStars_Menu";
        public string uiSelectResource = "Audio/OptionSelect";
        [Range(0f, 1f)] public float uiSelectVolume = 0.75f;

        [Header("Opcional: pixel art")]
        [Tooltip("Imagem \"GOAL!!\" pequena durante um instante após golo.")]
        public Image goalCelebrationImage;

        [Min(0.1f)] public float goalCelebrationSeconds = 0.85f;
        public Vector2 goalCelebrationSize = new(620f, 220f);
        public Vector2 goalCelebrationPosition = new(0f, -205f);

        [Header("Audio FX")]
        public AudioClip goalClip;
        public AudioClip matchEndWhistleClip;
        [Range(0f, 1f)] public float goalAudioVolume = 0.8f;

        int _prevScoreLeft = -1;
        int _prevScoreRight = -1;
        Coroutine _goalFlashRoutine;
        AudioSource _audioSource;
        bool _pausedByHud;

        void Start()
        {
#if UNITY_EDITOR
            AutoAssignAudioFxInEditor();
#endif
            EnsureAudioSource();
            EnsureMousePauseUi();
            if (match == null)
                match = FindAnyObjectByType<MatchController>();

            if (match == null)
            {
                Debug.LogWarning("MatchHud: MatchController não encontrado.");
                return;
            }

            match.OnScoreChanged += OnScoreChanged;
            match.OnTimeChanged += UpdateTime;
            match.OnMatchEnded += OnEnded;

            if (restartButton != null)
            {
                restartButton.onClick.AddListener(() =>
                {
                    match.RestartMatch();
                    if (endPanel != null)
                        endPanel.SetActive(false);
                    ResumeGame();
                });
            }

            if (endPanel != null)
                endPanel.SetActive(false);
            if (pausePanel != null)
                pausePanel.SetActive(false);
            if (pauseButton != null)
            {
                AddUiAudioFeedback(pauseButton.gameObject);
                pauseButton.onClick.AddListener(PauseGame);
            }
            if (continueButton != null)
            {
                AddUiAudioFeedback(continueButton.gameObject);
                continueButton.onClick.AddListener(ResumeGame);
            }
            if (quitButton != null)
            {
                AddUiAudioFeedback(quitButton.gameObject);
                quitButton.onClick.AddListener(ReturnToMenu);
            }

            ConfigureGoalCelebrationImage();
            UpdateScore(match.ScoreLeft, match.ScoreRight);
            _prevScoreLeft = match.ScoreLeft;
            _prevScoreRight = match.ScoreRight;
            UpdateTime(match.TimeRemaining);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (_pausedByHud)
                    ResumeGame();
                else
                    PauseGame();
            }
        }

        void OnDestroy()
        {
            if (_pausedByHud)
                Time.timeScale = 1f;

            if (match == null)
                return;
            match.OnScoreChanged -= OnScoreChanged;
            match.OnTimeChanged -= UpdateTime;
            match.OnMatchEnded -= OnEnded;
        }

        void OnScoreChanged(int left, int right)
        {
            if (_prevScoreLeft >= 0 && (left > _prevScoreLeft || right > _prevScoreRight))
            {
                PlayHudAudio(goalClip, goalAudioVolume);
                TryFlashGoalCelebration();
            }
            _prevScoreLeft = left;
            _prevScoreRight = right;
            UpdateScore(left, right);
        }

        void TryFlashGoalCelebration()
        {
            if (goalCelebrationImage == null)
                return;
            if (_goalFlashRoutine != null)
                StopCoroutine(_goalFlashRoutine);
            _goalFlashRoutine = StartCoroutine(GoalCelebrationRoutine());
        }

        IEnumerator GoalCelebrationRoutine()
        {
            ConfigureGoalCelebrationImage();
            goalCelebrationImage.gameObject.SetActive(true);
            goalCelebrationImage.transform.SetAsLastSibling();
            yield return new WaitForSeconds(goalCelebrationSeconds);
            goalCelebrationImage.gameObject.SetActive(false);
            _goalFlashRoutine = null;
        }

        void ConfigureGoalCelebrationImage()
        {
            if (goalCelebrationImage == null)
                return;

            var rt = goalCelebrationImage.rectTransform;
            var position = goalCelebrationPosition;
            if (position.y > -150f || position.y < -360f)
                position.y = -205f;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = position;
            rt.sizeDelta = goalCelebrationSize;
            goalCelebrationImage.preserveAspect = true;
            goalCelebrationImage.raycastTarget = false;
        }

        void EnsureMousePauseUi()
        {
            var canvas = GetComponent<Canvas>();
            if (canvas == null)
                canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
                return;

            var root = canvas.transform;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var pauseExisting = root.Find("PauseMouseButton");
            var pauseGo = pauseExisting != null ? pauseExisting.gameObject : new GameObject("PauseMouseButton");
            pauseGo.transform.SetParent(root, false);
            var pauseRt = EnsureRect(pauseGo);
            pauseRt.anchorMin = new Vector2(0f, 1f);
            pauseRt.anchorMax = new Vector2(0f, 1f);
            pauseRt.pivot = new Vector2(0f, 1f);
            pauseRt.anchoredPosition = new Vector2(24f, -24f);
            pauseRt.sizeDelta = new Vector2(76f, 76f);

            var pauseImg = EnsureImage(pauseGo);
            pauseButton = EnsureButton(pauseGo);
            var pauseNormal = LoadUiSprite("UI/PauseButton_Normal");
            var pauseHover = LoadUiSprite("UI/PauseButton_Hover");
            var pausePressed = LoadUiSprite("UI/PauseButton_Pressed");
            if (pauseNormal != null)
            {
                pauseImg.sprite = pauseNormal;
                pauseImg.color = Color.white;
                pauseImg.preserveAspect = true;
                pauseButton.targetGraphic = pauseImg;
                pauseButton.transition = Selectable.Transition.SpriteSwap;
                pauseButton.spriteState = new SpriteState
                {
                    highlightedSprite = pauseHover,
                    selectedSprite = pauseHover,
                    pressedSprite = pausePressed
                };
                SetButtonTextVisible(pauseGo.transform, false);
            }
            else
            {
                pauseImg.color = new Color(0.92f, 0.18f, 0.14f, 1f);
                pauseButton.transition = Selectable.Transition.ColorTint;
                EnsureButtonText(pauseGo.transform, "PAUSE", 32, font);
            }

            if (pausePanel == null)
            {
                var existing = root.Find("PausePanel");
                var go = existing != null ? existing.gameObject : new GameObject("PausePanel");
                go.transform.SetParent(root, false);
                var rt = EnsureRect(go);
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                var img = EnsureImage(go);
                img.color = new Color(0f, 0f, 0f, 0.48f);
                pausePanel = go;
            }

            var continueGo = EnsurePausePanelButton("ContinueButton", new Vector2(0f, 58f), new Vector2(360f, 105f));
            var continueImg = EnsureImage(continueGo);
            continueButton = EnsureButton(continueGo);
            ConfigureImageButton(
                continueButton,
                continueImg,
                "UI/ContinueButton_Normal",
                "UI/ContinueButton_Hover",
                "UI/ContinueButton_Pressed",
                new Color(0.11f, 0.58f, 0.32f, 0.96f));
            EnsureButtonText(continueGo.transform, "CONTINUAR", 42, font);
            SetLabelHorizontalPadding(continueGo.transform, 54f, 18f);

            var quitGo = EnsurePausePanelButton("QuitButton", new Vector2(0f, -66f), new Vector2(360f, 105f));
            var quitImg = EnsureImage(quitGo);
            quitButton = EnsureButton(quitGo);
            ConfigureImageButton(
                quitButton,
                quitImg,
                "UI/QuitButton_Normal",
                "UI/QuitButton_Hover",
                "UI/QuitButton_Pressed",
                new Color(0.76f, 0.13f, 0.12f, 0.96f));
            EnsureButtonText(quitGo.transform, "QUIT", 42, font);
            SetLabelHorizontalPadding(quitGo.transform, 54f, 18f);

            pausePanel.SetActive(false);
            pauseButton.gameObject.SetActive(true);
            pauseButton.interactable = true;
            pauseButton.transform.SetAsLastSibling();
        }

        static RectTransform EnsureRect(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            return rt != null ? rt : go.AddComponent<RectTransform>();
        }

        static Image EnsureImage(GameObject go)
        {
            var image = go.GetComponent<Image>();
            if (image == null)
                image = go.AddComponent<Image>();
            image.raycastTarget = true;
            return image;
        }

        static Button EnsureButton(GameObject go)
        {
            var button = go.GetComponent<Button>();
            return button != null ? button : go.AddComponent<Button>();
        }

        GameObject EnsurePausePanelButton(string name, Vector2 anchoredPosition, Vector2 size)
        {
            var existing = pausePanel.transform.Find(name);
            var go = existing != null ? existing.gameObject : new GameObject(name);
            go.transform.SetParent(pausePanel.transform, false);

            var rt = EnsureRect(go);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = size;
            return go;
        }

        static void ConfigureImageButton(Button button, Image image, string normalPath, string hoverPath, string pressedPath, Color fallbackColor)
        {
            var normal = LoadUiSprite(normalPath);
            var hover = LoadUiSprite(hoverPath);
            var pressed = LoadUiSprite(pressedPath);
            if (normal != null)
            {
                image.sprite = normal;
                image.color = Color.white;
                image.preserveAspect = false;
                button.targetGraphic = image;
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState
                {
                    highlightedSprite = hover,
                    selectedSprite = hover,
                    pressedSprite = pressed
                };
                return;
            }

            image.sprite = null;
            image.color = fallbackColor;
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
        }

        void AddUiAudioFeedback(GameObject go)
        {
            var clip = Resources.Load<AudioClip>(uiSelectResource);
            if (clip == null)
                return;

            var feedback = go.GetComponent<MenuOptionAudio>();
            if (feedback == null)
                feedback = go.AddComponent<MenuOptionAudio>();
            feedback.clip = clip;
            feedback.volume = uiSelectVolume;
        }

        static Sprite LoadUiSprite(string resourcePath)
        {
            var texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null)
                return null;

            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        }

        static void SetButtonTextVisible(Transform parent, bool visible)
        {
            var existing = parent.Find("Label");
            if (existing != null)
                existing.gameObject.SetActive(visible);
        }

        static void SetLabelHorizontalPadding(Transform parent, float left, float right)
        {
            var existing = parent.Find("Label");
            if (existing == null)
                return;

            var rt = EnsureRect(existing.gameObject);
            rt.offsetMin = new Vector2(left, rt.offsetMin.y);
            rt.offsetMax = new Vector2(-right, rt.offsetMax.y);
        }

        static void EnsureButtonText(Transform parent, string text, int fontSize, Font font)
        {
            var existing = parent.Find("Label");
            var go = existing != null ? existing.gameObject : new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.SetActive(true);
            var rt = EnsureRect(go);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var label = go.GetComponent<Text>();
            if (label == null)
                label = go.AddComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = fontSize;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.raycastTarget = false;

            var outline = go.GetComponent<Outline>();
            if (outline == null)
                outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            outline.effectDistance = new Vector2(2f, -2f);
        }

        void PauseGame()
        {
            if (_pausedByHud || match == null || !match.IsPlaying)
                return;
            _pausedByHud = true;
            Time.timeScale = 0f;
            if (pausePanel != null)
            {
                pausePanel.SetActive(true);
                pausePanel.transform.SetAsLastSibling();
            }
        }

        void ResumeGame()
        {
            _pausedByHud = false;
            Time.timeScale = 1f;
            if (pausePanel != null)
                pausePanel.SetActive(false);
        }

        void ReturnToMenu()
        {
            _pausedByHud = false;
            Time.timeScale = 1f;
            if (!string.IsNullOrWhiteSpace(menuSceneName))
                SceneManager.LoadScene(menuSceneName);
        }

#if UNITY_EDITOR
        void AutoAssignAudioFxInEditor()
        {
            const string folder = "Assets/_SoccerStars/Audio";
            goalClip ??= UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"{folder}/Goal.wav");
            matchEndWhistleClip ??= UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"{folder}/Whistle.wav");
        }
#endif

        void EnsureAudioSource()
        {
            if (_audioSource != null)
                return;

            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
                _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 0f;
        }

        void PlayHudAudio(AudioClip clip, float volume)
        {
            if (clip == null)
                return;
            EnsureAudioSource();
            _audioSource.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        void UpdateScore(int left, int right)
        {
            if (scoreText != null)
                scoreText.text = $"{left} x {right}";
        }

        void UpdateTime(float seconds)
        {
            if (timeText == null)
                return;
            var s = Mathf.Max(0f, seconds);
            var m = Mathf.FloorToInt(s / 60f);
            var r = Mathf.FloorToInt(s % 60f);
            timeText.text = $"{m:00}:{r:00}";
        }

        void OnEnded(TeamSide? winner)
        {
            ResumeGame();
            PlayHudAudio(matchEndWhistleClip, 0.7f);
            if (endPanel != null)
                endPanel.SetActive(true);
            if (endSummaryText == null)
                return;
            if (winner == null)
                endSummaryText.text = "Empate!";
            else if (winner == TeamSide.Left)
                endSummaryText.text = "Azul venceu!";
            else
                endSummaryText.text = "Vermelho venceu!";
        }
    }
}
