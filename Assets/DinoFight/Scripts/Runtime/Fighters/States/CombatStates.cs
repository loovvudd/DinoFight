using System.Collections.Generic;
using DinoFight.Core;
using DinoFight.Data;
using UnityEngine;

namespace DinoFight.Fighters.States
{
    /// <summary>
    /// Un ataque en curso. Si acierta se puede cancelar en un salto, una embestida u otro ataque que
    /// no se haya usado ya en la misma cadena: así se construyen los combos. Fallar o ser bloqueado
    /// obliga a terminar la animación. Mantener pulsado el botón enlaza con el movimiento especial.
    /// </summary>
    public sealed class AttackState : FighterState
    {
        private const float GroundFriction = 28f;
        // Cancelar en el aire da un salto más corto, para seguir a la altura del rival.
        private const float ChaseHop = 0.72f;
        private const float SpecialDelay = 0.03f;

        private readonly HashSet<AttackDefinition> _chain = new();
        private AttackDefinition _attack;
        private bool _landed;
        private bool _connected;
        private bool _fired;
        private bool _surging;

        public AttackState(Fighter fighter) : base(fighter) { }

        /// <summary>Verdadero tras acertar: el ataque ya se puede encadenar con otra acción.</summary>
        public bool CanCancel => _connected;

        public bool IsArmored => _attack.Armored;
        public bool IsSpecial => Fighter.Definition.Moveset.IsSpecial(_attack);
        /// <summary>El especial tiene otra parte a la espera de que se vuelva a pulsar atacar.</summary>
        public bool HasSpecialFollowUp => IsSpecial && _attack.FollowUp != null;

        private AttackDefinition Special => Fighter.Definition.Moveset.special;

        public AttackState With(AttackDefinition attack)
        {
            _chain.Clear();
            return Continue(attack);
        }

        public bool WasUsedInChain(AttackDefinition attack) => _chain.Contains(attack);

        private AttackState Continue(AttackDefinition attack)
        {
            _attack = attack;
            return this;
        }

        protected override void OnEnter()
        {
            // Empezar en el suelo un ataque que cae en picado equivale a haber aterrizado ya.
            _landed = Motor.IsGrounded;
            _connected = _fired = _surging = false;
            _chain.Add(_attack);
            Fighter.Hitbox.Begin(_attack);
            if (_attack.LoopClip) Fighter.View.Play(_attack.Clip, true);

            Vector2 velocity = Motor.Velocity;
            velocity.x += _attack.SelfVelocity.x * Fighter.Facing;
            if (_attack.OverrideVertical) velocity.y = _attack.SelfVelocity.y;
            Motor.Velocity = velocity;
            if (_attack.Invulnerable) Fighter.MakeInvulnerable(_attack.Startup + _attack.Active);
            if (IsSpecial)
            {
                Fighter.SpendSpecial();
                Fighter.Input.ConsumeHold();
            }
            Fighter.Events.RaiseAttackStarted(_attack);
        }

        protected override void OnTick(float deltaTime)
        {
            if (Motor.IsGrounded) Motor.Accelerate(0f, GroundFriction * Motor.Grip, deltaTime);
            else if (!_attack.OverrideVertical)
                Motor.Accelerate(Fighter.Input.Current.Move.x * Fighter.Stats.RunSpeed, 18f, deltaTime);

            if (TrySpecial() || TryFollowUp() || (_connected && TryCancel())) return;

            bool diving = _attack.ActiveUntilLanding && !_landed;
            if (diving && Elapsed >= _attack.Startup)
                Motor.Velocity = new Vector2(Motor.Velocity.x * 0.9f, -15f);

            bool active = Elapsed >= _attack.Startup && (diving || Elapsed < _attack.Startup + _attack.Active);
            Surge(active);
            if (active && !diving) Fire();
            if (!_attack.LoopClip) Fighter.View.Pose(_attack.Clip, diving ? Mathf.Min(Elapsed / _attack.Duration, 0.99f) : Elapsed / _attack.Duration);

            if (!diving && Elapsed >= _attack.Duration) ReturnToNeutral();
            else if (active) Fighter.Hitbox.Sweep();
        }

