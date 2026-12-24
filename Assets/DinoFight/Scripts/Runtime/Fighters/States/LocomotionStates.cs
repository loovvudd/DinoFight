using DinoFight.Data;
using DinoFight.Input;
using UnityEngine;

namespace DinoFight.Fighters.States
{
    public sealed class GroundState : FighterState
    {
        private const float Acceleration = 60f;
        private const float Braking = 70f;
        private const float LandPoseTime = 0.1f;
        // Margen para que «abajo + atacar» salga también encima de una plataforma.
        private const float DropDelay = 0.09f;

        private bool _justLanded;
        private float _downTime;

        public GroundState(Fighter fighter) : base(fighter) { }

        public override bool IsActionable => true;

        public GroundState FromLanding()
        {
            _justLanded = true;
            return this;
        }

        protected override void OnEnter() => _downTime = 0f;
        public override void Exit() => _justLanded = false;

        protected override void OnTick(float deltaTime)
        {
            FighterCommand command = Fighter.Input.Current;
            if (!Motor.IsGrounded)
            {
                Fighter.ChangeState(States.Air.WithCoyoteTime());
                return;
            }
            _downTime = command.Move.y < -0.6f && !command.GuardHeld ? _downTime + deltaTime : 0f;
            if (_downTime > DropDelay && !Fighter.Input.HasAttack && Motor.TryDropThrough())
            {
                Fighter.ChangeState(States.Air);
                return;
            }
            if (Fighter.Input.ConsumeJump())
            {
                Jump(false);
                Fighter.ChangeState(States.Air);
                return;
            }
            if (TryDash() || TryAttack()) return;
            if (command.GuardHeld && !Fighter.Guard.IsEmpty)
            {
                Fighter.ChangeState(States.Guard);
                return;
            }
            Move(command, deltaTime);
        }

        private void Move(in FighterCommand command, float deltaTime)
        {
            float input = Mathf.Abs(command.Move.x) > 0.2f ? command.Move.x : 0f;
            bool sprinting = command.DashHeld && input != 0f;
            float speed = sprinting ? Fighter.Stats.SprintSpeed : Fighter.Stats.RunSpeed;
            float rate = (input != 0f ? Acceleration : Braking) * Motor.Grip;
            Motor.Accelerate(input * speed, rate, deltaTime);
            Fighter.Face(input);

            if (input != 0f) Fighter.View.Play(sprinting ? FighterClip.Run : FighterClip.Walk);
            else if (_justLanded && Elapsed < LandPoseTime) Fighter.View.Pose(FighterClip.Land, Elapsed / LandPoseTime);
            else Fighter.View.Play(FighterClip.Idle);
        }
    }

    public sealed class AirState : FighterState
    {
        private const float Acceleration = 34f;
        // Quien sale despedido conserva parte del impulso al recuperar el control.
        private const float OverspeedBraking = 14f;
        private const float CoyoteTime = 0.1f;
        private const float ShortHopFactor = 0.5f;
        private const float FastFallSpeed = 13f;

        private float _coyote;
        private bool _canCutJump;

        public AirState(Fighter fighter) : base(fighter) { }

        public override bool IsActionable => true;

        public AirState WithCoyoteTime()
        {
            _coyote = CoyoteTime;
            return this;
        }

        protected override void OnEnter() => _canCutJump = Motor.Velocity.y > 0f;
        public override void Exit() => _coyote = 0f;
        public override void OnLanded() => Fighter.ChangeState(States.Ground.FromLanding());

        protected override void OnTick(float deltaTime)
        {
            _coyote -= deltaTime;
            FighterCommand command = Fighter.Input.Current;

            if (Fighter.Input.ConsumeJump()) TryJump();
            if (TryDash() || TryAttack()) return;

            bool overspeed = Mathf.Abs(Motor.Velocity.x) > Fighter.Stats.SprintSpeed;
            Motor.Accelerate(command.Move.x * Fighter.Stats.RunSpeed, overspeed ? OverspeedBraking : Acceleration, deltaTime);
            Fighter.Face(command.Move.x);
            ShapeJump(command);
            Fighter.View.Play(Motor.Velocity.y > 0f ? FighterClip.Rise : FighterClip.Fall);
        }

        private void TryJump()
        {
            if (_coyote > 0f) Jump(false);
            else if (Fighter.AirJumpsLeft > 0)
            {
                Fighter.AirJumpsLeft--;
                Jump(true);
            }
            else return;
            _coyote = 0f;
            _canCutJump = true;
        }

        /// <summary>Soltar el salto lo acorta; pulsar abajo acelera la caída.</summary>
        private void ShapeJump(in FighterCommand command)
        {
            Vector2 velocity = Motor.Velocity;
            if (_canCutJump && !command.JumpHeld && velocity.y > 0f)
            {
                velocity.y *= ShortHopFactor;
                _canCutJump = false;
            }
            if (command.Move.y < -0.6f && velocity.y < 0f) velocity.y = Mathf.Min(velocity.y, -FastFallSpeed);
            Motor.Velocity = velocity;
        }
    }

    /// <summary>Impulso corto. Atacar durante él lanza al rival hacia arriba.</summary>
    public sealed class DashState : FighterState
    {
        private const float Duration = 0.18f;
        private const float Cooldown = 0.45f;
        private const float Invulnerability = 0.1f;

        private float _readyAt;
        private float _direction;

        public DashState(Fighter fighter) : base(fighter) { }

        public bool IsReady => Time.time >= _readyAt;

        protected override void OnEnter()
        {
            float input = Fighter.Input.Current.Move.x;
            _direction = Mathf.Abs(input) > 0.3f ? Mathf.Sign(input) : Fighter.Facing;
            Fighter.Face(_direction);
            Fighter.MakeInvulnerable(Invulnerability);
            Motor.GravityEnabled = false;
            Fighter.View.Squash(new Vector2(1.25f, 0.8f));
            Fighter.View.Play(FighterClip.Run, true);
            Fighter.Events.RaiseDashed();
        }

        protected override void OnTick(float deltaTime)
        {
            Motor.Velocity = new Vector2(_direction * Fighter.Stats.DashSpeed, 0f);
            if (Fighter.Input.ConsumeAttack()) Fighter.ChangeState(States.Attack.With(Fighter.Definition.Moveset.dash));
            else if (Elapsed >= Duration)
            {
                Motor.Velocity = new Vector2(_direction * Fighter.Stats.RunSpeed, 0f);
                ReturnToNeutral();
            }
        }

        public override void Exit()
        {
            Motor.GravityEnabled = true;
            _readyAt = Time.time + Cooldown;
        }
    }
}
