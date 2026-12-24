using DinoFight.Data;
using UnityEngine;

namespace DinoFight.Stage
{
    /// <summary>Dinosaurio decorativo que repite una animación.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SceneryDino : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer sprite;
        [SerializeField] private SpriteClipSet clips;
        [SerializeField] private FighterClip clip = FighterClip.Idle;
        [SerializeField] private float timeOffset;

        private void Update() => sprite.sprite = clips.Get(clip).FrameAt(Time.time + timeOffset);
        private void Reset() => sprite = GetComponent<SpriteRenderer>();
    }
}
