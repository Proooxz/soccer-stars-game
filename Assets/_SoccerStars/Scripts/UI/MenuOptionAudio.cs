using UnityEngine;
using UnityEngine.EventSystems;

namespace SoccerStars.UI
{
    public sealed class MenuOptionAudio : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, ISelectHandler
    {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.75f;

        static AudioSource _source;
        static float _lastPlayTime = -1f;

        public void OnPointerEnter(PointerEventData eventData) => Play();

        public void OnPointerClick(PointerEventData eventData) => Play();

        public void OnSelect(BaseEventData eventData) => Play();

        void Play()
        {
            if (clip == null)
                return;

            var now = Time.unscaledTime;
            if (now - _lastPlayTime < 0.045f)
                return;
            _lastPlayTime = now;

            EnsureSource();
            _source.PlayOneShot(clip, volume);
        }

        static void EnsureSource()
        {
            if (_source != null)
                return;

            var go = new GameObject("SoccerStars_MenuOptionAudio");
            DontDestroyOnLoad(go);
            _source = go.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
        }
    }
}
