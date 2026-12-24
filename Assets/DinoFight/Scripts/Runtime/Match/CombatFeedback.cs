using System.Collections.Generic;
using DinoFight.Audio;
using DinoFight.CameraRig;
using DinoFight.Core;
using DinoFight.Data;
using DinoFight.Fighters;
using DinoFight.Fighters.States;
using DinoFight.Vfx;
using UnityEngine;

namespace DinoFight.Match
{
    /// <summary>Convierte lo que ocurre en el combate en sonido, chispas, temblor y pausas de impacto.</summary>
    public sealed class CombatFeedback : MonoBehaviour
    {
        [SerializeField] private GameClock clock;
        [SerializeField] private BattleCamera battleCamera;
        [SerializeField] private VfxLibrary vfx;
        [SerializeField] private AudioChannel audioChannel;

        private const float TrailSpeed = 14f;
        private const float TrailInterval = 0.05f;

        private readonly List<Fighter> _fighters = new();
        private float _nextTrail;

        public void Register(Fighter fighter)
        {
            _fighters.Add(fighter);
            FighterEvents events = fighter.Events;
            events.AttackStarted += attack => OnAttackStarted(fighter, attack);
            events.AttackLanded += (attack, report) => OnAttackLanded(fighter, attack, report);
            events.HitReceived += report => OnHitReceived(report);
            events.Jumped += inAir => OnJumped(fighter, inAir);
            events.Landed += () => Burst(SoundCue.Land, VfxId.Dust, fighter.transform.position, fighter.Facing);
            events.Dashed += () => Burst(SoundCue.Dash, VfxId.Dust, fighter.transform.position, -fighter.Facing);
            events.Reappeared += () => vfx.Play(VfxId.Shadow, fighter.Center, fighter.Facing, fighter.Stats.Scale);
            events.GuardRaised += () => audioChannel.PlayCue(SoundCue.GuardUp);
            events.GuardBroken += () => OnGuardBroken(fighter);
            events.Hatched += () => Burst(SoundCue.Hatch, VfxId.EggShell, fighter.Center, fighter.Facing);
            events.KnockedOut += OnKnockedOut;
        }

        /// <summary>Estela de humo tras quien sale despedido con fuerza.</summary>
        private void Update()
        {
            if (Time.time < _nextTrail) return;
            _nextTrail = Time.time + TrailInterval;
            foreach (Fighter fighter in _fighters)
                if (fighter.State is HurtState && fighter.Motor.Velocity.magnitude > TrailSpeed)
                    vfx.Play(VfxId.Dust, fighter.Center, fighter.Facing);
        }

        private void OnAttackStarted(Fighter fighter, AttackDefinition attack)
        {
            audioChannel.PlayCue(attack.SwingCue);
            if (!fighter.Definition.Moveset.IsSpecial(attack)) return;
            fighter.View.Flash(fighter.Definition.ThemeColor, 0.35f);
            vfx.Play(attack.CastEffect, fighter.Center + Vector3.right * (0.5f * fighter.Facing), fighter.Facing, fighter.Stats.Scale);
        }

        private void OnAttackLanded(Fighter attacker, AttackDefinition attack, in HitReport report)
        {
            Vector3 point = report.Damage.Point;
            switch (report.Outcome)
            {
                case HitOutcome.Hit:
                    bool heavy = attack.Shake >= 0.45f;
                    Burst(attack.HitCue, heavy ? VfxId.HitHeavy : VfxId.HitLight, point, attacker.Facing);
                    Impact(attack.HitStop, attack.Shake);
                    break;
                case HitOutcome.Guarded:
                    Burst(SoundCue.GuardHit, VfxId.GuardHit, point, attacker.Facing);
                    Impact(attack.HitStop * 0.5f, attack.Shake * 0.4f);
                    break;
                case HitOutcome.Parried:
                    Burst(SoundCue.Parry, VfxId.Parry, point, attacker.Facing);
                    Impact(0.12f, 0.35f);
                    break;
            }
        }

        private void OnHitReceived(in HitReport report)
        {
            // Los golpes de luchadores ya se anuncian en AttackLanded; aquí solo se añade el sacudón común.
            if (report.Outcome == HitOutcome.Hit) battleCamera.AddTrauma(0.08f);
        }

        private void OnJumped(Fighter fighter, bool inAir)
        {
            audioChannel.PlayCue(inAir ? SoundCue.DoubleJump : SoundCue.Jump);
            vfx.Play(inAir ? VfxId.JumpRing : VfxId.Dust, fighter.transform.position, fighter.Facing);
        }

        private void OnGuardBroken(Fighter fighter)
        {
            Burst(SoundCue.GuardBreak, VfxId.GuardHit, fighter.Center, fighter.Facing, 1.6f);
            Impact(0.12f, 0.6f);
        }

        private void OnKnockedOut(Vector3 position)
        {
            Burst(SoundCue.KnockOut, VfxId.KnockOut, battleCamera.ClampToView(position), 1);
            Impact(0.16f, 0.9f);
        }

        private void Burst(SoundCue cue, VfxId effect, Vector3 position, int facing, float scale = 1f)
        {
            audioChannel.PlayCue(cue);
            vfx.Play(effect, position, facing, scale);
        }

        private void Impact(float hitStop, float shake)
        {
            clock.HitStop(hitStop);
            battleCamera.AddTrauma(shake);
        }
    }
}
