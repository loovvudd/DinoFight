using UnityEngine;

namespace DinoFight.Items
{
    /// <summary>Enciende un huevo volcánico que revienta poco después y no distingue bandos.</summary>
    [CreateAssetMenu(menuName = "DinoFight/Items/Bomb")]
    public sealed class BombEffect : ItemEffect
    {
        [SerializeField] private TimedBomb bombPrefab;

        public override void Apply(in ItemUse use) =>
            Instantiate(bombPrefab, use.Position, Quaternion.identity, use.Root).Arm(use.Vfx, use.Audio);
    }
}
