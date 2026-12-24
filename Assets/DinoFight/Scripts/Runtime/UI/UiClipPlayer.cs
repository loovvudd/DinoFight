using DinoFight.Data;
using UnityEngine;
using UnityEngine.UI;

namespace DinoFight.UI
{
    /// <summary>Muestra una animación de dinosaurio dentro de la interfaz.</summary>
    [RequireComponent(typeof(Image))]
    public sealed class UiClipPlayer : MonoBehaviour
    {
        [SerializeField] private Image image;

        private SpriteClip _clip;
        private SpriteClip _next;
        private float _time;

        public void Play(SpriteClipSet clips, FighterClip clip)
        {
            _clip = clips.Get(clip);
            _next = null;
            _time = 0f;
            image.enabled = true;
            image.sprite = _clip.FrameAt(0f);
        }

        /// <summary>Reproduce una animación entera y sigue con otra.</summary>
        public void Play(SpriteClipSet clips, FighterClip first, FighterClip next)
        {
            Play(clips, first);
            _next = clips.Get(next);
        }

        /// <summary>Imagen fija, sin animación.</summary>
        public void Show(Sprite sprite)
        {
            _clip = _next = null;
            image.enabled = true;
            image.sprite = sprite;
        }

        private void Update()
        {
            if (_clip == null) return;
            _time += Time.unscaledDeltaTime;
            if (_next != null && _time >= _clip.Duration)
            {
                _time -= _clip.Duration;
                _clip = _next;
                _next = null;
            }
            image.sprite = _clip.FrameAt(_time);
        }

        private void Reset() => image = GetComponent<Image>();
    }
}
