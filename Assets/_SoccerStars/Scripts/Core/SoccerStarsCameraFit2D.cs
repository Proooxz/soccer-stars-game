using UnityEngine;

namespace SoccerStars.Core
{
    /// <summary>
    /// Mantém a câmera ortográfica a mostrar todo o campo: em rácios "altos" (ex.: retrato)
    /// a largura visível cai; este script aumenta orthographicSize até caber metade da largura alvo.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class SoccerStarsCameraFit2D : MonoBehaviour
    {
        [Tooltip("Metade da largura do mundo a mostrar (campo + bancadas ~19).")]
        public float halfVisibleWorldWidth = 19f;

        [Tooltip("Metade da altura mínima do mundo (céu + relvado ~11).")]
        public float halfVisibleWorldHeight = 11f;

        public bool fitBackdropWidth = false;
        public float backdropHorizontalPadding = 0.35f;
        public bool stretchBackdropToCameraWidth = true;

        Camera _cam;
        SpriteRenderer _backdrop;

        void Awake()
        {
            _cam = GetComponent<Camera>();
        }

        void LateUpdate()
        {
            if (_cam == null || !_cam.orthographic)
                return;
            var aspect = Mathf.Max(_cam.aspect, 0.05f);
            var targetHalfWidth = halfVisibleWorldWidth;
            if (fitBackdropWidth)
            {
                if (_backdrop == null)
                    _backdrop = GameObject.Find("StadiumBackdrop")?.GetComponent<SpriteRenderer>();
                if (_backdrop != null)
                    targetHalfWidth = Mathf.Max(targetHalfWidth, _backdrop.bounds.extents.x + backdropHorizontalPadding);
            }

            var sizeForWidth = targetHalfWidth / aspect;
            _cam.orthographicSize = Mathf.Max(halfVisibleWorldHeight, sizeForWidth);
            FitBackdropToCameraWidth(aspect);
        }

        void FitBackdropToCameraWidth(float aspect)
        {
            if (!stretchBackdropToCameraWidth)
                return;

            if (_backdrop == null)
                _backdrop = GameObject.Find("StadiumBackdrop")?.GetComponent<SpriteRenderer>();
            if (_backdrop == null || _backdrop.sprite == null)
                return;

            var spriteWidth = _backdrop.sprite.bounds.size.x;
            if (spriteWidth <= 0.001f)
                return;

            var visibleWidth = _cam.orthographicSize * aspect * 2f;
            var scale = _backdrop.transform.localScale;
            scale.x = visibleWidth / spriteWidth;
            _backdrop.transform.localScale = scale;
        }
    }
}
