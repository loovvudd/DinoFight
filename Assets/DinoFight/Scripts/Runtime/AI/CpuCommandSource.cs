using System.Collections.Generic;
using DinoFight.Input;
using UnityEngine;

namespace DinoFight.AI
{
    /// <summary>
    /// Juega con los mismos controles que una persona: cada cierto tiempo elige la táctica con más
    /// puntuación y la mantiene hasta la siguiente decisión.
    /// </summary>
    public sealed class CpuCommandSource : ICommandSource
    {
        private readonly CpuContext _context;
        private readonly List<ICpuBehaviour> _behaviours = new()
        {
            new RecoverBehaviour(), new DefendBehaviour(), new EvadeHazardBehaviour(), new StrikeBehaviour(),
            new ComboBehaviour(), new SpecialBehaviour(),
            new CollectBehaviour(), new ChaseBehaviour(), new SpaceBehaviour()
        };

        private ICpuBehaviour _current;
        private float _elapsed;
        private float _nextDecision;

        public CpuCommandSource(CpuContext context) => _context = context;

        public FighterCommand Read(float deltaTime)
        {
            var command = new FighterCommand();
            if (_context.Profile.Passive) return command;

            _elapsed += deltaTime;
            _nextDecision -= deltaTime;
            bool emergency = _context.IsOffStage && !(_current is RecoverBehaviour);
            if (_nextDecision <= 0f || emergency) Decide();
            _current.Drive(_context, _elapsed, ref command);
            return command;
        }

        private void Decide()
        {
            _nextDecision = _context.Profile.ReactionTime * Random.Range(0.7f, 1.3f);
            _context.ChooseRival();
            ICpuBehaviour best = null;
            float bestScore = float.NegativeInfinity;
            foreach (ICpuBehaviour behaviour in _behaviours)
            {
                float score = behaviour.Score(_context);
                if (score <= bestScore) continue;
                bestScore = score;
                best = behaviour;
            }
            // Un golpe siempre se vuelve a empezar; el resto de tácticas continúan si siguen siendo las mejores.
            if (best == _current && !(best is StrikeBehaviour)) return;
            _current = best;
            _elapsed = 0f;
            _current.Begin(_context);
        }
    }
}