        /// <summary>Arrastre a velocidad constante mientras dura la parte activa.</summary>
        private void Surge(bool active)
        {
            if (_attack.ActiveVelocity == Vector2.zero || (!active && !_surging)) return;
            float speed = active ? _attack.ActiveVelocity.x : Fighter.Stats.RunSpeed * 0.6f;
            Motor.Velocity = new Vector2(speed * Fighter.Facing, _attack.ActiveVelocity.y);
            _surging = active;
        }

        private void Fire()
        {
            if (_fired) return;
            _fired = true;
            if (_attack.AmbushRange > 0f) Ambush.Execute(Fighter, _attack.AmbushRange);
            if (_attack.Projectile == null) return;
            Launch(Fighter.Facing);
            if (_attack.BothSides) Launch(-Fighter.Facing);
        }

        private void Launch(int direction)
        {
            var offset = new Vector3(_attack.ProjectileOffset.x * direction, _attack.ProjectileOffset.y);
            Object.Instantiate(_attack.Projectile, Fighter.transform.position + offset * Fighter.Stats.Scale, Quaternion.identity)
                .Launch(Fighter, _attack, direction);
        }

        /// <summary>El golpe normal sale primero; si el botón sigue pulsado, se convierte en el especial.</summary>
        private bool TrySpecial()
        {
            if (IsSpecial || !WantsSpecial || Elapsed < _attack.Startup + SpecialDelay) return false;
            Fighter.Face(Fighter.Input.Current.Move.x);
            Fighter.ChangeState(Continue(Special));
            return true;
        }

        /// <summary>La caja de golpe avisa de que este ataque ha hecho daño (un bloqueo no cuenta).</summary>
        public void ConfirmHit(AttackDefinition attack) => _connected |= attack == _attack;

        /// <summary>Cadena de golpes básicos: basta con volver a pulsar atacar sin dirección.</summary>
        private bool TryFollowUp()
        {
            if (HasSpecialFollowUp)
            {
                // Se elige la dirección de nuevo, así que se puede volver sobre los propios pasos.
                if (Elapsed < _attack.Startup + _attack.Active || !Fighter.Input.HasAttack) return false;
                ChainInto(_attack.FollowUp);
                return true;
            }
            bool ready = _connected || Elapsed >= _attack.Startup + _attack.Active;
            if (_attack.FollowUp == null || !ready || !Fighter.Input.HasAttack || !Motor.IsGrounded) return false;
            if (ChooseAttack() != Fighter.Definition.Moveset.neutral) return false;
            ChainInto(_attack.FollowUp);
            return true;
        }

        private bool TryCancel()
        {
            if (Fighter.Input.HasJump && (Motor.IsGrounded || Fighter.AirJumpsLeft > 0))
            {
                Fighter.Input.ConsumeJump();
                bool inAir = !Motor.IsGrounded;
                if (inAir) Fighter.AirJumpsLeft--;
                Jump(inAir, inAir ? ChaseHop : 1f);
                Fighter.ChangeState(States.Air);
                return true;
            }
            if (TryDash()) return true;
            if (!Fighter.Input.HasAttack || HasSpecialFollowUp) return false;
            AttackDefinition next = ChooseAttack();
            if (_chain.Contains(next)) return false;
            ChainInto(next);
            return true;
        }

        private void ChainInto(AttackDefinition next)
        {
            CommitAttack(next);
            Fighter.ChangeState(Continue(next));
        }

        public override void OnLanded()
        {
            if (!_attack.ActiveUntilLanding)
            {
                // Un especial no se interrumpe por tocar el suelo.
                if (IsSpecial) return;
                Fighter.ChangeState(States.Ground.FromLanding());
                return;
            }
            _landed = true;
            Fire();
            Fighter.Hitbox.Sweep();
            Fighter.ChangeState(States.Ground.FromLanding());
        }
    }

