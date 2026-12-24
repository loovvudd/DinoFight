using DinoFight.Fighters.States;
using DinoFight.Data;
using DinoFight.Input;
using DinoFight.Items;
using UnityEngine;

namespace DinoFight.AI
{
    /// <summary>
    /// Una táctica de la CPU. Cada una puntúa lo útil que es ahora y, si gana, dicta los controles.
    /// Añadir tácticas no modifica las existentes.
    /// </summary>
    public interface ICpuBehaviour
    {
        float Score(CpuContext context);
        void Begin(CpuContext context);
        void Drive(CpuContext context, float elapsed, ref FighterCommand command);
    }

    /// <summary>Volver al escenario antes de caer.</summary>
    public sealed class RecoverBehaviour : ICpuBehaviour
    {
        private float _nextJump;

        public float Score(CpuContext context) => context.IsOffStage ? 10f : 0f;
        public void Begin(CpuContext context) => _nextJump = 0f;

        public void Drive(CpuContext context, float elapsed, ref FighterCommand command)
        {
            float center = (context.Arena.FloorLeft + context.Arena.FloorRight) * 0.5f;
            command.Move.x = Mathf.Sign(center - context.Self.transform.position.x);
            command.JumpHeld = true;
            if (context.Self.Motor.Velocity.y > 0.5f || elapsed < _nextJump) return;

            _nextJump = elapsed + 0.25f;
            if (context.Self.AirJumpsLeft > 0) command.JumpPressed = true;
            else if (context.Self.HasRecovery)
            {
                command.Move.y = 1f;
                command.AttackPressed = true;
            }
            else command.DashPressed = true;
        }
    }

    /// <summary>Cubrirse cuando el rival ataca de cerca.</summary>
    public sealed class DefendBehaviour : ICpuBehaviour
    {
        private const float Range = 2f;

        public float Score(CpuContext context)
        {
            bool threatened = context.RivalIsAttacking && context.ToRival.magnitude < Range;
            if (!threatened || !context.Self.Motor.IsGrounded || context.Self.Guard.Ratio < 0.25f) return 0f;
            return Random.value < context.Profile.GuardChance ? 6f : 0f;
        }

        public void Begin(CpuContext context) { }
        public void Drive(CpuContext context, float elapsed, ref FighterCommand command) => command.GuardHeld = true;
    }

    /// <summary>Apartarse de meteoritos y estalactitas.</summary>
    public sealed class EvadeHazardBehaviour : ICpuBehaviour
    {
        private float _direction;

        public float Score(CpuContext context) =>
            context.TryGetIncomingHazard(out _) ? 3f + 4f * context.Profile.Mobility : 0f;

        public void Begin(CpuContext context)
        {
            context.TryGetIncomingHazard(out float hazardX);
            _direction = Mathf.Sign(context.Self.transform.position.x - hazardX);
        }

        public void Drive(CpuContext context, float elapsed, ref FighterCommand command) => command.Move.x = _direction;
    }

    /// <summary>Elegir el golpe adecuado según dónde está el rival.</summary>
    public sealed class StrikeBehaviour : ICpuBehaviour
    {
        private bool _pressed;
        private bool _launch;

        public float Score(CpuContext context)
        {
            if (!context.RivalIsTargetable) return 0f;
            Vector2 offset = context.ToRival;
            bool inReach = Mathf.Abs(offset.x) < 1.25f && offset.y > -1.6f && offset.y < 1.9f;
            return inReach && Random.value < 0.3f + context.Profile.Aggression * 0.7f ? 5f : 0f;
        }

        public void Begin(CpuContext context)
        {
            _pressed = false;
            _launch = Random.value < 0.5f;
        }

        public void Drive(CpuContext context, float elapsed, ref FighterCommand command)
        {
            Vector2 offset = context.ToRival;
            bool grounded = context.Self.Motor.IsGrounded;
            if (offset.y > 0.7f) command.Move = Vector2.up;
            else if (!grounded && offset.y < -0.6f && !context.IsOffStage) command.Move = Vector2.down;
            else if (Mathf.Sign(offset.x) != context.Self.Facing || Mathf.Abs(offset.x) > 0.8f || context.RivalIsRipe)
                command.Move.x = Mathf.Sign(offset.x);
            else if (grounded && _launch) command.Move = Vector2.down;

            if (_pressed) return;
            command.AttackPressed = true;
            _pressed = true;
        }
    }

    /// <summary>Soltar el especial cuando el rival está a la distancia adecuada para él.</summary>
    public sealed class SpecialBehaviour : ICpuBehaviour
    {
        private const float MaxHold = 0.5f;

        private bool _pressed;
        private float _heldUntil;

        public float Score(CpuContext context)
        {
            if (Time.time < _heldUntil) return 9f;
            AttackDefinition special = context.Self.Definition.Moveset.special;
            if (!context.Self.IsSpecialReady || !context.RivalIsTargetable || context.IsOffStage || context.WouldLeaveStage(special)) return 0f;
            Vector2 offset = context.ToRival;
            float distance = Mathf.Abs(offset.x);
            bool useful = distance >= special.UsefulRange.x && distance <= special.UsefulRange.y && Mathf.Abs(offset.y) < 1.2f;
            return useful && Random.value < 0.15f + context.Profile.ComboSkill * 0.35f ? 5.5f : 0f;
        }

        public void Begin(CpuContext context)
        {
            _pressed = false;
            _heldUntil = Time.time + MaxHold;
        }

