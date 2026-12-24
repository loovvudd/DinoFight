using DinoFight.Audio;
using UnityEngine;

namespace DinoFight.Items
{
    /// <summary>
    /// Qué hace un objeto al recogerlo. Para crear uno nuevo basta con heredar de esta clase:
    /// ni el generador ni los luchadores cambian.
    /// </summary>
    public abstract class ItemEffect : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private string description;
        [SerializeField] private Sprite icon;
        [SerializeField] private Color glow = Color.white;
        [SerializeField] private SoundCue cue = SoundCue.Pickup;
        [SerializeField] private bool harmful;
        [Tooltip("Cuanto mayor, más a menudo aparece.")]
        [SerializeField, Min(0f)] private float weight = 1f;

        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public Color Glow => glow;
        public SoundCue Cue => cue;
        public bool Harmful => harmful;
        public float Weight => weight;

        public abstract void Apply(in ItemUse use);
    }
}
