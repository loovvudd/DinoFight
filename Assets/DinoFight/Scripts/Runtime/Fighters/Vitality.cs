using System;
using UnityEngine;

namespace DinoFight.Fighters
{
    /// <summary>Contador acotado que avisa al cambiar. Base de la guardia.</summary>
    public class Gauge
    {
        public float Max { get; }
        public float Value { get; private set; }
        public float Ratio => Value / Max;
        public bool IsEmpty => Value <= 0f;

        public event Action<Gauge> Changed;

        public Gauge(float max)
        {
            Max = max;
            Value = max;
        }

        public void Add(float amount) => Set(Value + amount);
        public void Refill() => Set(Max);

        private void Set(float value)
        {
            value = Mathf.Clamp(value, 0f, Max);
            if (Mathf.Approximately(value, Value)) return;
            Value = value;
            Changed?.Invoke(this);
        }
    }

    /// <summary>Escudo: se gasta al mantenerlo o recibir golpes y se recupera al soltarlo.</summary>
    public sealed class GuardGauge : Gauge
    {
        private const float DrainPerSecond = 14f;
        private const float RecoverPerSecond = 22f;
        private const float RecoverDelay = 0.8f;

        private float _delay;

        public GuardGauge(float max) : base(max) { }

        public void Hold(float deltaTime)
        {
            _delay = RecoverDelay;
            Add(-DrainPerSecond * deltaTime);
        }

        public void Absorb(float amount)
        {
            _delay = RecoverDelay;
            Add(-amount);
        }

        public void Recover(float deltaTime)
        {
            _delay -= deltaTime;
            if (_delay <= 0f) Add(RecoverPerSecond * deltaTime);
        }
    }
}
