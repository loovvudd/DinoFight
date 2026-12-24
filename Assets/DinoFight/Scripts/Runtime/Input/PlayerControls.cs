using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace DinoFight.Input
{
    /// <summary>
    /// Copia privada del mapa de controles para un jugador, limitada a los dispositivos de su asiento.
    /// </summary>
    public sealed class PlayerControls : IDisposable
    {
        private const string KeyboardLeft = "KeyboardLeft";
        private const string KeyboardRight = "KeyboardRight";
        private const string GamepadScheme = "Gamepad";

        private readonly InputActionAsset _asset;

        public InputAction Move { get; }
        public InputAction Jump { get; }
        public InputAction Attack { get; }
        public InputAction Guard { get; }
        public InputAction Dash { get; }
        public InputAction Pause { get; }
        public InputAction Confirm { get; }
        public InputAction Cancel { get; }

        public InputSeat Seat { get; }

        public PlayerControls(InputActionAsset template, InputSeat seat)
        {
            Seat = seat;
            _asset = UnityEngine.Object.Instantiate(template);

            InputActionMap map = _asset.FindActionMap("Fighter", true);
            Move = map.FindAction("Move", true);
            Jump = map.FindAction("Jump", true);
            Attack = map.FindAction("Attack", true);
            Guard = map.FindAction("Guard", true);
            Dash = map.FindAction("Dash", true);
            Pause = map.FindAction("Pause", true);

            Confirm = map.FindAction("Confirm", true);
            Cancel = map.FindAction("Cancel", true);

            _asset.bindingMask = seat.Kind switch
            {
                SeatKind.KeyboardLeft => InputBinding.MaskByGroup(KeyboardLeft),
                SeatKind.KeyboardRight => InputBinding.MaskByGroup(KeyboardRight),
                SeatKind.Gamepad => InputBinding.MaskByGroup(GamepadScheme),
                _ => InputBinding.MaskByGroups(KeyboardLeft, KeyboardRight, GamepadScheme)
            };
            AssignDevices();
            map.Enable();
            InputSystem.onDeviceChange += OnDeviceChange;
        }

        public void Dispose()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            _asset.Disable();
            UnityEngine.Object.Destroy(_asset);
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (change is InputDeviceChange.Added or InputDeviceChange.Removed
                or InputDeviceChange.Reconnected or InputDeviceChange.Disconnected)
                AssignDevices();
        }

        private void AssignDevices()
        {
            var devices = new List<InputDevice>();
            if (Seat.Kind != SeatKind.Gamepad && Keyboard.current != null) devices.Add(Keyboard.current);
            if (Seat.Kind == SeatKind.Everything) devices.AddRange(Gamepad.all);
            if (Seat.Kind == SeatKind.Gamepad && Seat.Pad.added) devices.Add(Seat.Pad);
            _asset.devices = devices.ToArray();
        }
    }
}
