using UnityEngine;

namespace DinoFight.Input
{
    /// <summary>
    /// Recuerda unas décimas de segundo las pulsaciones que todavía no se pueden ejecutar,
    /// para que los controles respondan aunque se pulse un poco antes de tiempo.
    /// </summary>
    public sealed class CommandBuffer
    {
        private readonly float _window;
        private float _jump, _attack, _dash;
        private bool _holdSpent;

        public CommandBuffer(float window) => _window = window;

        public FighterCommand Current { get; private set; }

        public void Feed(in FighterCommand command, float deltaTime)
        {
            Current = command;
            _jump = command.JumpPressed ? _window : Mathf.Max(0f, _jump - deltaTime);
            _attack = command.AttackPressed ? _window : Mathf.Max(0f, _attack - deltaTime);
            if (command.AttackPressed || !command.AttackHeld)
            {
                AttackHeldTime = 0f;
                _holdSpent = false;
            }
            else if (!_holdSpent) AttackHeldTime += deltaTime;
            _dash = command.DashPressed ? _window : Mathf.Max(0f, _dash - deltaTime);
        }

        /// <summary>Segundos que lleva mantenido el botón de atacar.</summary>
        public float AttackHeldTime { get; private set; }
        public bool HasJump => _jump > 0f;
        public bool HasAttack => _attack > 0f;

        /// <summary>La pulsación mantenida ya se ha usado: hay que soltar y volver a mantener.</summary>
        public void ConsumeHold()
        {
            AttackHeldTime = 0f;
            _holdSpent = true;
        }

        public bool ConsumeJump() => Consume(ref _jump);
        public bool ConsumeAttack() => Consume(ref _attack);
        public bool ConsumeDash() => Consume(ref _dash);

        public void Clear()
        {
            _jump = _attack = _dash = AttackHeldTime = 0f;
            Current = default;
        }

        private static bool Consume(ref float timer)
        {
            if (timer <= 0f) return false;
            timer = 0f;
            return true;
        }
    }
}
