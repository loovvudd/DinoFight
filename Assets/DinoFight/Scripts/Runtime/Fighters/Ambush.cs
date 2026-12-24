using System.Collections.Generic;
using DinoFight.Core;
using UnityEngine;

namespace DinoFight.Fighters
{
    /// <summary>Paso entre sombras: aparece a la espalda del rival más cercano, o un poco más allá si no hay ninguno.</summary>
    public static class Ambush
    {
        private const float BehindDistance = 0.85f;
        private const float BlindStep = 2.4f;

        private static readonly List<IDamageable> Targets = new();

        public static void Execute(Fighter fighter, float range)
        {
            Fighter rival = FindNearest(fighter, range);
            Vector3 from = fighter.transform.position;
            if (rival == null) fighter.Motor.Teleport(SafeSpot(from + Vector3.right * (BlindStep * fighter.Facing), from));
            else
            {
                Vector3 target = rival.transform.position;
                float side = target.x >= from.x ? 1f : -1f;
                Vector3 near = target - Vector3.right * (side * BehindDistance);
                fighter.Motor.Teleport(SafeSpot(target + Vector3.right * (side * BehindDistance), near));
                fighter.Face(target.x - fighter.transform.position.x);
            }
            fighter.Events.RaiseReappeared();
        }

        private static Fighter FindNearest(Fighter fighter, float range)
        {
            AreaQuery.Targets(fighter.Center, range, Targets);
            Fighter best = null;
            float bestDistance = float.MaxValue;
            foreach (IDamageable target in Targets)
            {
                if (target is not Fighter rival || rival == fighter || !rival.State.CanBeHit) continue;
                float distance = Vector3.Distance(rival.Center, fighter.Center);
                if (distance >= bestDistance) continue;
                best = rival;
                bestDistance = distance;
            }
            return best;
        }

        /// <summary>No aparece sobre el vacío: si no hay suelo debajo, usa la alternativa.</summary>
        private static Vector3 SafeSpot(Vector3 wanted, Vector3 fallback) =>
            Physics.Raycast(wanted + Vector3.up * 0.3f, Vector3.down, 12f, Layers.Walkable, QueryTriggerInteraction.Ignore) ? wanted : fallback;
    }
}
