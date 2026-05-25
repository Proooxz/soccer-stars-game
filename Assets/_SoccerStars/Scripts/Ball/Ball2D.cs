using UnityEngine;
using SoccerStars.Players;

namespace SoccerStars.Ball
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class Ball2D : MonoBehaviour
    {
        public Rigidbody2D Body { get; private set; }
        public Collider2D Collider { get; private set; }

        [Header("Soccer Heads Feel")]
        public float maxSpeed = 18f;
        public float playerContactImpulse = 6.1f;
        public float playerVelocityBoost = 0.38f;
        public float upwardContactBias = 0.84f;
        public float spinOnContact = 75f;
        public bool autoScalePixelPackBall = true;
        public float targetPixelPackRadius = 0.66f;
        public float groundBounceVelocity = 9.0f;
        public float bodyBounceVelocity = 9.35f;
        public float bodySideImpulse = 1.8f;

        [Header("Contact FX")]
        public Sprite headImpactFx;
        public Sprite bodyImpactFx;
        public Sprite groundDustFx;
        public Sprite speedLinesFx;
        [Min(0.05f)] public float contactFxLifetime = 0.22f;
        public float contactFxScale = 1f;

        [Header("Audio FX")]
        public AudioClip headHitClip;
        public AudioClip bodyHitClip;
        public AudioClip groundBounceClip;
        [Range(0f, 1f)] public float contactAudioVolume = 0.65f;

        static PhysicsMaterial2D _sharedBallMaterial;
        AudioSource _audioSource;
        float _lastHeadContactTime = -1f;
        float _lastBodyBounceTime = -1f;
        float _lastGroundBounceTime = -1f;

        void Awake()
        {
            Body = GetComponent<Rigidbody2D>();
            Collider = GetComponent<Collider2D>();
#if UNITY_EDITOR
            AutoAssignContactFxInEditor();
            AutoAssignAudioFxInEditor();
#endif
            EnsureAudioSource();
            targetPixelPackRadius = Mathf.Max(targetPixelPackRadius, 0.66f);
            ApplyPixelPackScaleIfNeeded();
            maxSpeed = Mathf.Max(maxSpeed, 18f);
            playerContactImpulse = Mathf.Max(playerContactImpulse, 6.1f);
            playerVelocityBoost = Mathf.Max(playerVelocityBoost, 0.38f);
            upwardContactBias = Mathf.Max(upwardContactBias, 0.84f);
            spinOnContact = Mathf.Max(spinOnContact, 75f);
            groundBounceVelocity = Mathf.Max(groundBounceVelocity, 9.0f);
            bodyBounceVelocity = Mathf.Max(bodyBounceVelocity, 9.35f);
            bodySideImpulse = Mathf.Max(bodySideImpulse, 1.8f);
            Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            Body.interpolation = RigidbodyInterpolation2D.Interpolate;
            Body.mass = Mathf.Clamp(Body.mass, 0.48f, 0.72f);
            Body.gravityScale = Mathf.Max(Body.gravityScale, 2.35f);
            Body.linearDamping = 0.08f;
            Body.angularDamping = 0.05f;
            if (_sharedBallMaterial == null)
            {
                _sharedBallMaterial = new PhysicsMaterial2D("SoccerHeadsBall")
                {
                    friction = 0.04f,
                    bounciness = 0.48f
                };
            }

            Body.sharedMaterial = _sharedBallMaterial;
            var circ = Collider as CircleCollider2D;
            if (circ != null)
                circ.sharedMaterial = _sharedBallMaterial;
        }

        void ApplyPixelPackScaleIfNeeded()
        {
            if (!autoScalePixelPackBall)
                return;

            var sr = GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null || !sr.sprite.name.StartsWith("Bola", System.StringComparison.OrdinalIgnoreCase))
                return;

            var e = Mathf.Max(sr.sprite.bounds.extents.x, sr.sprite.bounds.extents.y, 0.01f);
            var s = Mathf.Max(0.01f, targetPixelPackRadius / e);
            transform.localScale = new Vector3(s, s, transform.localScale.z);
        }

#if UNITY_EDITOR
        void AutoAssignContactFxInEditor()
        {
            const string folder = "Assets/_SoccerStars/Art/ExtractedPack";
            headImpactFx ??= UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/FxHeadImpact.png");
            bodyImpactFx ??= UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/FxSpark.png");
            groundDustFx ??= UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/FxDust.png");
            speedLinesFx ??= UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/FxSpeedLines.png");
        }

        void AutoAssignAudioFxInEditor()
        {
            const string folder = "Assets/_SoccerStars/Audio";
            headHitClip ??= UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"{folder}/HeadHit.wav");
            bodyHitClip ??= UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"{folder}/Kick.wav");
            groundBounceClip ??= UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"{folder}/Bounce.wav");
        }
