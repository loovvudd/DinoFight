using System;
using DinoFight.Input;
using UnityEngine;

namespace DinoFight.UI
{
    /// <summary>Lee a un jugador como cursor de menú: pasos discretos con repetición al mantener.</summary>
    public sealed class MenuInput : IDisposable
    {
        private const float FirstRepeat = 0.35f;
        private const float NextRepeat = 0.14f;
        private const float Threshold = 0.5f;

        private Vector2Int _held;
        private float _repeatAt;

        public PlayerControls Controls { get; }

        public MenuInput(PlayerControls controls) => Controls = controls;

        public bool Confirmed => Controls.Confirm.WasPressedThisFrame();
        public bool Cancelled => Controls.Cancel.WasPressedThisFrame();

        public Vector2Int ReadStep()
        {
            Vector2 move = Controls.Move.ReadValue<Vector2>();
            var direction = new Vector2Int(Quantize(move.x), Quantize(move.y));
            if (direction == Vector2Int.zero)
            {
                _held = direction;
                return direction;
            }
            if (direction != _held)
            {
                _held = direction;
                _repeatAt = Time.unscaledTime + FirstRepeat;
                return direction;
            }
            if (Time.unscaledTime < _repeatAt) return Vector2Int.zero;
            _repeatAt = Time.unscaledTime + NextRepeat;
            return direction;
        }

        public void Dispose() => Controls.Dispose();

        private static int Quantize(float value) => value > Threshold ? 1 : value < -Threshold ? -1 : 0;
    }
}