        public void Drive(CpuContext context, float elapsed, ref FighterCommand command)
        {
            command.Move.x = Mathf.Sign(context.ToRival.x) * (_pressed ? 1f : 0.25f);
            command.AttackHeld = true;
            command.AttackPressed = !_pressed;
            _pressed = true;
            if (!context.Self.IsSpecialReady) _heldUntil = 0f;
        }
    }

    /// <summary>Encadenar tras acertar: perseguir en el aire a quien sube o rematar a quien está maduro.</summary>
    public sealed class ComboBehaviour : ICpuBehaviour
    {
        private bool _acted;
        private bool _jumped;

        public float Score(CpuContext context) =>
            context.CanContinueCombo && Random.value < context.Profile.ComboSkill ? 8f : 0f;

        public void Begin(CpuContext context) => _acted = _jumped = false;

        public void Drive(CpuContext context, float elapsed, ref FighterCommand command)
        {
            Vector2 offset = context.ToRival;
            command.Move.x = Mathf.Abs(offset.x) > 0.25f ? Mathf.Sign(offset.x) : 0f;
            command.JumpHeld = true;
            if (_acted) return;
            if (context.Self.State is AttackState { HasSpecialFollowUp: true })
            {
                // Segunda parte del especial: hacia donde haya quedado el rival.
                command.Move.x = Mathf.Sign(offset.x);
                command.AttackPressed = _acted = true;
                return;
            }

            bool rivalRises = offset.y > 0.8f || context.Rival.Motor.Velocity.y > 4f;
            bool canJump = context.Self.Motor.IsGrounded || context.Self.AirJumpsLeft > 0;
            if (rivalRises && !_jumped && canJump)
            {
                command.JumpPressed = _jumped = true;
                return;
            }
            if (Mathf.Abs(offset.x) > 1.4f || offset.y > 1.5f) return;

            if (!context.RivalIsRipe && Random.value < 0.5f) command.Move.x = 0f;
            else if (offset.y > 0.7f) command.Move = Vector2.up;
            command.AttackPressed = _acted = true;
        }
    }

    /// <summary>Ir a por un objeto útil.</summary>
    public sealed class CollectBehaviour : ICpuBehaviour
    {
        private ItemPickup _target;

        public float Score(CpuContext context)
        {
            _target = context.FindUsefulItem();
            if (_target == null) return 0f;
            float distance = Vector2.Distance(_target.transform.position, context.Self.Center);
            float need = Mathf.Clamp01(context.Self.Damage.Percent / 120f);
            return distance < 7f ? 2.2f + need * 2f - distance * 0.2f : 0f;
        }

        public void Begin(CpuContext context) { }

        public void Drive(CpuContext context, float elapsed, ref FighterCommand command)
        {
            if (_target != null) CpuNavigation.MoveTowards(context, _target.transform.position, ref command);
        }
    }

    /// <summary>Acortar distancia con el rival.</summary>
    public sealed class ChaseBehaviour : ICpuBehaviour
    {
        private bool _dash;

        public float Score(CpuContext context) => context.RivalIsTargetable ? 1f + context.Profile.Aggression * 2f : 0.3f;

        public void Begin(CpuContext context) =>
            _dash = Mathf.Abs(context.ToRival.x) > 3f && Random.value < context.Profile.Mobility * 0.5f;

        public void Drive(CpuContext context, float elapsed, ref FighterCommand command)
        {
            CpuNavigation.MoveTowards(context, context.Rival.transform.position, ref command);
            command.DashPressed = _dash && context.Self.Motor.IsGrounded;
            _dash = false;
        }
    }

    /// <summary>Tomar aire: retroceder hacia el centro o esperar.</summary>
    public sealed class SpaceBehaviour : ICpuBehaviour
    {
        private float _direction;

        public float Score(CpuContext context) => 1f + (1f - context.Profile.Aggression) * Random.Range(0f, 2.4f);

        public void Begin(CpuContext context)
        {
            float away = -Mathf.Sign(context.ToRival.x);
            float x = context.Self.transform.position.x;
            bool nearEdge = away > 0f ? x > context.Arena.FloorRight - 1.8f : x < context.Arena.FloorLeft + 1.8f;
            _direction = nearEdge ? 0f : away * Random.Range(0, 2);
        }

        public void Drive(CpuContext context, float elapsed, ref FighterCommand command) => command.Move.x = _direction * 0.6f;
    }

    internal static class CpuNavigation
    {
        private const float JumpHeight = 1f;

        public static void MoveTowards(CpuContext context, Vector3 target, ref FighterCommand command)
        {
            Vector3 self = context.Self.transform.position;
            Vector2 offset = target - self;
            // Nunca persigue más allá del borde del escenario.
            float goal = Mathf.Clamp(target.x, context.Arena.FloorLeft + 0.4f, context.Arena.FloorRight - 0.4f);
            command.Move.x = Mathf.Abs(goal - self.x) > 0.35f ? Mathf.Sign(goal - self.x) : 0f;

            bool rising = context.Self.Motor.Velocity.y > 1f;
            command.JumpHeld = true;
            if (offset.y > JumpHeight && Mathf.Abs(offset.x) < 3f && !rising)
                command.JumpPressed = context.Self.Motor.IsGrounded || context.Self.AirJumpsLeft > 0;
            else if (offset.y < -JumpHeight && Mathf.Abs(offset.x) < 1.5f) command.Move.y = -1f;
        }
    }
}
