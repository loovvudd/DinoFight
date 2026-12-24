using System;
using System.Collections.Generic;
using UnityEngine;

namespace DinoFight.Match
{
    /// <summary>Vidas de cada jugador y regla de victoria: gana el último en pie. No depende de la escena.</summary>
    public sealed class MatchScore
    {
        public const int Draw = -1;

        private readonly int[] _stocks;
        private readonly bool _endless;

        public event Action<int, int> StocksChanged;

        /// <param name="playing">Qué plazas participan; las demás empiezan sin vidas.</param>
        public MatchScore(int stocks, IReadOnlyList<bool> playing, bool endless = false)
        {
            _stocks = new int[playing.Count];
            for (int i = 0; i < _stocks.Length; i++) _stocks[i] = playing[i] ? stocks : 0;
            _endless = endless;
        }

        public int GetStocks(int slot) => _stocks[slot];

        /// <summary>Resta una vida. Devuelve verdadero si al jugador le quedan más.</summary>
        public bool LoseStock(int slot)
        {
            if (_endless) return true;
            _stocks[slot] = Mathf.Max(0, _stocks[slot] - 1);
            StocksChanged?.Invoke(slot, _stocks[slot]);
            return _stocks[slot] > 0;
        }

        /// <summary>Verdadero si solo queda uno con vidas (o ninguno, y entonces es empate).</summary>
        public bool TryGetLastStanding(out int winner)
        {
            winner = Draw;
            int alive = 0;
            for (int i = 0; i < _stocks.Length; i++)
            {
                if (_stocks[i] <= 0) continue;
                alive++;
                winner = i;
            }
            return alive <= 1;
        }

        /// <summary>Ganador al acabarse el tiempo: más vidas y, si empatan, menos daño acumulado.</summary>
        public int ResolveTimeout(IReadOnlyList<float> percents)
        {
            int best = Draw;
            bool tied = false;
            for (int i = 0; i < _stocks.Length; i++)
            {
                if (_stocks[i] <= 0) continue;
                int comparison = best == Draw ? 1 : Compare(i, best, percents);
                if (comparison > 0)
                {
                    best = i;
                    tied = false;
                }
                else if (comparison == 0) tied = true;
            }
            return tied ? Draw : best;
        }

        private int Compare(int a, int b, IReadOnlyList<float> percents)
        {
            if (_stocks[a] != _stocks[b]) return _stocks[a].CompareTo(_stocks[b]);
            return Mathf.Abs(percents[a] - percents[b]) < 0.5f ? 0 : percents[b].CompareTo(percents[a]);
        }
    }
}
