using System;
using System.Collections.Generic;
using UnityEngine;

namespace DinoFight.Vfx
{
    public enum VfxId { HitLight, HitHeavy, GuardHit, Parry, Dust, JumpRing, KnockOut, Sparkle, Poison, Explosion, IceBurst, EggShell, Splash, Fangs, Rubble, Bolt, Roar, FrostBreath, Shadow }

    /// <summary>Catálogo de efectos y su reserva de instancias por escena.</summary>
    public sealed class VfxLibrary : MonoBehaviour
    {
        [Serializable]
        private sealed class Entry
        {
            public VfxId id;
            public Sprite[] frames;
            public float framesPerSecond = 20f;
            public float scale = 1f;
        }

        [SerializeField] private List<Entry> entries = new();
        [SerializeField] private FlipbookEffect effectPrefab;

        private readonly Stack<FlipbookEffect> _idle = new();

        public void Play(VfxId id, Vector3 position, int facing = 1, float scale = 1f)
        {
            Entry entry = entries.Find(e => e.id == id);
            if (entry == null) return;
            FlipbookEffect effect = _idle.Count > 0 ? _idle.Pop() : Instantiate(effectPrefab, transform);
            effect.transform.position = position + Vector3.back * 0.35f;
            effect.transform.localScale = new Vector3(facing, 1f, 1f) * (entry.scale * scale);
            effect.Play(entry.frames, entry.framesPerSecond, Recycle);
        }

        private void Recycle(FlipbookEffect effect) => _idle.Push(effect);
    }
}
