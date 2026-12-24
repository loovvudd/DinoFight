using DinoFight.Fighters;
using DinoFight.Vfx;
using UnityEngine;

namespace DinoFight.Items
{
    /// <summary>Un soplo de la era glacial: congela a los rivales cercanos.</summary>
    [CreateAssetMenu(menuName = "DinoFight/Items/Freeze")]
    public sealed class FreezeEffect : ItemEffect
    {
        [SerializeField, Min(0.1f)] private float radius = 5f;
        [SerializeField, Min(0.1f)] private float duration = 1.5f;

        public override void Apply(in ItemUse use)
        {
            foreach (Fighter rival in use.Rivals)
            {
                if (Vector3.Distance(rival.Center, use.Position) > radius || !rival.TryFreeze(duration, Glow)) continue;
                use.Vfx.Play(VfxId.IceBurst, rival.Center, 1, 1.3f);
            }
        }
    }
}
