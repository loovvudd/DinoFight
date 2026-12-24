using System;
using UnityEngine;

namespace DinoFight.Fighters
{
    /// <summary>
    /// Daño acumulado en porcentaje. No elimina a nadie: cuanto más alto, más lejos sale despedido.
    /// </summary>
    public sealed class DamageMeter
    {
        public const float Max = 999f;

        public float Percent { get; private set; }

        public event Action<DamageMeter> Changed;

        public void Add(float amount) => Set(Percent + Mathf.Max(0f, amount));
        public void Heal(float amount) => Set(Percent - Mathf.Max(0f, amount));
        public void Clear() => Set(0f);

        private void Set(float value)
        {
            value = Mathf.Clamp(value, 0f, Max);
            if (Mathf.Approximately(value, Percent)) return;
            Percent = value;
            Changed?.Invoke(this);
        }
    }

    /// <summary>Golpes que un luchador lleva encajados sin poder reaccionar.</summary>
    public sealed class ComboCounter
    {
        public int Hits { get; private set; }
        public float Damage { get; private set; }

        /// <summary>Anota un golpe. Si la víctima ya podía defenderse, empieza un combo nuevo.</summary>
        public void Register(float damage, bool wasHelpless)
        {
            if (!wasHelpless) Clear();
            Hits++;
            Damage += damage;
        }

        public void Clear()
        {
            Hits = 0;
            Damage = 0f;
        }
    }

    /// <summary>Repetir siempre el mismo ataque le quita fuerza: premia variar los combos.</summary>
    public sealed class StaleMoves
    {
        private const int Memory = 5;
        private const float LossPerRepeat = 0.09f;

        private readonly object[] _recent = new object[Memory];
        private int _next;

        public float FactorFor(object move)
        {
            int repeats = 0;
            foreach (object used in _recent) if (ReferenceEquals(used, move)) repeats++;
            return 1f - repeats * LossPerRepeat;
        }

        public void Register(object move)
        {
            _recent[_next] = move;
            _next = (_next + 1) % Memory;
        }

        public void Clear() => Array.Clear(_recent, 0, Memory);
    }
}
