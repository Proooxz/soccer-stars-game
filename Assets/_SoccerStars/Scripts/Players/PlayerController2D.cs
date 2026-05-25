using SoccerStars.Ball;
using SoccerStars.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SoccerStars.Players
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerController2D : MonoBehaviour
    {
        public TeamSide team;

        [Header("Movement")]
        public float moveSpeed = 9.6f;
        public float backwardMoveMultiplier = 1.24f;
        public float jumpForce = 12f;
        public float groundCheckDistance = 0.55f;
        public LayerMask groundLayers = ~0;

        [Header("Kick (Soccer Heads — chute rasteiro)")]
        public float kickRadius = 1.1f;
        public float kickImpulse = 10f;
        [Tooltip("Componente Y baixa: chute ao chão; a força final mistura com direção à baliza.")]
        public Vector2 kickLift = new(0f, 0.06f);
        [Range(0f, 1f)] public float horizontalGroundKickBlend = 0.72f;

        [Header("Head Ball Control")]
        public bool headOnlyBallControl = true;
        public bool autoScalePixelPackPlayer = true;
        public float targetPixelPackHeight = 5.05f;
        [Range(0.45f, 1.1f)] public float headRadiusWorld = 0.72f;
        [Range(0.45f, 0.85f)] public float headCenterHeight = 0.68f;

        [Header("Audio FX")]
        public AudioClip kickClip;
        [Range(0f, 1f)] public float kickAudioVolume = 0.6f;

        [Header("Field Bounds")]
        public bool clampToFieldBounds = true;
        public float minX = -16f;
        public float maxX = 16f;

        Rigidbody2D _rb;
        AudioSource _audioSource;
        Collider2D _mainCollider;
        SpriteRenderer _spriteRenderer;
        CircleCollider2D _headCollider;
        PlayerHeadHitbox2D _headHitbox;
        PlayerVisualAnimator2D _visualAnimator;
        bool _frozen;

        public Rigidbody2D Body => _rb;
        public Collider2D HeadCollider => _headCollider;

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _mainCollider = GetComponent<Collider2D>();
            _spriteRenderer = GetComponent<SpriteRenderer>();
#if UNITY_EDITOR
            AutoAssignAudioFxInEditor();
#endif
            EnsureAudioSource();
            ApplyPixelPackScaleIfNeeded();
            moveSpeed = Mathf.Max(moveSpeed, 9.6f);
            backwardMoveMultiplier = Mathf.Max(backwardMoveMultiplier, 1.24f);
            headOnlyBallControl = true;
            headRadiusWorld = Mathf.Clamp(headRadiusWorld, 0.45f, 1.1f);
            headCenterHeight = Mathf.Clamp(headCenterHeight, 0.45f, 0.85f);
            kickRadius = Mathf.Max(kickRadius, 1.2f);
            kickImpulse = Mathf.Max(kickImpulse, 10.8f);
            kickLift = new Vector2(kickLift.x, Mathf.Max(kickLift.y, 0.36f));
            horizontalGroundKickBlend = Mathf.Clamp(horizontalGroundKickBlend, 0.42f, 0.62f);
            EnsureHeadHitbox();
        }

        void Start()
        {
            EnsureVisualAnimator();
        }

        void ApplyPixelPackScaleIfNeeded()
        {
            if (!autoScalePixelPackPlayer || _spriteRenderer == null || _spriteRenderer.sprite == null)
                return;

            var spriteName = _spriteRenderer.sprite.name;
            if (!spriteName.StartsWith("Player", System.StringComparison.OrdinalIgnoreCase))
                return;

            var h = Mathf.Max(_spriteRenderer.sprite.bounds.size.y, 0.01f);
            var s = Mathf.Max(0.01f, targetPixelPackHeight / h);
            transform.localScale = new Vector3(s, s, transform.localScale.z);
        }

        public void TeleportTo(Vector2 position)
        {
            _rb.position = position;
            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
            ClampInsideField();
        }

        public void SetHorizontalBounds(float left, float right)
        {
            minX = Mathf.Min(left, right);
            maxX = Mathf.Max(left, right);
            clampToFieldBounds = true;
            ClampInsideField();
        }

        public void SetFrozen(bool frozen)
        {
            _frozen = frozen;
            if (frozen)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.angularVelocity = 0f;
            }
        }

        bool IsGrounded()
        {
            if (_mainCollider == null)
                return false;

            var b = _mainCollider.bounds;
            var castDistance = Mathf.Max(groundCheckDistance, 0.28f);
            var startY = b.min.y + 0.08f;
            var halfFoot = Mathf.Max(0.08f, b.extents.x * 0.65f);
            return CheckGroundPoint(new Vector2(b.center.x, startY), castDistance)
                || CheckGroundPoint(new Vector2(b.center.x - halfFoot, startY), castDistance)
                || CheckGroundPoint(new Vector2(b.center.x + halfFoot, startY), castDistance);
        }

        bool CheckGroundPoint(Vector2 origin, float distance)
        {
            var hits = Physics2D.RaycastAll(origin, Vector2.down, distance, groundLayers);
            foreach (var h in hits)
            {
                if (h.collider == null || h.collider.isTrigger)
                    continue;
                if (h.collider.GetComponentInParent<PlayerController2D>() == this)
                    continue;
                if (h.normal.y < 0.35f)
                    continue;
                return true;
            }

            return false;
        }

        void FixedUpdate()
        {
            if (_frozen)
                return;

            float move = ReadMoveAxis();
            var speed = moveSpeed;
            var movingBackToGoal = team == TeamSide.Left ? move < 0f : move > 0f;
            if (movingBackToGoal)
                speed *= backwardMoveMultiplier;
            var v = _rb.linearVelocity;
            v.x = move * speed;
            _rb.linearVelocity = v;
            ClampInsideField();
        }

        void Update()
        {
            if (_frozen)
                return;

            if (ReadJumpPressed() && IsGrounded())
                _rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);

            if (ReadKickPressed())
            {
                EnsureVisualAnimator();
                _visualAnimator?.TriggerKick(team == TeamSide.Left ? 1f : -1f);
                TryKick();
            }
        }

        float ReadMoveAxis()
        {
            var kb = Keyboard.current;
            if (kb == null)
                return 0f;
            if (team == TeamSide.Left)
            {
                float x = 0f;
                if (kb.aKey.isPressed) x -= 1f;
                if (kb.dKey.isPressed) x += 1f;
                return Mathf.Clamp(x, -1f, 1f);
            }
            else
            {
                float x = 0f;
                if (kb.leftArrowKey.isPressed) x -= 1f;
                if (kb.rightArrowKey.isPressed) x += 1f;
                return Mathf.Clamp(x, -1f, 1f);
            }
        }

        bool ReadJumpPressed()
        {
            var kb = Keyboard.current;
            if (kb == null)
                return false;
            return team == TeamSide.Left ? kb.wKey.wasPressedThisFrame : kb.upArrowKey.wasPressedThisFrame;
        }

        bool ReadKickPressed()
        {
            var kb = Keyboard.current;
            if (kb == null)
                return false;
            return team == TeamSide.Left ? kb.leftShiftKey.wasPressedThisFrame : kb.rightCtrlKey.wasPressedThisFrame;
        }

        void TryKick()
        {
            var hits = Physics2D.OverlapCircleAll(transform.position, kickRadius);
            foreach (var h in hits)
            {
                if (!h.TryGetComponent(out Ball2D ball) || ball.Body == null)
                    continue;
                var toBall = (Vector2)ball.transform.position - (Vector2)transform.position;
                var raw = toBall.sqrMagnitude > 0.0001f ? toBall.normalized : Vector2.right;
                var towardGoal = new Vector2(team == TeamSide.Left ? 1f : -1f, 0.18f).normalized;
                var blended = Vector2.Lerp(raw, towardGoal, horizontalGroundKickBlend).normalized;
                var lift = new Vector2(kickLift.x, Mathf.Max(kickLift.y, 0.36f));
                var withLift = (blended + lift).normalized;
                ball.Body.AddForce(withLift * kickImpulse, ForceMode2D.Impulse);
                var v = ball.Body.linearVelocity;
                if (v.y > 10.2f)
                    ball.Body.linearVelocity = new Vector2(v.x, 10.2f);
                PlayKickAudio();
                break;
            }
        }

