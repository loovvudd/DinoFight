using DinoFight.Data;
using UnityEngine;

namespace DinoFight.Fighters
{
    /// <summary>Dibuja al luchador: fotogramas, orientación, destellos y escala. Solo presentación.</summary>
    public sealed class FighterView : MonoBehaviour
    {
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");

        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer shield;
        [SerializeField] private Sprite[] shieldFrames;
        [SerializeField] private Transform squashPivot;
        [SerializeField, Min(1f)] private float squashRecovery = 12f;
        [SerializeField, Min(1f)] private float scaleSpeed = 6f;

        private MaterialPropertyBlock _properties;
        private SpriteClipSet _clips;
        private SpriteClip _clip;
        private float _clipTime;
        private float _progress = -1f;
        private Color _flash;
        private float _flashTime, _flashDuration;
        private Vector2 _squash = Vector2.one;
        private float _scale = 1f;
        private int _facing = 1;
        private bool _blinking;

        public float TargetScale { get; set; } = 1f;
        public Color Outline { get; set; } = Color.clear;

        public void Setup(SpriteClipSet clips)
        {
            _clips = clips;
            Play(FighterClip.Idle);
        }

        public void Play(FighterClip clip, bool restart = false)
        {
            _progress = -1f;
            if (_clip != null && _clip.Id == clip && !restart) return;
            _clip = _clips.Get(clip);
            _clipTime = 0f;
        }

        /// <summary>Muestra un clip atado al avance de una acción en vez de al reloj.</summary>
        public void Pose(FighterClip clip, float progress)
        {
            if (_clip == null || _clip.Id != clip) _clip = _clips.Get(clip);
            _progress = Mathf.Clamp01(progress);
        }

        public void Face(int direction) => _facing = direction;

        public void Flash(Color color, float duration)
        {
            _flash = color;
            _flashTime = _flashDuration = duration;
        }

        public void Squash(Vector2 scale) => _squash = scale;
        public void SetBlinking(bool value) => _blinking = value;

        public void SetVisible(bool visible)
        {
            body.enabled = visible;
            if (!visible) shield.enabled = false;
        }

        public void SetShield(bool visible, float ratio)
        {
            shield.enabled = visible;
            if (!visible) return;
            int frame = Mathf.FloorToInt(Time.time * 10f) % shieldFrames.Length;
            shield.sprite = shieldFrames[frame];
            shield.color = Color.Lerp(new Color(1f, 0.35f, 0.3f, 0.85f), new Color(1f, 1f, 1f, 0.85f), ratio);
            shield.transform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, ratio);
        }

        private void Awake() => _properties = new MaterialPropertyBlock();

        private void LateUpdate()
        {
            if (_clip == null) return;
            _clipTime += Time.deltaTime;
            body.sprite = _progress >= 0f ? _clip.FrameAtProgress(_progress) : _clip.FrameAt(_clipTime);

            _squash = Vector2.Lerp(_squash, Vector2.one, 1f - Mathf.Exp(-squashRecovery * Time.deltaTime));
            _scale = Mathf.MoveTowards(_scale, TargetScale, scaleSpeed * Time.deltaTime);
            squashPivot.localScale = new Vector3(_squash.x * _scale * _facing, _squash.y * _scale, 1f);

            ApplyColors();
        }

        private void ApplyColors()
        {
            _flashTime = Mathf.Max(0f, _flashTime - Time.unscaledDeltaTime);
            Color flash = _flash;
            flash.a = _flashDuration > 0f ? _flash.a * (_flashTime / _flashDuration) : 0f;

            body.GetPropertyBlock(_properties);
            _properties.SetColor(FlashColorId, flash);
            _properties.SetColor(OutlineColorId, Outline);
            body.SetPropertyBlock(_properties);
            body.color = _blinking && Mathf.Repeat(Time.time, 0.16f) < 0.08f ? new Color(1f, 1f, 1f, 0.35f) : Color.white;
        }
    }
}
