using System;
using UnityEngine;

namespace DinoFight.Data
{
    [Serializable]
    public sealed class SpriteClip
    {
        [SerializeField] private FighterClip id;
        [SerializeField] private Sprite[] frames;
        [SerializeField, Min(1f)] private float framesPerSecond = 10f;
        [SerializeField] private bool loop;

        public FighterClip Id => id;
        public int FrameCount => frames.Length;
        public float FramesPerSecond => framesPerSecond;
        public bool Loop => loop;
        public float Duration => frames.Length / framesPerSecond;

        public SpriteClip(FighterClip id, Sprite[] frames, float framesPerSecond, bool loop)
        {
            this.id = id;
            this.frames = frames;
            this.framesPerSecond = framesPerSecond;
            this.loop = loop;
        }

        public Sprite FrameAt(float time)
        {
            int index = Mathf.FloorToInt(time * framesPerSecond);
            index = loop ? index % frames.Length : Mathf.Min(index, frames.Length - 1);
            return frames[index];
        }

        /// <summary>Fotograma según el avance normalizado de una acción (0-1).</summary>
        public Sprite FrameAtProgress(float progress) =>
            frames[Mathf.Clamp(Mathf.FloorToInt(progress * frames.Length), 0, frames.Length - 1)];
    }

    /// <summary>Conjunto de animaciones por fotogramas de un personaje.</summary>
    [CreateAssetMenu(menuName = "DinoFight/Sprite Clip Set")]
    public sealed class SpriteClipSet : ScriptableObject
    {
        [SerializeField] private SpriteClip[] clips = Array.Empty<SpriteClip>();

        public SpriteClip Get(FighterClip id)
        {
            foreach (SpriteClip clip in clips)
                if (clip.Id == id) return clip;
            throw new ArgumentException($"{name} no tiene la animación {id}", nameof(id));
        }

        public void SetClips(SpriteClip[] value) => clips = value;
    }
}