    /// <summary>
    /// Bloqueo: reduce los golpes a cambio de guardia. Levantarlo justo a tiempo desvía el ataque
    /// sin coste y deja aturdido al rival.
    /// </summary>
    public sealed class GuardState : FighterState
    {
        private const float ParryWindow = 0.12f;
        private const float ChipDamage = 0.1f;
        private const float PushFactor = 0.45f;
        private const float HitPoseTime = 0.18f;
        private const float BreakStun = 1.6f;

        private float _hitPose;

        public GuardState(Fighter fighter) : base(fighter) { }

        protected override void OnEnter()
        {
            _hitPose = 0f;
            Fighter.Events.RaiseGuardRaised();
        }

        public override void Exit() => Fighter.View.SetShield(false, 0f);

        public override HitOutcome ResolveHit(in DamageInfo hit)
        {
            if (hit.Unblockable) return HitOutcome.Hit;
            if (Elapsed <= ParryWindow)
            {
                Fighter.View.Flash(new Color(0.6f, 1f, 1f), 0.25f);
                return HitOutcome.Parried;
            }

            Fighter.Guard.Absorb(hit.GuardDamage);
            Fighter.Damage.Add(hit.Damage * ChipDamage);
            Motor.Velocity = new Vector2(hit.Knockback.x * PushFactor, 0f);
            _hitPose = HitPoseTime;
            return HitOutcome.Guarded;
        }

        protected override void OnTick(float deltaTime)
        {
            Fighter.Guard.Hold(deltaTime);
            if (Fighter.Guard.IsEmpty)
            {
                Fighter.Events.RaiseGuardBroken();
                Fighter.ChangeState(States.Stunned.With(BreakStun));
                return;
            }

            _hitPose -= deltaTime;
            Motor.Accelerate(0f, 40f * Motor.Grip, deltaTime);
            Fighter.View.SetShield(true, Fighter.Guard.Ratio);
            if (_hitPose > 0f) Fighter.View.Pose(FighterClip.GuardHit, 1f - _hitPose / HitPoseTime);
            else Fighter.View.Play(FighterClip.Guard);

            if (!Motor.IsGrounded)
            {
                Fighter.ChangeState(States.Air);
                return;
            }
            if (_hitPose > 0f) return;
            if (Fighter.Input.ConsumeJump())
            {
                Jump(false);
                Fighter.ChangeState(States.Air);
            }
            else if (TryDash()) return;
            else if (!Fighter.Input.Current.GuardHeld) ReturnToNeutral();
        }
    }

    public sealed class HurtState : FighterState
    {
        private const float TumbleFriction = 12f;
        private const float GroundFriction = 22f;
        private const float AirDrag = 5f;

        private float _duration;
        private bool _tumbling;

        public HurtState(Fighter fighter) : base(fighter) { }

        public override bool IsHelpless => true;

        public HurtState With(float duration)
        {
            _duration = duration;
            return this;
        }

        protected override void OnEnter()
        {
            _tumbling = Motor.Velocity.magnitude > Launch.TumbleSpeed;
            Fighter.View.Play(_tumbling ? FighterClip.Tumble : FighterClip.Hurt, true);
        }

        protected override void OnTick(float deltaTime)
        {
            float friction = !Motor.IsGrounded ? AirDrag : _tumbling ? TumbleFriction : GroundFriction;
            Motor.Accelerate(0f, friction * Motor.Grip, deltaTime);
            if (Elapsed >= _duration) ReturnToNeutral();
        }
    }

    /// <summary>Indefenso durante un tiempo: guardia rota o ataque desviado.</summary>
    public sealed class StunnedState : FighterState
    {
        private float _duration;

        public StunnedState(Fighter fighter) : base(fighter) { }

        public override bool IsHelpless => true;

        public StunnedState With(float duration)
        {
            _duration = duration;
            return this;
        }

        protected override void OnEnter() => Fighter.View.Play(FighterClip.Dizzy, true);

        protected override void OnTick(float deltaTime)
        {
            Motor.Accelerate(0f, 30f, deltaTime);
            if (Elapsed < _duration) return;
            Fighter.Guard.Add(Fighter.Guard.Max * 0.5f);
            ReturnToNeutral();
        }
    }
}
