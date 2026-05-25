using SoccerStars.Players;
using UnityEngine;

namespace SoccerStars.Match
{
    /// <summary>
    /// Largura do chão físico, alinhamento do collider ao relvado do sprite do estádio, e snap dos atores.
    /// Com Rigidbody2D é obrigatório usar <see cref="Rigidbody2D.position"/> ao posicionar, senão os bounds ficam defasados.
    /// </summary>
    public static class SoccerStarsLayout2D
    {
        public const float MinGroundScaleX = 52f;
        public const float GroundTopPadding = 0.04f;
        public const float BoundaryThickness = 0.55f;
        public const float BoundarySidePadding = 1.65f;
        public const float BoundaryTopInset = 0.35f;

        /// <summary>Fracao da altura do sprite CampoTorcida (de baixo para cima) onde fica a linha do relvado.</summary>
        public const float BackdropGrassLineFromBottom = 0.22f;

        static PhysicsMaterial2D _sharedBoundaryMaterial;

        static PhysicsMaterial2D BoundaryMaterial
        {
            get
            {
                if (_sharedBoundaryMaterial == null)
                {
                    _sharedBoundaryMaterial = new PhysicsMaterial2D("SoccerHeadsFieldBoundary")
                    {
                        friction = 0.04f,
                        bounciness = 0.36f
                    };
                }

                return _sharedBoundaryMaterial;
            }
        }

        public static void WidenGroundIfNeeded(Transform demoRoot)
        {
            var ground = demoRoot.Find("Ground");
            if (ground == null)
                return;
            var box = ground.GetComponent<BoxCollider2D>();
            if (box != null)
            {
                box.size = Vector2.one;
                box.offset = Vector2.zero;
            }

            var s = ground.localScale;
            if (s.x < MinGroundScaleX)
            {
                s.x = MinGroundScaleX;
                ground.localScale = s;
            }

            Physics2D.SyncTransforms();
            AlignGroundTopToBackdropGrassLine(demoRoot);
            SyncGoalTriggersToGroundLine(demoRoot);
        }

        /// <summary>
        /// Coloca os triggers dos golos à altura do relvado e alarga um pouco em X para a bola rasteira entrar no golo.
        /// </summary>
        public static void SyncGoalTriggersToGroundLine(Transform demoRoot)
        {
            var top = GroundSurfaceY(demoRoot) + GroundTopPadding;
            foreach (var gt in demoRoot.GetComponentsInChildren<GoalTrigger2D>(true))
            {
                var t = gt.transform;
                var box = gt.GetComponent<BoxCollider2D>();
                if (box == null)
                    continue;
                var p = t.position;
                p.y = top + 1.05f;
                t.position = p;
                box.size = new Vector2(2.35f, 5.5f);
                box.offset = Vector2.zero;
                gt.scoreDepth = 0.8f;
            }

            Physics2D.SyncTransforms();
            SyncFieldBoundaries(demoRoot);
        }

        public static void SyncFieldBoundaries(Transform demoRoot)
        {
            if (demoRoot == null)
                return;

            Physics2D.SyncTransforms();
            var groundTop = GroundSurfaceY(demoRoot) + GroundTopPadding;
            var leftWallX = -19f;
            var rightWallX = 19f;

            var leftGoal = demoRoot.Find("Goal_Left")?.GetComponent<BoxCollider2D>();
            var rightGoal = demoRoot.Find("Goal_Right")?.GetComponent<BoxCollider2D>();
            if (leftGoal != null)
                leftWallX = leftGoal.bounds.min.x - BoundarySidePadding;
            if (rightGoal != null)
                rightWallX = rightGoal.bounds.max.x + BoundarySidePadding;

            var topY = FieldTopY(demoRoot, groundTop);
            var wallHeight = Mathf.Max(8f, topY - groundTop + 2.5f);
            var wallMidY = groundTop + wallHeight * 0.5f - 0.25f;
            var width = Mathf.Max(8f, rightWallX - leftWallX + BoundaryThickness * 2f);

            EnsureBoundary(demoRoot, "Boundary_Left", new Vector2(leftWallX, wallMidY), new Vector2(BoundaryThickness, wallHeight));
            EnsureBoundary(demoRoot, "Boundary_Right", new Vector2(rightWallX, wallMidY), new Vector2(BoundaryThickness, wallHeight));
            EnsureBoundary(demoRoot, "Boundary_Top", new Vector2((leftWallX + rightWallX) * 0.5f, topY), new Vector2(width, BoundaryThickness));
            Physics2D.SyncTransforms();
        }

        public static Vector2 PlayerHorizontalBounds(Transform demoRoot)
        {
            if (demoRoot == null)
                return new Vector2(-16f, 16f);

            Physics2D.SyncTransforms();
            var leftGoal = demoRoot.Find("Goal_Left")?.GetComponent<BoxCollider2D>();
            var rightGoal = demoRoot.Find("Goal_Right")?.GetComponent<BoxCollider2D>();
            if (leftGoal != null && rightGoal != null)
            {
                const float goalBackPadding = 0.05f;
                return new Vector2(leftGoal.bounds.min.x + goalBackPadding, rightGoal.bounds.max.x - goalBackPadding);
            }

            return new Vector2(-16f, 16f);
        }