#endif

        void FixedUpdate()
        {
            if (Body == null || !Body.simulated)
                return;

            var speed = Body.linearVelocity.magnitude;
            if (speed > maxSpeed)
                Body.linearVelocity = Body.linearVelocity.normalized * maxSpeed;
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            ApplyCollisionResponse(collision);
        }

        void OnCollisionStay2D(Collision2D collision)
        {
            ApplyCollisionResponse(collision);
        }

        void ApplyCollisionResponse(Collision2D collision)
        {
            if (Body == null)
                return;

            var headHitbox = collision.collider.GetComponent<PlayerHeadHitbox2D>();
            if (headHitbox != null && headHitbox.Player != null)
            {
                ApplyHeadContact(collision, headHitbox);
                return;
            }

            var player = collision.rigidbody != null ? collision.rigidbody.GetComponent<PlayerController2D>() : null;
            if (player != null)
            {
                ApplyBodyBounce(collision, player);
                return;
            }

            if (IsGroundContact(collision))
                ApplyGroundBounce(collision);
        }

        void ApplyHeadContact(Collision2D collision, PlayerHeadHitbox2D headHitbox)
        {
            if (Body == null || collision.rigidbody == null)
                return;

            var player = headHitbox.Player;
            if (Time.time - _lastHeadContactTime < 0.08f)
                return;

            _lastHeadContactTime = Time.time;
            var playerBody = player.Body;
            if (playerBody == null)
                return;

            var toBall = Body.position - (Vector2)headHitbox.transform.position;
            var dir = toBall.sqrMagnitude > 0.0001f ? toBall.normalized : Vector2.up;
            var liftBias = Mathf.Lerp(0.08f, upwardContactBias, Mathf.InverseLerp(-0.1f, 0.8f, dir.y));
            dir = new Vector2(dir.x * 1.28f, dir.y + liftBias).normalized;

            var playerVelocity = playerBody.linearVelocity;
            var approach = Mathf.Max(0f, Vector2.Dot(playerVelocity - Body.linearVelocity, dir));
            var impulse = playerContactImpulse + approach * playerVelocityBoost;

            if (Mathf.Abs(playerVelocity.x) > 0.2f)
                Body.AddForce(Vector2.right * (Mathf.Sign(playerVelocity.x) * 1.35f), ForceMode2D.Impulse);

            Body.AddForce(dir * impulse, ForceMode2D.Impulse);
            Body.angularVelocity += -dir.x * spinOnContact;
            player.NotifyHeadContact();
            PlayContactAudio(headHitClip, 1f);
            SpawnContactFx(headImpactFx, ContactPoint(collision), 1f, false);
            SpawnContactFx(speedLinesFx, Body.position, 0.9f, true);
        }

        void ApplyBodyBounce(Collision2D collision, PlayerController2D player)
        {
            if (Time.time - _lastBodyBounceTime < 0.1f || player == null || player.Body == null)
                return;

            _lastBodyBounceTime = Time.time;
            var v = Body.linearVelocity;
            var side = Mathf.Sign(Body.position.x - player.Body.position.x);
            if (Mathf.Approximately(side, 0f))
                side = player.team == SoccerStars.Core.TeamSide.Left ? 1f : -1f;

            v.x = Mathf.Clamp(v.x + side * bodySideImpulse, -maxSpeed * 0.75f, maxSpeed * 0.75f);
            v.y = Mathf.Max(v.y, bodyBounceVelocity);
            Body.linearVelocity = v;
            Body.angularVelocity += -side * spinOnContact * 0.45f;
            PlayContactAudio(bodyHitClip != null ? bodyHitClip : headHitClip, 0.9f);
            SpawnContactFx(bodyImpactFx != null ? bodyImpactFx : headImpactFx, ContactPoint(collision), 0.85f, false);
        }

        bool IsGroundContact(Collision2D collision)
        {
            for (var i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y > 0.45f)
                    return true;
            }

            return false;
        }

        void ApplyGroundBounce(Collision2D collision)
        {
            if (Time.time - _lastGroundBounceTime < 0.08f)
                return;

            _lastGroundBounceTime = Time.time;
            var v = Body.linearVelocity;
            if (v.y < groundBounceVelocity)
                Body.linearVelocity = new Vector2(v.x, groundBounceVelocity);
            PlayContactAudio(groundBounceClip, 0.7f);
            SpawnContactFx(groundDustFx, ContactPoint(collision), 0.8f, false);
        }

        Vector2 ContactPoint(Collision2D collision)
        {
            return collision.contactCount > 0 ? collision.GetContact(0).point : Body.position;
        }

        void SpawnContactFx(Sprite sprite, Vector2 position, float scale, bool alignToVelocity)
        {
            if (sprite == null)
                return;

            var go = new GameObject("BallContactFx");
            go.transform.position = new Vector3(position.x, position.y, transform.position.z - 0.2f);
            go.transform.localScale = Vector3.one * Mathf.Max(0.05f, contactFxScale * scale);
            if (alignToVelocity && Body != null && Body.linearVelocity.sqrMagnitude > 0.01f)
            {
                var v = Body.linearVelocity;
                go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
            }

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 40;
            Destroy(go, contactFxLifetime);
        }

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

        void PlayContactAudio(AudioClip clip, float volumeScale)
        {
            if (clip == null)
                return;
            EnsureAudioSource();
            _audioSource.PlayOneShot(clip, Mathf.Clamp01(contactAudioVolume * volumeScale));
        }

        public void FreezeInPlace()
        {
            if (Body == null)
                return;

            Body.linearVelocity = Vector2.zero;
            Body.angularVelocity = 0f;
            Body.simulated = false;
        }

        public void ResetBall(Vector2 position, bool clearVelocity = true)
        {
            if (Body == null)
                Body = GetComponent<Rigidbody2D>();

            Body.simulated = true;
            Body.position = position;
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            if (!clearVelocity)
                return;
            Body.linearVelocity = Vector2.zero;
            Body.angularVelocity = 0f;
        }
    }
}
