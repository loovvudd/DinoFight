using DinoFight.Core;
using UnityEngine;

namespace DinoFight.Fighters
{
    /// <summary>Reglas del lanzamiento: cuánto vuela y cuánto tarda en recuperarse quien recibe un golpe.</summary>
    public static class Launch
    {
        /// <summary>A partir de esta velocidad la víctima sale dando vueltas.</summary>
        public const float TumbleSpeed = 10f;

        // Ajuste global: sube para eliminar antes, baja para alargar los combates.
        private const float GrowthScale = 1.22f;
        private const float MaxSpeed = 42f;
        private const float InfluenceDegrees = 16f;
        private const float StunPerSpeed = 0.018f;
        private const float StunFreeSpeed = 6f;
        private const float StunLossPerHit = 0.07f;
        private const float MinStunFactor = 0.45f;

        /// <summary>Velocidad de salida. Crece con el porcentaje y baja con el peso.</summary>
        public static Vector2 Velocity(in DamageInfo hit, float percent, float weight, bool airborne)
        {
            Vector2 knockback = hit.Knockback;
            if (hit.Spike && airborne) knockback.y = -Mathf.Abs(knockback.y);
            float growth = 1f + hit.KnockbackGrowth * GrowthScale * percent / 100f;
            return Vector2.ClampMagnitude(knockback * (growth / weight), MaxSpeed);
        }

        /// <summary>
        /// Influencia direccional: la palanca de la víctima desvía unos grados el ángulo, pero no la fuerza.
        /// Solo cuenta la parte perpendicular a la trayectoria.
        /// </summary>
        public static Vector2 Influence(Vector2 velocity, Vector2 stick)
        {
            if (velocity.sqrMagnitude < 0.01f) return velocity;
            Vector2 direction = velocity.normalized;
            float side = Mathf.Clamp(direction.x * stick.y - direction.y * stick.x, -1f, 1f);
            return Quaternion.Euler(0f, 0f, side * InfluenceDegrees) * velocity;
        }

        /// <summary>Tiempo sin control. Se acorta en combos largos para que ninguno sea infinito.</summary>
        public static float Hitstun(float baseSeconds, float speed, int comboHits)
        {
            float factor = Mathf.Max(MinStunFactor, 1f - StunLossPerHit * Mathf.Max(0, comboHits - 1));
            return (baseSeconds + Mathf.Max(0f, speed - StunFreeSpeed) * StunPerSpeed) * factor;
        }
    }
}
