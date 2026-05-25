#if UNITY_EDITOR
using SoccerStars.Ball;
using SoccerStars.Core;
using SoccerStars.Match;
using SoccerStars.Players;
using SoccerStars.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SoccerStars.EditorTools
{
    public static class SoccerStarsSceneBuilder
    {
        const string MenuPath = "Soccer Stars/Build Demo Scene";

        [MenuItem(MenuPath, false, 10)]
        static void BuildMenu()
        {
            Build();
        }

        [MenuItem(MenuPath, true)]
        static bool Validate() => !Application.isPlaying;

        [MenuItem("Soccer Stars/Add camera fit to Main Camera", false, 13)]
        public static void AddCameraFitMenu()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                EditorUtility.DisplayDialog("Soccer Stars", "Não há Main Camera na cena.", "OK");
                return;
            }

            if (cam.GetComponent<SoccerStarsCameraFit2D>() != null)
            {
                EditorUtility.DisplayDialog("Soccer Stars", "A Main Camera já tem SoccerStarsCameraFit2D.", "OK");
                return;
            }

            Undo.SetCurrentGroupName("Add SoccerStarsCameraFit2D");
            Undo.AddComponent<SoccerStarsCameraFit2D>(cam.gameObject);
            Undo.CollapseUndoOperations(Undo.GetCurrentGroup());
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Soccer Stars: SoccerStarsCameraFit2D adicionado — o Game view ajusta o zoom ao rácio da janela.");
        }

        static Sprite CreateWhiteSprite()
        {
            var tex = Texture2D.whiteTexture;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 32f);
        }

        static Font BuiltinFont() => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        static GameObject SpriteQuad(string name, Transform parent, Sprite sprite, Vector3 pos, Vector3 scale, Color color)
        {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            return go;
        }

        static void AddStadiumBackdropIfAvailable(Transform root)
        {
            var path = $"{SoccerStarsArtImport.ImportedFolder}/SoccerStars_Backdrop.jpeg";
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp == null)
                return;

            var go = new GameObject("StadiumBackdrop");
            Undo.RegisterCreatedObjectUndo(go, "StadiumBackdrop");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(0f, -0.5f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = -100;
            var size = sp.bounds.size;
            if (size.x < 0.001f || size.y < 0.001f)
                return;
            const float targetW = 38f;
            const float targetH = 22f;
            var s = Mathf.Max(targetW / size.x, targetH / size.y);
            go.transform.localScale = new Vector3(s, s, 1f);
        }

        [MenuItem("Soccer Stars/Remove Demo Root", false, 11)]
        static void RemoveDemo()
        {
            var existing = GameObject.Find("SoccerStars_Demo");
            if (existing == null)
            {
                Debug.Log("Nenhum SoccerStars_Demo na cena.");
                return;
            }

            Undo.DestroyObjectImmediate(existing);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        public static void Build()
        {
            if (GameObject.Find("SoccerStars_Demo") != null)
            {
                if (!EditorUtility.DisplayDialog(
                        "Soccer Stars",
                        "Já existe um objeto \"SoccerStars_Demo\" na cena. Remova-o antes ou use o menu Remove Demo Root.",
                        "OK", "Cancelar"))
                    return;
                return;
            }

            Undo.SetCurrentGroupName("Soccer Stars demo");
            var group = Undo.GetCurrentGroup();

            SoccerStarsArtImport.ConfigureAll();

            var white = CreateWhiteSprite();
            var font = BuiltinFont();

            var root = new GameObject("SoccerStars_Demo");
            Undo.RegisterCreatedObjectUndo(root, "SoccerStars_Demo");

            AddStadiumBackdropIfAvailable(root.transform);

            var ground = SpriteQuad("Ground", root.transform, white, new Vector3(0f, -4f, 0f), new Vector3(52f, 2f, 1f), new Color(0.25f, 0.55f, 0.2f));
            var gcol = ground.AddComponent<BoxCollider2D>();
            gcol.size = new Vector2(1f, 1f);

            var ballGo = new GameObject("Ball");
            Undo.RegisterCreatedObjectUndo(ballGo, "Ball");
            ballGo.transform.SetParent(root.transform, false);
            ballGo.transform.position = new Vector3(0f, -2.72f, 0f);
            var ballSr = ballGo.AddComponent<SpriteRenderer>();
            ballSr.sprite = white;
            ballSr.color = Color.white;
            ballSr.transform.localScale = Vector3.one * 1.05f;
            var ballRb = ballGo.AddComponent<Rigidbody2D>();
            ballRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            ballRb.interpolation = RigidbodyInterpolation2D.Interpolate;
            ballRb.mass = 0.65f;
            ballRb.gravityScale = 2.2f;
            ballGo.AddComponent<CircleCollider2D>();
            ballGo.AddComponent<Ball2D>();

            PlayerController2D CreatePlayer(string name, TeamSide team, Color color, Vector3 pos)
            {
                var go = new GameObject(name);
                Undo.RegisterCreatedObjectUndo(go, name);
                go.transform.SetParent(root.transform, false);
                go.transform.position = pos;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = white;
                sr.color = color;
                go.transform.localScale = new Vector3(1.45f, 2.35f, 1f);
                var rb = go.AddComponent<Rigidbody2D>();
                rb.freezeRotation = true;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.gravityScale = 3f;
                var cap = go.AddComponent<CapsuleCollider2D>();
                cap.size = new Vector2(0.58f, 1f);
                var p = go.AddComponent<PlayerController2D>();
                p.team = team;
                return p;
            }

            var leftP = CreatePlayer("Player_Left", TeamSide.Left, new Color(0.2f, 0.45f, 1f), new Vector3(-3.6f, -1.08f, 0f));
            var rightP = CreatePlayer("Player_Right", TeamSide.Right, new Color(1f, 0.25f, 0.2f), new Vector3(3.6f, -1.08f, 0f));

            void CreateGoal(string name, TeamSide defends, Vector3 pos)
            {
                var go = new GameObject(name);
                Undo.RegisterCreatedObjectUndo(go, name);
                go.transform.SetParent(root.transform, false);
                go.transform.position = pos;
                var box = go.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(2.35f, 5.5f);
                var g = go.AddComponent<GoalTrigger2D>();
                g.defendingTeam = defends;
            }

            CreateGoal("Goal_Left", TeamSide.Left, new Vector3(-17.5f, -1.2f, 0f));
            CreateGoal("Goal_Right", TeamSide.Right, new Vector3(17.5f, -1.2f, 0f));

            var match = root.AddComponent<MatchController>();
            match.ball = ballGo.GetComponent<Ball2D>();
            match.leftPlayer = leftP;
            match.rightPlayer = rightP;
            match.ballSpawn = new Vector2(0f, -2.72f);
            match.leftPlayerSpawn = new Vector2(-3.6f, -1.08f);
            match.rightPlayerSpawn = new Vector2(3.6f, -1.08f);
            match.matchDurationSeconds = 120f;
            match.winningScore = 7;

            var cam = Camera.main;
            if (cam != null)
            {
                Undo.RecordObject(cam.transform, "Camera soccer");
                cam.orthographic = true;
                cam.orthographicSize = 11f;
                cam.transform.position = new Vector3(0f, 0f, -10f);
                cam.backgroundColor = new Color(0.12f, 0.14f, 0.2f);
                if (cam.GetComponent<SoccerStarsCameraFit2D>() == null)
                    Undo.AddComponent<SoccerStarsCameraFit2D>(cam.gameObject);
            }

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                Undo.RegisterCreatedObjectUndo(es, "EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            var canvasGo = new GameObject("SoccerStars_Canvas");
            Undo.RegisterCreatedObjectUndo(canvasGo, "Canvas");
            canvasGo.transform.SetParent(root.transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Text MakeText(string n, string text, int size, TextAnchor anchor, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos)
            {
                var tgo = new GameObject(n);
                Undo.RegisterCreatedObjectUndo(tgo, n);
                tgo.transform.SetParent(canvasGo.transform, false);
                var rt = tgo.AddComponent<RectTransform>();
                rt.anchorMin = anchorMin;
                rt.anchorMax = anchorMax;
                rt.pivot = pivot;
                rt.anchoredPosition = anchoredPos;
                rt.sizeDelta = new Vector2(800f, 120f);
                var tx = tgo.AddComponent<Text>();
                tx.font = font;
                tx.fontSize = size;
                tx.alignment = anchor;
                tx.color = Color.white;
                tx.text = text;
                return tx;
            }

            var scoreTx = MakeText("ScoreText", "0 x 0", 52, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f));
            var timeTx = MakeText("TimeText", "02:00", 40, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f));

            var endPanel = new GameObject("EndPanel");
            Undo.RegisterCreatedObjectUndo(endPanel, "EndPanel");
            endPanel.transform.SetParent(canvasGo.transform, false);
            var endRt = endPanel.AddComponent<RectTransform>();
            endRt.anchorMin = Vector2.zero;
            endRt.anchorMax = Vector2.one;
            endRt.offsetMin = Vector2.zero;
            endRt.offsetMax = Vector2.zero;
            var endImg = endPanel.AddComponent<Image>();
            endImg.color = new Color(0f, 0f, 0f, 0.55f);
            endPanel.SetActive(false);

            var endText = MakeText("EndSummary", "Fim", 44, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero);
            endText.transform.SetParent(endPanel.transform, false);
            var endTextRt = endText.GetComponent<RectTransform>();
            endTextRt.anchorMin = new Vector2(0.1f, 0.45f);
            endTextRt.anchorMax = new Vector2(0.9f, 0.62f);
            endTextRt.offsetMin = Vector2.zero;
            endTextRt.offsetMax = Vector2.zero;

            var btnGo = new GameObject("RestartButton");
            Undo.RegisterCreatedObjectUndo(btnGo, "RestartButton");
            btnGo.transform.SetParent(endPanel.transform, false);
            var btnRt = btnGo.AddComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.35f, 0.32f);
            btnRt.anchorMax = new Vector2(0.65f, 0.4f);
            btnRt.offsetMin = Vector2.zero;
            btnRt.offsetMax = Vector2.zero;
            var btnImg = btnGo.AddComponent<Image>();
            btnImg.color = new Color(0.2f, 0.65f, 0.35f);
            var btn = btnGo.AddComponent<Button>();
            var btnLabel = MakeText("RestartLabel", "Jogar de novo", 32, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero);
            btnLabel.transform.SetParent(btnGo.transform, false);
            var blRt = btnLabel.GetComponent<RectTransform>();
            blRt.anchorMin = Vector2.zero;
            blRt.anchorMax = Vector2.one;
            blRt.offsetMin = Vector2.zero;
            blRt.offsetMax = Vector2.zero;

            var hud = canvasGo.AddComponent<MatchHud>();
            hud.match = match;
            hud.scoreText = scoreTx;
            hud.timeText = timeTx;
            hud.endPanel = endPanel;
            hud.endSummaryText = endText;
            hud.restartButton = btn;

            SoccerStarsPixelPackApplier.TryApplyToDemoRoot(root.transform);
            if (!AssetDatabase.IsValidFolder(SoccerStarsArtImport.PixelPackFolder))
            {
                SoccerStarsPixelPackApplier.FixGroundCollider(root.transform);
                Physics2D.SyncTransforms();
                SoccerStarsPixelPackApplier.SnapActorsToGround(root.transform);
            }

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = root;
            Debug.Log("Soccer Stars: demo criada. Controles: Azul A/D W Shift | Vermelho setas Ctrl direito.");
        }
    }
}
#endif
