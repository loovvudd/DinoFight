using System.Collections.Generic;
using UnityEngine;

namespace DinoFight.Core
{
    /// <summary>Encuentra a quién puede golpear una esfera, sin repetir a nadie.</summary>
    public static class AreaQuery
    {
        private static readonly Collider[] Overlaps = new Collider[16];

        public static void Targets(Vector3 center, float radius, List<IDamageable> results)
        {
            results.Clear();
            int count = Physics.OverlapSphereNonAlloc(center, radius, Overlaps, Layers.Hurtbox, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var target = Overlaps[i].GetComponentInParent<IDamageable>();
                if (target != null && !results.Contains(target)) results.Add(target);
            }
        }
    }
}
