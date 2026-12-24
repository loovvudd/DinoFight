using DinoFight.Audio;
using DinoFight.Fighters;
using DinoFight.Stage;
using DinoFight.Vfx;
using UnityEngine;

namespace DinoFight.Items
{
    /// <summary>Llama a una lluvia de meteoritos sobre los rivales. A quien lo recoge no le hacen daño.</summary>
    [CreateAssetMenu(menuName = "DinoFight/Items/Meteor Shower")]
    public sealed class MeteorShowerEffect : ItemEffect
    {
        [SerializeField] private FallingHazard meteorPrefab;
        [SerializeField, Min(1)] private int perRival = 3;
        [SerializeField, Min(0f)] private float spread = 1.6f;
        [SerializeField] private float height = 10f;
        [SerializeField, Min(0f)] private float stagger = 3f;
        [SerializeField] private float lowestY = -8f;

        public override void Apply(in ItemUse use)
        {
            VfxLibrary vfx = use.Vfx;
            AudioChannel audio = use.Audio;
            foreach (Fighter rival in use.Rivals)
                for (int i = 0; i < perRival; i++)
                {
                    float x = rival.transform.position.x + (i == 0 ? 0f : Random.Range(-spread, spread));
                    FallingHazard meteor = Instantiate(meteorPrefab, new Vector3(x, height + i * stagger, 0f), Quaternion.identity, use.Root);
                    meteor.Launch(lowestY, use.Collector);
                    meteor.Finished += hazard =>
                    {
                        vfx.Play(VfxId.Explosion, hazard.transform.position);
                        audio.PlayCue(SoundCue.Explosion);
                    };
                }
        }
    }
}
