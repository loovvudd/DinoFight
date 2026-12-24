using UnityEngine;
using UnityEngine.InputSystem;

namespace DinoFight.Input
{
    /// <summary>Traduce los controles de una persona a órdenes de luchador.</summary>
    public sealed class HumanCommandSource : ICommandSource, System.IDisposable
    {
        private readonly PlayerControls _controls;
        private bool _jump, _attack, _dash;

        public HumanCommandSource(PlayerControls controls)
        {
            _controls = controls;
            // Los eventos no se pierden aunque la pulsación caiga entre dos pasos de simulación.
            _controls.Jump.performed += OnJump;
            _controls.Attack.performed += OnAttack;
            _controls.Dash.performed += OnDash;
        }

        public FighterCommand Read(float deltaTime)
        {
            var command = new FighterCommand
            {
                Move = Vector2.ClampMagnitude(_controls.Move.ReadValue<Vector2>(), 1f),
                JumpPressed = _jump,
                JumpHeld = _controls.Jump.IsPressed(),
                AttackPressed = _attack,
                AttackHeld = _controls.Attack.IsPressed(),
                GuardHeld = _controls.Guard.IsPressed(),
                DashPressed = _dash,
                DashHeld = _controls.Dash.IsPressed()
            };
            _jump = _attack = _dash = false;
            return command;
        }

        public void Dispose()
        {
            _controls.Jump.performed -= OnJump;
            _controls.Attack.performed -= OnAttack;
            _controls.Dash.performed -= OnDash;
        }

        private void OnJump(InputAction.CallbackContext _) => _jump = Time.timeScale > 0f;
        private void OnAttack(InputAction.CallbackContext _) => _attack = Time.timeScale > 0f;
        private void OnDash(InputAction.CallbackContext _) => _dash = Time.timeScale > 0f;
    }
}
