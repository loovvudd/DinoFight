using System;
using UnityEngine.InputSystem;

namespace DinoFight.Input
{
    public enum SeatKind { Everything, KeyboardLeft, KeyboardRight, Gamepad }

    /// <summary>
    /// Con qué juega una persona: una mitad del teclado, un mando concreto o, si juega sola, cualquier cosa.
    /// </summary>
    public readonly struct InputSeat : IEquatable<InputSeat>
    {
        public SeatKind Kind { get; }
        public Gamepad Pad { get; }

        private InputSeat(SeatKind kind, Gamepad pad)
        {
            Kind = kind;
            Pad = pad;
        }

        public static InputSeat Everything => default;
        public static InputSeat KeyboardLeft => new(SeatKind.KeyboardLeft, null);
        public static InputSeat KeyboardRight => new(SeatKind.KeyboardRight, null);
        public static InputSeat ForPad(Gamepad pad) => new(SeatKind.Gamepad, pad);

        public string Label => Kind switch
        {
            SeatKind.KeyboardLeft => "WASD + FGH",
            SeatKind.KeyboardRight => "FLECHAS + JKL",
            SeatKind.Gamepad => "MANDO",
            _ => Gamepad.all.Count > 0 ? "TECLADO O MANDO" : "TECLADO"
        };

        public bool Equals(InputSeat other) => Kind == other.Kind && Pad == other.Pad;
        public override bool Equals(object obj) => obj is InputSeat other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Kind, Pad);
    }
}
