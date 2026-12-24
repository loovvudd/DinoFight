using DinoFight.Core;
using DinoFight.Data;
using UnityEngine;

namespace DinoFight.Fighters.States
{
    /// <summary>Un comportamiento exclusivo del luchador (andar, atacar, cubrirse...).</summary>
    public abstract class FighterState
    {
        private const float SpecialHoldTime = 0.16f;

        protected readonly Fighter Fighter;

        protected FighterState(Fighter fighter) => Fighter = fighter;

        protected FighterMotor Motor => Fighter.Motor;
        protected FighterStates States => Fighter.States;
        protected float Elapsed { get; private set; }

        /// <summary>Falso si los golpes atraviesan al luchador en este estado.</summary>
        public virtual bool CanBeHit => true;

        /// <summary>Verdadero si el luchador es libre de decidir su siguiente acción.</summary>
        public virtual bool IsActionable => false;

        /// <summary>Verdadero si no puede defenderse: los golpes que reciba continúan el combo.</summary>
        public virtual bool IsHelpless => false;

        public void Enter()
        {
            Elapsed = 0f;
            OnEnter();
        }

        public void Tick(float deltaTime)
        {
            Elapsed += deltaTime;
            OnTick(deltaTime);
        }

        public virtual void Exit() { }
        public virtual void OnLanded() { }
        public virtual HitOutcome ResolveHit(in DamageInfo hit) => HitOutcome.Hit;

        protected abstract void OnEnter();
        protected abstract void OnTick(float deltaTime);

        protected void ReturnToNeutral() =>
            Fighter.ChangeState(Motor.IsGrounded ? (FighterState)States.Ground : States.Air);

        /// <summary>
        /// Atacar mantenido con el especial cargado. Vale desde cualquier estado libre, para que aterrizar
        /// a mitad de la pulsación no la estropee.
        /// </summary>
        protected bool WantsSpecial => Fighter.IsSpecialReady && Fighter.Input.AttackHeldTime >= SpecialHoldTime;

        protected bool TryAttack()
        {
            if (WantsSpecial)
            {
                Fighter.Face(Fighter.Input.Current.Move.x);
                Fighter.ChangeState(States.Attack.With(Fighter.Definition.Moveset.special));
                return true;
            }
            if (!Fighter.Input.HasAttack) return false;
            AttackDefinition attack = ChooseAttack();
            CommitAttack(attack);
            Fighter.ChangeState(States.Attack.With(attack));
            return true;
        }

        /// <summary>Ataque que saldría ahora mismo con la dirección pulsada.</summary>
        protected AttackDefinition ChooseAttack()
        {
            Vector2 direction = Fighter.Input.Current.Move;
            // El gancho aéreo sirve para volver al escenario: solo uno por salto.
            if (!Motor.IsGrounded && direction.y > 0.5f && !Fighter.HasRecovery) direction = Vector2.zero;
            return Fighter.Definition.Moveset.Select(Motor.IsGrounded, direction);
        }

        /// <summary>Gasta la pulsación (y el gancho aéreo, si es el caso) y encara al luchador.</summary>
        protected void CommitAttack(AttackDefinition attack)
        {
            Fighter.Input.ConsumeAttack();
            Fighter.Face(Fighter.Input.Current.Move.x);
            if (!Motor.IsGrounded && attack == Fighter.Definition.Moveset.up) Fighter.TryUseRecovery();
        }

        protected bool TryDash()
        {
            bool inAir = !Motor.IsGrounded;
            if (!States.Dash.IsReady || (inAir && !Fighter.HasAirDash) || !Fighter.Input.ConsumeDash()) return false;
            if (inAir) Fighter.SpendAirDash();
            Fighter.ChangeState(States.Dash);
            return true;
        }

        protected void Jump(bool inAir, float strength = 1f)
        {
            Vector2 velocity = Motor.Velocity;
            velocity.y = Fighter.Stats.JumpSpeed * (inAir ? 0.92f : 1f) * strength;
            if (inAir) velocity.x = Fighter.Input.Current.Move.x * Fighter.Stats.RunSpeed;
            Motor.Velocity = velocity;
            Fighter.View.Squash(new Vector2(0.82f, 1.2f));
            Fighter.Events.RaiseJumped(inAir);
        }
    }

    /// <summary>Instancias reutilizables de los estados de un luchador.</summary>
    public sealed class FighterStates
    {
        public GroundState Ground { get; }
        public AirState Air { get; }
        public AttackState Attack { get; }
        public GuardState Guard { get; }
        public DashState Dash { get; }
        public HurtState Hurt { get; }
        public StunnedState Stunned { get; }
        public KnockedOutState KnockedOut { get; }
        public HatchingState Hatching { get; }
        public VictoryState Victory { get; }

        public FighterStates(Fighter fighter)
        {
            Ground = new GroundState(fighter);
            Air = new AirState(fighter);
            Attack = new AttackState(fighter);
            Guard = new GuardState(fighter);
            Dash = new DashState(fighter);
            Hurt = new HurtState(fighter);
            Stunned = new StunnedState(fighter);
            KnockedOut = new KnockedOutState(fighter);
            Hatching = new HatchingState(fighter);
            Victory = new VictoryState(fighter);
        }
    }
}
