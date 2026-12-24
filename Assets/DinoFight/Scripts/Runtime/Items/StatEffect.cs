using DinoFight.Fighters;
using UnityEngine;

namespace DinoFight.Items
{
    /// <summary>Potencia o debilita durante un tiempo (gigante, encogido...).</summary>
    [CreateAssetMenu(menuName = "DinoFight/Items/Stat Modifier")]
    public sealed class StatEffect : ItemEffect
    {
        [SerializeField] private StatModifier modifier = StatModifier.Identity;
        [SerializeField, Min(0.1f)] private float duration = 8f;

        public override void Apply(in ItemUse use)
        {
            use.Collector.Stats.Apply(this, modifier, duration);
            use.Collector.AirJumpsLeft += modifier.extraAirJumps;
        }
    }
}