#if UNITY_EDITOR
        void AutoAssignAudioFxInEditor()
        {
            kickClip ??= UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_SoccerStars/Audio/Kick.wav");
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

        void PlayKickAudio()
        {
            if (kickClip == null)
                return;
            EnsureAudioSource();
            _audioSource.PlayOneShot(kickClip, kickAudioVolume);
        }

        public bool IsGroundedForVisuals()
        {
            return IsGrounded();
        }

        public void NotifyHeadContact()
        {
            EnsureVisualAnimator();
            _visualAnimator?.TriggerHeadPulse();
        }

        void EnsureVisualAnimator()
        {
            if (_visualAnimator != null)
                return;

            _visualAnimator = GetComponent<PlayerVisualAnimator2D>();
            if (_visualAnimator == null)
                _visualAnimator = gameObject.AddComponent<PlayerVisualAnimator2D>();
        }

        public void ConfigureHeadOnlyBallContact(Ball2D ball)
        {
            if (ball == null || ball.Collider == null)
                return;

            EnsureHeadHitbox();
            foreach (var col in GetComponentsInChildren<Collider2D>(true))
            {
                if (col == null || col == ball.Collider)
                    continue;
                Physics2D.IgnoreCollision(col, ball.Collider, false);
            }
        }

        void EnsureHeadHitbox()
        {
            if (!headOnlyBallControl)
                return;

            if (_headHitbox == null)
            {
                var existing = transform.Find("HeadHitbox");
                var go = existing != null ? existing.gameObject : new GameObject("HeadHitbox");
                go.transform.SetParent(transform, false);
                _headHitbox = go.GetComponent<PlayerHeadHitbox2D>();
                if (_headHitbox == null)
                    _headHitbox = go.AddComponent<PlayerHeadHitbox2D>();
                _headCollider = go.GetComponent<CircleCollider2D>();
                if (_headCollider == null)
                    _headCollider = go.AddComponent<CircleCollider2D>();
            }
            else if (_headCollider == null)
                _headCollider = _headHitbox.GetComponent<CircleCollider2D>();

            _headHitbox.Bind(this);
            _headCollider.isTrigger = false;
            UpdateHeadHitboxShape();
        }

        void UpdateHeadHitboxShape()
        {
            if (_headCollider == null)
                return;

            var worldCenter = (Vector2)transform.position + Vector2.up * 0.75f;
            var radius = headRadiusWorld;
            if (_spriteRenderer != null && _spriteRenderer.sprite != null)
            {
                var b = _spriteRenderer.bounds;
                worldCenter = new Vector2(b.center.x, b.min.y + b.size.y * headCenterHeight);
                radius = Mathf.Clamp(Mathf.Min(b.size.x * 0.32f, b.size.y * 0.23f), 0.48f, headRadiusWorld);
            }

            _headCollider.transform.position = worldCenter;
            var scale = _headCollider.transform.lossyScale;
            var maxScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), 0.0001f);
            _headCollider.radius = radius / maxScale;
            _headCollider.offset = Vector2.zero;
        }

        void ClampInsideField()
        {
            if (!clampToFieldBounds || _rb == null)
                return;

            var halfWidth = _mainCollider != null ? _mainCollider.bounds.extents.x : 0f;
            var left = minX + halfWidth;
            var right = maxX - halfWidth;
            if (left > right)
            {
                left = minX;
                right = maxX;
            }

            var pos = _rb.position;
            var clampedX = Mathf.Clamp(pos.x, left, right);
            if (Mathf.Approximately(clampedX, pos.x))
                return;

            _rb.position = new Vector2(clampedX, pos.y);
            var v = _rb.linearVelocity;
            if ((pos.x < left && v.x < 0f) || (pos.x > right && v.x > 0f))
                v.x = 0f;
            _rb.linearVelocity = v;
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, kickRadius);
            Gizmos.color = Color.green;
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null)
            {
                var b = sr.bounds;
                var radius = Mathf.Clamp(Mathf.Min(b.size.x * 0.32f, b.size.y * 0.23f), 0.48f, headRadiusWorld);
                Gizmos.DrawWireSphere(new Vector3(b.center.x, b.min.y + b.size.y * headCenterHeight, transform.position.z), radius);
            }
            if (clampToFieldBounds)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(new Vector3(minX, transform.position.y - 2f, 0f), new Vector3(minX, transform.position.y + 3f, 0f));
                Gizmos.DrawLine(new Vector3(maxX, transform.position.y - 2f, 0f), new Vector3(maxX, transform.position.y + 3f, 0f));
            }
        }
#endif
    }

    public sealed class PlayerHeadHitbox2D : MonoBehaviour
    {
        public PlayerController2D Player { get; private set; }

        public void Bind(PlayerController2D player)
        {
            Player = player;
        }
    }
}
