using System.Collections.Generic;
using DinoFight.Audio;
using DinoFight.Fighters;
using DinoFight.Vfx;
using UnityEngine;

namespace DinoFight.Items
{
    /// <summary>Circunstancias en las que se recoge un objeto: quién, contra quién y con qué recursos.</summary>
    public readonly struct ItemUse
    {
        private readonly IReadOnlyList<Fighter> _fighters;

        public Fighter Collector { get; }
        public Vector3 Position { get; }
        public Transform Root { get; }
        public VfxLibrary Vfx { get; }
        public AudioChannel Audio { get; }

        public ItemUse(Fighter collector, IReadOnlyList<Fighter> fighters, Vector3 position, Transform root, VfxLibrary vfx, AudioChannel audio)
        {
            Collector = collector;
            _fighters = fighters;
            Position = position;
            Root = root;
            Vfx = vfx;
            Audio = audio;
        }

        public IEnumerable<Fighter> Rivals
        {
            get
            {
                foreach (Fighter fighter in _fighters)
                    if (fighter != Collector && !fighter.IsKnockedOut) yield return fighter;
            }
        }
    }
}
