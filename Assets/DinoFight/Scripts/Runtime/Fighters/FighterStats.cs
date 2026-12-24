using System.Collections.Generic;
using DinoFight.Data;
using UnityEngine;

namespace DinoFight.Fighters
{
    /// <summary>Multiplicadores temporales que aplica un objeto.</summary>
    [System.Serializable]
    public struct StatModifier
    {
        public float power;
        public float speed;
        public float jump;
        public float scale;
        public float weight;
        [Tooltip("Menos de 1: cae más despacio.")]
        public float gravity;
        [Tooltip("Ritmo al que se recarga el especial.")]
        public float specialRate;
        public int extraAirJumps;
        [Tooltip("Los golpes hacen daño pero no lo mueven.")]
        public bool armored;

        public static StatModifier Identity => new() { power = 1f, speed = 1f, jump = 1f, scale = 1f, weight = 1f, gravity = 1f, specialRate = 1f };
    }

    /// <summary>Atributos base combinados con los modificadores activos.</summary>
    public sealed class FighterStats
    {
        private sealed class Entry
        {
            public object Source;
            public StatModifier Modifier;
            public float Remaining;
        }

        private readonly List<Entry> _entries = new();
        private StatModifier _total = StatModifier.Identity;

        public FighterAttributes Base { get; }
        public float RunSpeed => Base.runSpeed * _total.speed;
        public float SprintSpeed => RunSpeed * Base.sprintMultiplier;
        public float JumpSpeed => Base.jumpSpeed * _total.jump;
        public float DashSpeed => Base.dashSpeed * Mathf.Sqrt(_total.speed);
        public float Power => Base.power * _total.power;
        public float Weight => Base.weight * _total.weight;
        public float Scale => _total.scale;
        public float Gravity => _total.gravity;
        public float SpecialRate => _total.specialRate;
        public int AirJumps => Base.airJumps + _total.extraAirJumps;
        public bool Armored => _total.armored;

        /// <summary>Verdadero mientras dura el efecto de esa fuente.</summary>
        public bool Has(object source) => _entries.Exists(entry => entry.Source == source);

        public FighterStats(FighterAttributes attributes) => Base = attributes;

        /// <summary>Añade un modificador; si el mismo origen ya estaba activo, renueva su duración.</summary>
        public void Apply(object source, StatModifier modifier, float duration)
        {
            Entry entry = _entries.Find(e => e.Source == source);
            if (entry == null)
            {
                entry = new Entry { Source = source };
                _entries.Add(entry);
            }
            entry.Modifier = modifier;
            entry.Remaining = duration;
            Recalculate();
        }

        public void Tick(float deltaTime)
        {
            if (_entries.Count == 0) return;
            foreach (Entry entry in _entries) entry.Remaining -= deltaTime;
            if (_entries.RemoveAll(e => e.Remaining <= 0f) > 0) Recalculate();
        }

        public void Clear()
        {
            _entries.Clear();
            Recalculate();
        }

        private void Recalculate()
        {
            _total = StatModifier.Identity;
            foreach (Entry entry in _entries)
            {
                _total.power *= entry.Modifier.power;
                _total.speed *= entry.Modifier.speed;
                _total.jump *= entry.Modifier.jump;
                _total.scale *= entry.Modifier.scale;
                _total.weight *= entry.Modifier.weight;
                _total.gravity *= entry.Modifier.gravity;
                _total.specialRate *= entry.Modifier.specialRate;
                _total.extraAirJumps += entry.Modifier.extraAirJumps;
                _total.armored |= entry.Modifier.armored;
            }
        }
    }
}
