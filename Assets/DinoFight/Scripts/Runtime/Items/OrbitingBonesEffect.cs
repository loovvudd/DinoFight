using UnityEngine;

namespace DinoFight.Items
{
    /// <summary>Unas costillas giran alrededor de quien lo recoge y golpean a quien se acerque.</summary>
    [CreateAssetMenu(menuName = "DinoFight/Items/Orbiting Bones")]
    public sealed class OrbitingBonesEffect : ItemEffect
    {
        [SerializeField] private OrbitingBones bonesPrefab;
        [SerializeField, Min(0.1f)] private float duration = 7f;

        public override void Apply(in ItemUse use) =>
            Instantiate(bonesPrefab, use.Collector.Center, Quaternion.identity, use.Root).Attach(use.Collector, duration, use.Vfx, use.Audio);
    }
}
