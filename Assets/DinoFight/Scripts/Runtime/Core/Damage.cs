using UnityEngine;

namespace DinoFight.Core
{
    public enum HitOutcome { Ignored, Hit, Guarded, Parried }

    /// <summary>Todo lo que un golpe necesita comunicar a quien lo recibe.</summary>
    public readonly struct DamageInfo
    {
        public readonly float Damage;
        public readonly float GuardDamage;
        /// <summary>Velocidad de empuje en espacio de mundo (X ya incluye la dirección).</summary>
        public readonly Vector2 Knockback;
        /// <summary>Cuánto crece el empuje por cada 100 % de daño acumulado de la víctima.</summary>
        public readonly float KnockbackGrowth;
        public readonly float Hitstun;
        public readonly Vector3 Point;
        public readonly bool Unblockable;
        /// <summary>Si la víctima está en el aire, la lanza hacia abajo.</summary>
        public readonly bool Spike;
        /// <summary>Segundos que deja congelada a la víctima en vez de lanzarla.</summary>
        public readonly float Freeze;

        public DamageInfo(float damage, float guardDamage, Vector2 knockback, float knockbackGrowth,
            float hitstun, Vector3 point, bool unblockable = false, bool spike = false, float freeze = 0f)
        {
            Damage = damage;
            GuardDamage = guardDamage;
            Knockback = knockback;
            KnockbackGrowth = knockbackGrowth;
            Hitstun = hitstun;
            Point = point;
            Unblockable = unblockable;
            Spike = spike;
            Freeze = freeze;
        }
    }

    /// <summary>Cualquier cosa que pueda recibir golpes.</summary>
    public interface IDamageable
    {
        HitOutcome ReceiveHit(in DamageInfo hit);
    }
}
