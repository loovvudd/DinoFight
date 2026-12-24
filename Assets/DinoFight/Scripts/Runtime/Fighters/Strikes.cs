using DinoFight.Core;
using DinoFight.Data;
using DinoFight.Fighters.States;
using UnityEngine;

namespace DinoFight.Fighters
{
    /// <summary>Reglas comunes a cualquier golpe de un luchador, venga de su cuerpo o de un proyectil.</summary>
    public static class Strikes
    {
        private const float ParryStun = 0.7f;

        public static DamageInfo CreateHit(Fighter owner, AttackDefinition attack, int direction, Vector3 point)
        {
            float power = owner.Stats.Power * owner.Stale.FactorFor(attack);
            var knockback = new Vector2(attack.Knockback.x * direction, attack.Knockback.y);
            return new DamageInfo(attack.Damage * power, attack.GuardDamage * power,
                knockback * Mathf.Sqrt(power), attack.KnockbackGrowth, attack.Hitstun, point, spike: attack.Spike, freeze: attack.Freeze);
        }

        /// <param name="melee">Un golpe cuerpo a cuerpo desviado aturde a quien lo dio; un proyectil no.</param>
        public static HitOutcome Apply(Fighter owner, IDamageable target, AttackDefinition attack, in DamageInfo hit, bool melee)
        {
            HitOutcome outcome = target.ReceiveHit(hit);
            if (outcome == HitOutcome.Ignored) return outcome;

            owner.Events.RaiseAttackLanded(attack, new HitReport(outcome, hit, target as Fighter));
            if (outcome == HitOutcome.Parried && melee) owner.ChangeState(owner.States.Stunned.With(ParryStun));
            if (outcome != HitOutcome.Hit) return outcome;
            owner.Stale.Register(attack);
            if (owner.State is AttackState state) state.ConfirmHit(attack);
            return outcome;
        }
    }
}
