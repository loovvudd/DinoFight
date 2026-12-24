using UnityEngine;

namespace DinoFight.Items
{
    [CreateAssetMenu(menuName = "DinoFight/Items/Heal")]
    public sealed class HealEffect : ItemEffect
    {
        [SerializeField, Min(0f)] private float amount = 30f;

        public override void Apply(in ItemUse use)
        {
            use.Collector.Damage.Heal(amount);
        }
    }
}
