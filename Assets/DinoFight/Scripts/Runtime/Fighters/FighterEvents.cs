using System;
using DinoFight.Core;
using DinoFight.Data;
using UnityEngine;

namespace DinoFight.Fighters
{
    public readonly struct HitReport
    {
        public readonly HitOutcome Outcome;
        public readonly DamageInfo Damage;
        /// <summary>Nulo si lo golpeado no es un luchador.</summary>
        public readonly Fighter Victim;
        public HitReport(HitOutcome outcome, in DamageInfo damage, Fighter victim = null)
        {
            Outcome = outcome;
            Damage = damage;
            Victim = victim;
        }
    }

    /// <summary>
    /// Lo que le pasa a un luchador, contado hacia fuera. Sonido, efectos, cámara e interfaz se
    /// suscriben aquí: el combate no depende de ninguno de ellos.
    /// </summary>
    public sealed class FighterEvents
    {
        public event Action<AttackDefinition> AttackStarted;
        public event Action<AttackDefinition, HitReport> AttackLanded;
        public event Action<HitReport> HitReceived;
        public event Action<bool> Jumped;
        public event Action Landed;
        /// <summary>Se ha teletransportado y ya está en el sitio nuevo.</summary>
        public event Action Reappeared;
        public event Action Dashed;
        public event Action GuardRaised;
        public event Action GuardBroken;
        public event Action Hatched;
        public event Action<Vector3> KnockedOut;

        public void RaiseAttackStarted(AttackDefinition attack) => AttackStarted?.Invoke(attack);
        public void RaiseAttackLanded(AttackDefinition attack, in HitReport report) => AttackLanded?.Invoke(attack, report);
        public void RaiseHitReceived(in HitReport report) => HitReceived?.Invoke(report);
        public void RaiseJumped(bool inAir) => Jumped?.Invoke(inAir);
        public void RaiseLanded() => Landed?.Invoke();
        public void RaiseReappeared() => Reappeared?.Invoke();
        public void RaiseDashed() => Dashed?.Invoke();
        public void RaiseGuardRaised() => GuardRaised?.Invoke();
        public void RaiseGuardBroken() => GuardBroken?.Invoke();
        public void RaiseHatched() => Hatched?.Invoke();
        public void RaiseKnockedOut(Vector3 position) => KnockedOut?.Invoke(position);
    }
}
