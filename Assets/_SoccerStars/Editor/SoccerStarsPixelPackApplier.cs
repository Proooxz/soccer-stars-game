#if UNITY_EDITOR
using System.Linq;
using SoccerStars.Ball;
using SoccerStars.Match;
using SoccerStars.Players;
using SoccerStars.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SoccerStars.EditorTools
{
    /// <summary>
    /// Aplica sprites de Assets/_SoccerStars/Art/PixelPack à demo (campo, bola, CR7/Messi, placar, logo, GOAL!!).
    /// </summary>
    public static class SoccerStarsPixelPackApplier
    {
        public const string MenuPath = "Soccer Stars/Apply Pixel Pack to SoccerStars_Demo";

        [MenuItem(MenuPath, false, 8)]
        public static void ApplyFromMenu()
        {
            var root = GameObject.Find("SoccerStars_Demo");
            if (root == null)
            {
                EditorUtility.DisplayDialog(
                    "Soccer Stars",
                    "Não foi encontrado \"SoccerStars_Demo\" na cena. Use primeiro Soccer Stars → Build Demo Scene.",
                    "OK");
                return;
            }

            AssetDatabase.Refresh();
            SoccerStarsArtImport.ConfigureAll();
            ApplyTo(root.transform, manageUndoGroup: true);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Soccer Stars: Pixel Pack aplicado (bola, jogadores, campo, HUD).");
        }

        /// <summary>Usado pelo Build Demo Scene quando a pasta PixelPack existe.</summary>
        public static void TryApplyToDemoRoot(Transform root)
        {
            if (root == null || !AssetDatabase.IsValidFolder(SoccerStarsArtImport.PixelPackFolder))
                return;
            ApplyTo(root, manageUndoGroup: false);
        }

        static void ApplyTo(Transform root, bool manageUndoGroup)
        {
            var bola = LoadSprite($"{SoccerStarsArtImport.PixelPackFolder}/Bola.png");
            var campo = LoadSprite($"{SoccerStarsArtImport.PixelPackFolder}/CampoTorcida.png");
            var cr7 = LoadSprite($"{SoccerStarsArtImport.PixelPackFolder}/PlayerCR7.png");
            var messi = LoadSprite($"{SoccerStarsArtImport.PixelPackFolder}/PlayerMessi.png");
            var placarFuncional = LoadSprite($"{SoccerStarsArtImport.PixelPackFolder}/PlacarFuncional.png");
            var usingFunctionalScoreboard = placarFuncional != null;
            var placar = placarFuncional != null ? placarFuncional : LoadSprite($"{SoccerStarsArtImport.PixelPackFolder}/Placar.png");
            var logo = usingFunctionalScoreboard ? null : LoadSprite($"{SoccerStarsArtImport.PixelPackFolder}/LogoSoccerStars.png");
            var goalFx = LoadSprite($"{SoccerStarsArtImport.PixelPackFolder}/GoalCelebration.png");
            var headImpactFx = LoadSprite($"{SoccerStarsArtImport.ExtractedPackFolder}/FxHeadImpact.png");
            var bodyImpactFx = LoadSprite($"{SoccerStarsArtImport.ExtractedPackFolder}/FxSpark.png");
            var groundDustFx = LoadSprite($"{SoccerStarsArtImport.ExtractedPackFolder}/FxDust.png");
            var speedLinesFx = LoadSprite($"{SoccerStarsArtImport.ExtractedPackFolder}/FxSpeedLines.png");
            var kickClip = LoadAudioClip($"{SoccerStarsArtImport.AudioFolder}/Kick.wav");
            var headHitClip = LoadAudioClip($"{SoccerStarsArtImport.AudioFolder}/HeadHit.wav");
            var bounceClip = LoadAudioClip($"{SoccerStarsArtImport.AudioFolder}/Bounce.wav");
            var goalClip = LoadAudioClip($"{SoccerStarsArtImport.AudioFolder}/Goal.wav");
            var whistleClip = LoadAudioClip($"{SoccerStarsArtImport.AudioFolder}/Whistle.wav");

            var undo = 0;
            if (manageUndoGroup)
            {
                Undo.SetCurrentGroupName("Soccer Stars Pixel Pack");
                undo = Undo.GetCurrentGroup();
            }

            FixGroundCollider(root);

            if (bola == null && cr7 == null && messi == null && campo == null)
            {
                Physics2D.SyncTransforms();
                SnapActorsToGround(root);
                if (manageUndoGroup)
                    Undo.CollapseUndoOperations(undo);
                return;
            }

            if (campo != null)
            {
                ApplyBackdrop(root, campo);
                HideGroundSprite(root);
                var gnd = root.Find("Ground");
                if (gnd != null)
                    Undo.RecordObject(gnd, "Alinhar chão ao relvado do sprite");
                SoccerStarsLayout2D.AlignGroundTopToBackdropGrassLine(root);
                SoccerStarsLayout2D.SyncGoalTriggersToGroundLine(root);
            }

            if (bola != null)
                ApplyBall(root, bola);
            ApplyBallContactFx(root, headImpactFx, bodyImpactFx, groundDustFx, speedLinesFx, headHitClip, kickClip, bounceClip);

            if (cr7 != null)
                ApplyPlayer(root, "Player_Left", cr7, flipX: true, targetHeight: 5.05f);
            if (messi != null)
                ApplyPlayer(root, "Player_Right", messi, flipX: false, targetHeight: 5.05f);
            ApplyPlayerAudio(root, kickClip);

            Physics2D.SyncTransforms();
            SnapActorsToGround(root);

            var canvas = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "SoccerStars_Canvas");
            if (canvas != null)
                ApplyHud(canvas, placar, logo, goalFx, usingFunctionalScoreboard, goalClip, whistleClip);

            if (manageUndoGroup)
                Undo.CollapseUndoOperations(undo);
        }

        static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
        static AudioClip LoadAudioClip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

        static void ApplyBallContactFx(Transform root, Sprite headImpactFx, Sprite bodyImpactFx, Sprite groundDustFx, Sprite speedLinesFx, AudioClip headHitClip, AudioClip bodyHitClip, AudioClip groundBounceClip)
        {
            var ball = root.Find("Ball")?.GetComponent<Ball2D>();
            if (ball == null)
                return;

            Undo.RecordObject(ball, "Bola efeitos de contato");
            ball.headImpactFx = headImpactFx;
            ball.bodyImpactFx = bodyImpactFx;
            ball.groundDustFx = groundDustFx;
            ball.speedLinesFx = speedLinesFx;
            ball.contactFxLifetime = 0.22f;
            ball.contactFxScale = 1f;
            ball.headHitClip = headHitClip;
            ball.bodyHitClip = bodyHitClip;
            ball.groundBounceClip = groundBounceClip;
            EditorUtility.SetDirty(ball);
        }

        static void ApplyPlayerAudio(Transform root, AudioClip kickClip)
        {
            foreach (var player in root.GetComponentsInChildren<PlayerController2D>(true))
            {
                Undo.RecordObject(player, "Jogador audio de chute");
                player.kickClip = kickClip;
                player.kickAudioVolume = 0.6f;
                EditorUtility.SetDirty(player);
            }
        }

        /// <summary>
        /// Collider do chão + largura mínima (golos fora do collider = void).
        /// </summary>
        public static void FixGroundCollider(Transform root)
        {
            var ground = root.Find("Ground");
            if (ground == null)
                return;
            var box = ground.GetComponent<BoxCollider2D>();
            Undo.RecordObject(ground, "Soccer Stars: chão físico");
            if (box != null)
                Undo.RecordObject(box, "Soccer Stars: chão BoxCollider2D");
            SoccerStarsLayout2D.WidenGroundIfNeeded(root);
            EditorUtility.SetDirty(ground);
            if (box != null)
                EditorUtility.SetDirty(box);
        }

        /// <summary>Alinha bola e jogadores ao relvado e grava spawns no MatchController.</summary>
        public static void SnapActorsToGround(Transform root)
        {
            var match = root.GetComponent<MatchController>();
            if (match == null)
                return;
            if (match.ball != null)
                Undo.RecordObject(match.ball.transform, "Snap bola");
            if (match.leftPlayer != null)
                Undo.RecordObject(match.leftPlayer.transform, "Snap jogador E");
            if (match.rightPlayer != null)
                Undo.RecordObject(match.rightPlayer.transform, "Snap jogador D");
            Undo.RecordObject(match, "Match spawns");

            Physics2D.SyncTransforms();
            SoccerStarsLayout2D.SnapBallAndPlayersToGround(root, match);
            EditorUtility.SetDirty(match);
        }

        [MenuItem("Soccer Stars/Fix demo ground & spawns (physics)", false, 12)]
        public static void FixPhysicsMenu()
        {
            var root = GameObject.Find("SoccerStars_Demo")?.transform;
            if (root == null)
            {
                EditorUtility.DisplayDialog("Soccer Stars", "Não há SoccerStars_Demo na cena.", "OK");
                return;
            }

            Undo.SetCurrentGroupName("Fix Soccer Stars physics");
            var g = Undo.GetCurrentGroup();
            FixGroundCollider(root);
            Physics2D.SyncTransforms();
            SnapActorsToGround(root);
            Undo.CollapseUndoOperations(g);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Soccer Stars: chão físico corrigido e atores alinhados ao topo do collider.");
        }

        static void ApplyBackdrop(Transform root, Sprite campo)
        {
            var tr = root.Find("StadiumBackdrop");
            if (tr == null)
                return;
            var sr = tr.GetComponent<SpriteRenderer>();
            if (sr == null)
                return;
            Undo.RecordObject(sr, "Campo pixel art");
            Undo.RecordObject(tr, "Campo scale");
            sr.sprite = campo;
            sr.color = Color.white;
            sr.flipX = false;
            var size = campo.bounds.size;
            if (size.x < 0.001f || size.y < 0.001f)
                return;
            const float targetW = 38f;
            const float targetH = 22f;
            var s = Mathf.Max(targetW / size.x, targetH / size.y);
            tr.localScale = new Vector3(s, s, 1f);
            tr.localPosition = new Vector3(0f, -0.05f, 0f);
            EditorUtility.SetDirty(sr);
            EditorUtility.SetDirty(tr);
        }

        static void HideGroundSprite(Transform root)
        {
            var ground = root.Find("Ground");
            if (ground == null)
                return;
            var sr = ground.GetComponent<SpriteRenderer>();
            if (sr == null)
                return;
            Undo.RecordObject(sr, "Ocultar sprite do chão");
            sr.enabled = false;
            EditorUtility.SetDirty(sr);
        }

        static void ApplyBall(Transform root, Sprite bola)
        {
            var ball = root.Find("Ball");
            if (ball == null)
                return;
            var sr = ball.GetComponent<SpriteRenderer>();
            var circle = ball.GetComponent<CircleCollider2D>();
            if (sr == null)
                return;
            Undo.RecordObject(sr, "Bola pixel art");
            Undo.RecordObject(ball, "Bola escala");
            sr.sprite = bola;
            sr.color = Color.white;
            var e = Mathf.Max(bola.bounds.extents.x, bola.bounds.extents.y, 0.01f);
            const float targetWorldRadius = 0.66f;
            var s = targetWorldRadius / e;
            ball.localScale = new Vector3(s, s, 1f);
            if (circle != null)
            {
                Undo.RecordObject(circle, "Bola colisor");
                circle.radius = e;
                EditorUtility.SetDirty(circle);
            }

            EditorUtility.SetDirty(sr);
        }

        static void ApplyPlayer(Transform root, string childName, Sprite sp, bool flipX, float targetHeight)
        {
            var tr = root.Find(childName);
            if (tr == null)
                return;
            var sr = tr.GetComponent<SpriteRenderer>();
            var cap = tr.GetComponent<CapsuleCollider2D>();
            if (sr == null)
                return;
            Undo.RecordObject(sr, "Jogador sprite");
            Undo.RecordObject(tr, "Jogador escala");
            sr.sprite = sp;
            sr.color = Color.white;
            sr.flipX = flipX;
            var h = Mathf.Max(sp.bounds.size.y, 0.01f);
            var s = targetHeight / h;
            tr.localScale = new Vector3(s, s, 1f);
            Physics2D.SyncTransforms();
            if (cap != null)
            {
                Undo.RecordObject(cap, "Jogador colisor");
                var wb = sr.bounds;
                var sx = Mathf.Max(Mathf.Abs(tr.lossyScale.x), 1e-4f);
                var sy = Mathf.Max(Mathf.Abs(tr.lossyScale.y), 1e-4f);
                var localW = Mathf.Clamp(0.42f * wb.size.x / sx, 0.25f, 1.8f);
                var localH = Mathf.Clamp(0.52f * wb.size.y / sy, 0.45f, 2.2f);
                cap.size = new Vector2(localW, localH);
                cap.offset = new Vector2(0f, -0.04f);
                EditorUtility.SetDirty(cap);
            }

            EditorUtility.SetDirty(sr);
        }

        static void ApplyHud(Transform canvas, Sprite placarSp, Sprite logoSp, Sprite goalSp, bool usingFunctionalScoreboard, AudioClip goalClip, AudioClip whistleClip)
        {
            var hud = canvas.GetComponent<MatchHud>();
            if (hud == null)
                return;

            if (placarSp != null)
                EnsurePlacarBar(canvas, placarSp);

            if (usingFunctionalScoreboard)
                HideLogo(canvas);
            else if (logoSp != null)
                EnsureLogo(canvas, logoSp);

            if (goalSp != null)
            {
                var goalImg = EnsureGoalCelebration(canvas, goalSp);
                Undo.RecordObject(hud, "MatchHud goal FX");
                hud.goalCelebrationImage = goalImg;
                EditorUtility.SetDirty(hud);
            }

            Undo.RecordObject(hud, "MatchHud audio FX");
            hud.goalClip = goalClip;
            hud.matchEndWhistleClip = whistleClip;
            EditorUtility.SetDirty(hud);

            StyleHudTexts(canvas, usingFunctionalScoreboard);
        }

        static void EnsurePlacarBar(Transform canvas, Sprite sp)
        {
            Transform existing = canvas.Find("PlacarBar");
            GameObject go;
            if (existing != null)
                go = existing.gameObject;
            else
            {
                go = new GameObject("PlacarBar");
                Undo.RegisterCreatedObjectUndo(go, "PlacarBar");
                go.transform.SetParent(canvas, false);
                go.transform.SetAsFirstSibling();
                go.AddComponent<RectTransform>();
                var img = go.AddComponent<Image>();
                img.sprite = sp;
                img.preserveAspect = true;
                img.raycastTarget = false;
                img.color = Color.white;
            }

            var rect = go.GetComponent<RectTransform>();
            if (rect == null)
                rect = go.AddComponent<RectTransform>();
            Undo.RecordObject(rect, "Placar rect");
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -10f);
            rect.sizeDelta = new Vector2(0f, 185f);

            var image = go.GetComponent<Image>();
            if (image == null)
                image = go.AddComponent<Image>();
            Undo.RecordObject(image, "Placar sprite");
            image.sprite = sp;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = Color.white;
            go.SetActive(true);
            EditorUtility.SetDirty(rect);
            EditorUtility.SetDirty(image);
        }

        static void HideLogo(Transform canvas)
        {
            var existing = canvas.Find("LogoSoccerStars");
            if (existing == null)
                return;
            Undo.RecordObject(existing.gameObject, "Ocultar logo no placar funcional");
            existing.gameObject.SetActive(false);
            EditorUtility.SetDirty(existing.gameObject);
        }

        static void EnsureLogo(Transform canvas, Sprite sp)
        {
            Transform existing = canvas.Find("LogoSoccerStars");
            GameObject go;
            if (existing != null)
                go = existing.gameObject;
            else
            {
                go = new GameObject("LogoSoccerStars");
                Undo.RegisterCreatedObjectUndo(go, "Logo");
                go.transform.SetParent(canvas, false);
                var idx = 0;
                for (var i = 0; i < canvas.childCount; i++)
                {
                    if (canvas.GetChild(i).name == "PlacarBar")
                    {
                        idx = i + 1;
                        break;
                    }
                }

                go.transform.SetSiblingIndex(Mathf.Min(idx, canvas.childCount - 1));
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -205f);
                rt.sizeDelta = new Vector2(420f, 140f);
                var img = go.AddComponent<Image>();
                img.sprite = sp;
                img.preserveAspect = true;
                img.raycastTarget = false;
                img.color = Color.white;
            }

            var image = go.GetComponent<Image>();
            if (image == null)
                image = go.AddComponent<Image>();
            Undo.RecordObject(image, "Logo sprite");
            image.sprite = sp;
            image.preserveAspect = true;
            EditorUtility.SetDirty(image);
        }

        static Image EnsureGoalCelebration(Transform canvas, Sprite sp)
        {
            Transform existing = canvas.Find("GoalCelebration");
            GameObject go;
            if (existing != null)
                go = existing.gameObject;
            else
            {
                go = new GameObject("GoalCelebration");
                Undo.RegisterCreatedObjectUndo(go, "GoalCelebration");
                go.transform.SetParent(canvas, false);
                var rt = go.AddComponent<RectTransform>();
                var img = go.AddComponent<Image>();
                img.sprite = sp;
                img.preserveAspect = true;
                img.raycastTarget = false;
                img.color = Color.white;
                go.SetActive(false);
            }

            var image = go.GetComponent<Image>();
            if (image == null)
                image = go.AddComponent<Image>();
            var rect = go.GetComponent<RectTransform>();
            if (rect == null)
                rect = go.AddComponent<RectTransform>();
            Undo.RecordObject(rect, "Goal celebration rect");
            Undo.RecordObject(image, "Goal celebration sprite");
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -205f);
            rect.sizeDelta = new Vector2(620f, 220f);
            image.sprite = sp;
            image.preserveAspect = true;
            image.raycastTarget = false;
            go.SetActive(false);
            EditorUtility.SetDirty(rect);
            EditorUtility.SetDirty(image);
            return image;
        }

        static void StyleHudTexts(Transform canvas, bool usingFunctionalScoreboard)
        {
            void Style(string objectName, Vector2 anchoredPos, Vector2 size, int fontSize, Color c)
            {
                var t = canvas.Find(objectName);
                if (t == null)
                    return;
                var tx = t.GetComponent<Text>();
                var rt = t.GetComponent<RectTransform>();
                if (tx == null || rt == null)
                    return;
                Undo.RecordObject(tx, "HUD text");
                Undo.RecordObject(rt, "HUD rect");
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = anchoredPos;
                rt.sizeDelta = size;
                tx.fontSize = fontSize;
                tx.color = c;
                tx.fontStyle = FontStyle.Bold;
                tx.alignment = TextAnchor.MiddleCenter;
                tx.raycastTarget = false;
                var outline = t.GetComponent<Outline>();
                if (outline == null)
                    outline = t.gameObject.AddComponent<Outline>();
                Undo.RecordObject(outline, "HUD outline");
                outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
                outline.effectDistance = new Vector2(3f, -3f);
                EditorUtility.SetDirty(tx);
                EditorUtility.SetDirty(rt);
                EditorUtility.SetDirty(outline);
            }

            if (usingFunctionalScoreboard)
            {
                Style("TimeText", new Vector2(-405f, -102f), new Vector2(270f, 90f), 54, new Color(1f, 1f, 1f, 0.98f));
                Style("ScoreText", new Vector2(0f, -102f), new Vector2(290f, 90f), 64, new Color(1f, 1f, 1f, 0.98f));
            }
            else
            {
                Style("ScoreText", new Vector2(0f, -148f), new Vector2(800f, 120f), 56, new Color(1f, 1f, 1f, 0.95f));
                Style("TimeText", new Vector2(0f, -228f), new Vector2(800f, 120f), 42, new Color(0.95f, 0.95f, 1f, 0.95f));
            }
        }
    }
}
#endif
