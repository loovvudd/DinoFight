using DinoFight.Data;
using UnityEngine;

namespace DinoFight.Fighters.States
{
    /// <summary>Fuera del escenario. Espera a que la partida decida si reaparece.</summary>
    public sealed class KnockedOutState : FighterState
    {
        private const float PoseTime = 0.55f;

        public KnockedOutState(Fighter fighter) : base(fighter) { }

        public override bool CanBeHit => false;

        protected override void OnEnter()
        {
            Motor.GravityEnabled = false;
            Motor.Velocity = Vector2.zero;
            Fighter.Events.RaiseKnockedOut(Fighter.Center);
        }

        protected override void OnTick(float deltaTime)
        {
            if (Elapsed < PoseTime) Fighter.View.Pose(FighterClip.Ko, Elapsed / PoseTime);
            else Fighter.View.SetVisible(false);
        }

        public override void Exit()
        {
            Motor.GravityEnabled = true;
            Fighter.View.SetVisible(true);
        }
    }

    /// <summary>Entrada en escena: el huevo flota, se abre y deja al dinosaurio protegido un momento.</summary>
    public sealed class HatchingState : FighterState
    {
        private const float WobbleTime = 0.45f;
        private const float HatchTime = 0.75f;
        private const float Protection = 1.6f;

        public HatchingState(Fighter fighter) : base(fighter) { }

        public override bool CanBeHit => false;

        protected override void OnEnter()
        {
            Motor.GravityEnabled = false;
            Motor.Velocity = Vector2.zero;
            Fighter.View.Play(FighterClip.Egg, true);
        }

        protected override void OnTick(float deltaTime)
        {
            if (Elapsed < WobbleTime) return;
            float progress = (Elapsed - WobbleTime) / HatchTime;
            Fighter.View.Pose(FighterClip.Hatch, progress);
            if (progress < 1f) return;
            Fighter.MakeInvulnerable(Protection);
            Fighter.AirJumpsLeft = Fighter.Stats.AirJumps;
            Fighter.Events.RaiseHatched();
            Fighter.ChangeState(States.Air);
        }

        public override void Exit() => Motor.GravityEnabled = true;
    }

    public sealed class VictoryState : FighterState
    {
        public VictoryState(Fighter fighter) : base(fighter) { }

        public override bool CanBeHit => false;

        protected override void OnEnter() => Fighter.View.Play(FighterClip.Victory, true);
        protected override void OnTick(float deltaTime) => Motor.Accelerate(0f, 40f, deltaTime);
    }
}
