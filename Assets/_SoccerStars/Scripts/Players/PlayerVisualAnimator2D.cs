using SoccerStars.Core;
using UnityEngine;

namespace SoccerStars.Players
{
    [DefaultExecutionOrder(80)]
    public sealed class PlayerVisualAnimator2D : MonoBehaviour
    {
        [Header("Runtime Visual")]
        public bool useVisualProxy = true;

        [Header("Motion")]
        public float idleBobAmount = 0.025f;
        public float runBobAmount = 0.09f;
        public float runBobSpeed = 10f;
        public float maxRunTilt = 7f;
        public float jumpStretch = 0.08f;

        [Header("Actions")]
        public float kickDuration = 0.18f;
        public float kickTilt = 15f;
        public float headPulseDuration = 0.14f;

        PlayerController2D _player;
        SpriteRenderer _sourceRenderer;
        SpriteRenderer _visualRenderer;
        Transform _visualTransform;
        float _kickTimer;
        float _headPulseTimer;
        float _kickDirection = 1f;

        void Awake()
        {
            _player = GetComponent<PlayerController2D>();
            _sourceRenderer = GetComponent<SpriteRenderer>();
        }

        void Start()
        {
            EnsureVisualProxy();
        }

        void LateUpdate()
        {
            EnsureVisualProxy();
            if (_visualRenderer == null || _visualTransform == null || _player == null || _player.Body == null)
                return;

            SyncVisualRenderer();
            TickTimers();
            AnimateVisual();
        }

        public void TriggerKick(float direction)
        {
            _kickDirection = Mathf.Approximately(direction, 0f) ? TeamForwardDirection() : Mathf.Sign(direction);
            _kickTimer = Mathf.Max(kickDuration, 0.05f);
        }

        public void TriggerHeadPulse()
        {
            _headPulseTimer = Mathf.Max(headPulseDuration, 0.05f);
        }

        void EnsureVisualProxy()
        {
            if (!useVisualProxy)
            {
                _visualRenderer = _sourceRenderer;
                _visualTransform = transform;
                return;
            }

            if (_visualRenderer != null && _visualTransform != null)
                return;

            if (_sourceRenderer == null)
                _sourceRenderer = GetComponent<SpriteRenderer>();
            if (_sourceRenderer == null)
                return;

            var existing = transform.Find("AnimatedVisual");
            var visualGo = existing != null ? existing.gameObject : new GameObject("AnimatedVisual");
            visualGo.transform.SetParent(transform, false);

            _visualTransform = visualGo.transform;
            _visualRenderer = visualGo.GetComponent<SpriteRenderer>();
            if (_visualRenderer == null)
                _visualRenderer = visualGo.AddComponent<SpriteRenderer>();

            SyncVisualRenderer();
            _sourceRenderer.enabled = false;
        }

        void SyncVisualRenderer()
        {
            if (_sourceRenderer == null || _visualRenderer == null || _visualRenderer == _sourceRenderer)
                return;

            _visualRenderer.sprite = _sourceRenderer.sprite;
            _visualRenderer.color = _sourceRenderer.color;
            _visualRenderer.flipX = _sourceRenderer.flipX;
            _visualRenderer.sortingLayerID = _sourceRenderer.sortingLayerID;
            _visualRenderer.sortingOrder = _sourceRenderer.sortingOrder;
            _visualRenderer.maskInteraction = _sourceRenderer.maskInteraction;
        }

        void TickTimers()
        {
            var dt = Time.deltaTime;
            _kickTimer = Mathf.Max(0f, _kickTimer - dt);
            _headPulseTimer = Mathf.Max(0f, _headPulseTimer - dt);
        }

        void AnimateVisual()
        {
            var velocity = _player.Body.linearVelocity;
            var horizontalSpeed = Mathf.Abs(velocity.x);
            var grounded = _player.IsGroundedForVisuals();
            var moving = horizontalSpeed > 0.15f;

            var bobSpeed = moving ? runBobSpeed : runBobSpeed * 0.45f;
            var bobAmount = moving ? runBobAmount : idleBobAmount;
            var bob = grounded ? Mathf.Abs(Mathf.Sin(Time.time * bobSpeed)) * bobAmount : 0f;

            var scale = Vector3.one;
            var zRot = 0f;
            var offset = new Vector3(0f, bob, 0f);

            if (moving && grounded)
                zRot += -Mathf.Sign(velocity.x) * Mathf.Lerp(2f, maxRunTilt, Mathf.Clamp01(horizontalSpeed / _player.moveSpeed));

            if (!grounded)
            {
                scale = new Vector3(1f - jumpStretch * 0.45f, 1f + jumpStretch, 1f);
                var jumpDir = Mathf.Approximately(velocity.x, 0f) ? TeamForwardDirection() : velocity.x;
                zRot += -Mathf.Sign(jumpDir) * maxRunTilt * 0.5f;
            }

            if (_kickTimer > 0f)
            {
                var t = 1f - (_kickTimer / Mathf.Max(kickDuration, 0.05f));
                var punch = Mathf.Sin(t * Mathf.PI);
                zRot += -_kickDirection * kickTilt * punch;
                offset += new Vector3(_kickDirection * 0.08f * punch, 0.03f * punch, 0f);
                scale.x += 0.06f * punch;
                scale.y -= 0.035f * punch;
            }

            if (_headPulseTimer > 0f)
            {
                var t = 1f - (_headPulseTimer / Mathf.Max(headPulseDuration, 0.05f));
                var pulse = Mathf.Sin(t * Mathf.PI);
                offset += Vector3.up * 0.08f * pulse;
                scale.x += 0.035f * pulse;
                scale.y += 0.055f * pulse;
                zRot += TeamForwardDirection() * 3f * pulse;
            }

            _visualTransform.localPosition = offset;
            _visualTransform.localRotation = Quaternion.Euler(0f, 0f, zRot);
            _visualTransform.localScale = scale;
        }

        float TeamForwardDirection()
        {
            return _player != null && _player.team == TeamSide.Right ? -1f : 1f;
        }
    }
}
