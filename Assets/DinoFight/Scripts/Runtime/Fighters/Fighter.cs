using System;
using DinoFight.Core;
using DinoFight.Data;
using DinoFight.Fighters.States;
using DinoFight.Input;
using UnityEngine;

namespace DinoFight.Fighters
{
    /// <summary>
    /// Une las piezas de un luchador (movimiento, daño, guardia, estados y vista) y ejecuta su
    /// simulación. El comportamiento concreto vive en los estados.
    /// </summary>
    [RequireComponent(typeof(FighterMotor))]
    public sealed class Fighter : MonoBehaviour, IDamageable
    {
        private const float InputBufferSeconds = 0.16f;

        [SerializeField] private FighterMotor motor;
        [SerializeField] private FighterView view;
        [SerializeField] private AttackHitbox hitbox;

        private static readonly Color IceTint = new(0.6f, 0.92f, 1f);

        private ICommandSource _commands = NullCommandSource.Instance;
        private FighterState _state;
        private float _invulnerable;
        private float _specialCooldown;

        public FighterDefinition Definition { get; private set; }
        public int Slot { get; private set; }
        public FighterStats Stats { get; private set; }
        public DamageMeter Damage { get; } = new();
        public ComboCounter ComboTaken { get; } = new();
        public StaleMoves Stale { get; } = new();
        public GuardGauge Guard { get; private set; }
        public FighterEvents Events { get; } = new();
        public CommandBuffer Input { get; } = new(InputBufferSeconds);
        public FighterStates States { get; private set; }
        public FighterMotor Motor => motor;
        public FighterView View => view;
        public AttackHitbox Hitbox => hitbox;
        public int Facing { get; private set; } = 1;
        public int AirJumpsLeft { get; set; }
        public bool HasRecovery { get; private set; } = true;
        /// <summary>Queda la embestida aérea. Solo se repone al tocar suelo.</summary>
        public bool HasAirDash { get; private set; } = true;
        public FighterState State => _state;
        public bool IsInvulnerable => _invulnerable > 0f;
        public bool IsArmored => Stats.Armored || _state is AttackState { IsArmored: true };
        public bool IsSpecialReady => _specialCooldown <= 0f;
        /// <summary>Recarga del especial, de 0 a 1.</summary>
        public float SpecialCharge => IsSpecialReady ? 1f : 1f - _specialCooldown / Definition.Moveset.special.Cooldown;
        public bool IsKnockedOut => _state is KnockedOutState;
        public Vector3 Center => motor.Center;

        public void Initialize(FighterDefinition definition, int slot, int facing)
        {
            Definition = definition;
            Slot = slot;
            Stats = new FighterStats(definition.Attributes);
            Guard = new GuardGauge(definition.Attributes.maxGuard);
            States = new FighterStates(this);
            view.Setup(definition.Clips);
            hitbox.Setup(this);
            Face(facing);
            AirJumpsLeft = Stats.AirJumps;
            ChangeState(States.Ground);
        }

        public void SetCommandSource(ICommandSource source)
        {
            _commands = source ?? NullCommandSource.Instance;
            Input.Clear();
        }

        public void ChangeState(FighterState next)
        {
            _state?.Exit();
            _state = next;
            _state.Enter();
        }

        public void Face(float direction)
        {
            if (Mathf.Abs(direction) < 0.1f) return;
            Facing = direction > 0f ? 1 : -1;
            view.Face(Facing);
        }

        /// <summary>Gasta el gancho de recuperación. Se repone al tocar suelo o al ser golpeado.</summary>
        public bool TryUseRecovery()
        {
            if (!HasRecovery) return false;
            HasRecovery = false;
            return true;
        }

        public void SpendAirDash() => HasAirDash = false;

        public void MakeInvulnerable(float seconds) => _invulnerable = Mathf.Max(_invulnerable, seconds);

        public void SpendSpecial() => _specialCooldown = Definition.Moveset.special.Cooldown;

        /// <summary>Lo deja indefenso un momento. Falla si es invulnerable o está blindado.</summary>
        public bool TryFreeze(float seconds, Color tint)
        {
            if (IsInvulnerable || IsArmored || !_state.CanBeHit) return false;
            motor.Velocity = Vector2.zero;
            view.Flash(tint, seconds);
            ChangeState(States.Stunned.With(seconds));
            return true;
        }

        /// <summary>Vuelve a escena desde un huevo, con todo restaurado.</summary>
        public void Respawn(Vector3 position)
        {
            motor.Teleport(position);
            Stats.Clear();
            Damage.Clear();
            ComboTaken.Clear();
            Stale.Clear();
            _specialCooldown = 0f;
            HasRecovery = HasAirDash = true;
            Guard.Refill();
            Input.Clear();
            ChangeState(States.Hatching);
        }

        /// <summary>Elimina al luchador. Solo ocurre al salir de los límites del escenario.</summary>
        public void KnockOut()
        {
            if (IsKnockedOut) return;
            ChangeState(States.KnockedOut);
        }

        public HitOutcome ReceiveHit(in DamageInfo hit)
        {
            if (IsInvulnerable || !_state.CanBeHit) return HitOutcome.Ignored;

            HitOutcome outcome = _state.ResolveHit(hit);
            var report = new HitReport(outcome, hit);
            if (outcome == HitOutcome.Hit) TakeHit(hit);
            Events.RaiseHitReceived(report);
            return outcome;
        }

        private void TakeHit(in DamageInfo hit)
        {
            ComboTaken.Register(hit.Damage, _state.IsHelpless);
            Damage.Add(hit.Damage);
            view.Flash(Color.white, 0.18f);
            if (IsArmored) return;
            HasRecovery = true;
            if (hit.Freeze > 0f && TryFreeze(hit.Freeze, IceTint)) return;
            if (Mathf.Abs(hit.Knockback.x) > 0.1f) Face(-hit.Knockback.x);

            Vector2 launch = Launch.Velocity(hit, Damage.Percent, Stats.Weight, !motor.IsGrounded);
            motor.Velocity = Launch.Influence(launch, Input.Current.Move);
            ChangeState(States.Hurt.With(Launch.Hitstun(hit.Hitstun, launch.magnitude, ComboTaken.Hits)));
        }

        private void FixedUpdate()
        {
            if (_state == null) return;
            float deltaTime = Time.fixedDeltaTime;

            Input.Feed(_commands.Read(deltaTime), deltaTime);
            Stats.Tick(deltaTime);
            _invulnerable = Mathf.Max(0f, _invulnerable - deltaTime);
            _specialCooldown = Mathf.Max(0f, _specialCooldown - deltaTime * Stats.SpecialRate);
            motor.GravityScale = Stats.Gravity;
            if (!(_state is GuardState)) Guard.Recover(deltaTime);

            bool wasGrounded = motor.IsGrounded;
            _state.Tick(deltaTime);
            motor.Step(deltaTime);
            if (!wasGrounded && motor.IsGrounded) Land();

            view.TargetScale = Stats.Scale;
            view.SetBlinking(IsInvulnerable && !(_state is HatchingState));
        }

        private void Land()
        {
            AirJumpsLeft = Stats.AirJumps;
            HasRecovery = HasAirDash = true;
            view.Squash(new Vector2(1.18f, 0.84f));
            _state.OnLanded();
            Events.RaiseLanded();
        }

        private void Reset()
        {
            motor = GetComponent<FighterMotor>();
            view = GetComponentInChildren<FighterView>();
            hitbox = GetComponentInChildren<AttackHitbox>();
        }
    }
}
