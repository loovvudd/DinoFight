using System;
using UnityEngine;

namespace DinoFight.Vfx
{
    /// <summary>Reproduce una secuencia de sprites una vez y se devuelve a la reserva.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class FlipbookEffect : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer sprite;

        private Sprite[] _frames;
        private float _rate;
        private float _time;
        private Action<FlipbookEffect> _finished;

        public void Play(Sprite[] frames, float framesPerSecond, Action<FlipbookEffect> finished)
        {
            _frames = frames;
            _rate = framesPerSecond;
            _time = 0f;
            _finished = finished;
            sprite.sprite = frames[0];
            gameObject.SetActive(true);
        }

        private void Update()
        {
            // Tiempo real: las chispas siguen vivas durante la congelación del impacto.
            _time += Time.timeScale > 0f ? Time.unscaledDeltaTime : 0f;
            int index = Mathf.FloorToInt(_time * _rate);
            if (index < _frames.Length)
            {
                sprite.sprite = _frames[index];
                return;
            }
            gameObject.SetActive(false);
            _finished?.Invoke(this);
        }

        private void Reset() => sprite = GetComponent<SpriteRenderer>();
    }
}