        static float FieldTopY(Transform demoRoot, float groundTop)
        {
            var sr = demoRoot.Find("StadiumBackdrop")?.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
                return Mathf.Max(groundTop + 7f, sr.bounds.max.y - BoundaryTopInset);

            var cam = Camera.main;
            if (cam != null && cam.orthographic)
                return Mathf.Max(groundTop + 7f, cam.transform.position.y + cam.orthographicSize - BoundaryTopInset);

            return groundTop + 11f;
        }

        static void EnsureBoundary(Transform demoRoot, string name, Vector2 position, Vector2 size)
        {
            var tr = demoRoot.Find(name);
            GameObject go;
            if (tr == null)
            {
                go = new GameObject(name);
                go.transform.SetParent(demoRoot, false);
            }
            else
                go = tr.gameObject;

            go.transform.position = new Vector3(position.x, position.y, go.transform.position.z);
            var box = go.GetComponent<BoxCollider2D>();
            if (box == null)
                box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = false;
            box.size = size;
            box.offset = Vector2.zero;
            box.sharedMaterial = BoundaryMaterial;
        }

        /// <summary>
        /// Sobe ou desce o objeto Ground para o topo do BoxCollider coincidir com o relvado desenhado no StadiumBackdrop
        /// (antes o topo físico ficava ~1–2 unidades abaixo do relvado do PNG — os bonecos pareciam voar na bancada).
        /// </summary>
        public static void AlignGroundTopToBackdropGrassLine(Transform demoRoot)
        {
            var ground = demoRoot.Find("Ground");
            var box = ground?.GetComponent<BoxCollider2D>();
            var sr = demoRoot.Find("StadiumBackdrop")?.GetComponent<SpriteRenderer>();
            if (ground == null || box == null || sr == null || sr.sprite == null)
                return;

            Physics2D.SyncTransforms();
            var sb = sr.bounds;
            var targetTop = sb.min.y + sb.size.y * BackdropGrassLineFromBottom;
            var curTop = box.bounds.max.y;
            var dy = targetTop - curTop;
            if (Mathf.Abs(dy) < 0.008f)
                return;
            ground.position += new Vector3(0f, dy, 0f);
            Physics2D.SyncTransforms();
        }

        public static float GroundSurfaceY(Transform demoRoot)
        {
            var box = demoRoot.Find("Ground")?.GetComponent<BoxCollider2D>();
            return box != null ? box.bounds.max.y : -3f;
        }

        static void SetRigidbodyWorldPos(Transform t, Vector3 world)
        {
            var rb = t.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.position = new Vector2(world.x, world.y);
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }
            else
                t.position = world;
        }

        static void AddRigidbodyWorldDelta(Transform t, Vector2 delta)
        {
            var rb = t.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.position += delta;
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }
            else
                t.position += (Vector3)delta;
        }

        static void AlignColliderBottomToGround(Transform t, Collider2D col, float surfaceY, float pad)
        {
            if (col == null)
                return;
            var p = t.position;
            SetRigidbodyWorldPos(t, new Vector3(p.x, surfaceY + 4f, p.z));
            Physics2D.SyncTransforms();
            for (var i = 0; i < 8; i++)
            {
                var want = surfaceY + pad;
                var have = col.bounds.min.y;
                var d = want - have;
                if (Mathf.Abs(d) < 0.006f)
                    break;
                AddRigidbodyWorldDelta(t, new Vector2(0f, d));
                Physics2D.SyncTransforms();
            }
        }

        public static void SnapBallAndPlayersToGround(Transform demoRoot, MatchController match)
        {
            if (match == null)
                return;
            Physics2D.SyncTransforms();
            var top = GroundSurfaceY(demoRoot) + GroundTopPadding;

            if (match.ball != null)
            {
                var ballT = match.ball.transform;
                var circ = match.ball.GetComponent<CircleCollider2D>();
                SetRigidbodyWorldPos(ballT, new Vector3(0f, top + 1.5f, ballT.position.z));
                AlignColliderBottomToGround(ballT, circ, top, GroundTopPadding * 0.25f);
                match.ballSpawn = ballT.position;
            }

            void SnapPlayer(PlayerController2D pl, ref Vector2 spawn)
            {
                if (pl == null)
                    return;
                var t = pl.transform;
                var cap = pl.GetComponent<CapsuleCollider2D>();
                var sr = pl.GetComponent<SpriteRenderer>();
                var x = spawn.x;
                SetRigidbodyWorldPos(t, new Vector3(x, top + 4f, t.position.z));
                if (cap != null)
                    AlignColliderBottomToGround(t, cap, top, 0f);
                else if (sr != null)
                {
                    Physics2D.SyncTransforms();
                    var b = sr.bounds;
                    var trim = Mathf.Clamp(0.32f * b.size.y, 0.1f, 1.6f);
                    var footY = b.min.y + trim;
                    AddRigidbodyWorldDelta(t, new Vector2(0f, top - footY));
                    Physics2D.SyncTransforms();
                }

                spawn = t.position;
            }

            var left = match.leftPlayerSpawn;
            var right = match.rightPlayerSpawn;
            SnapPlayer(match.leftPlayer, ref left);
            SnapPlayer(match.rightPlayer, ref right);
            match.leftPlayerSpawn = left;
            match.rightPlayerSpawn = right;
        }
    }
}
