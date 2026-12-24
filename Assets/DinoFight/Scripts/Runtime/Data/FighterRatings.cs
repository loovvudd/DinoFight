using UnityEngine;

namespace DinoFight.Data
{
    /// <summary>
    /// Barras de la pantalla de selección, de 1 a 5. Se calculan de los atributos reales para que
    /// nunca digan algo distinto de lo que pasa en el combate.
    /// </summary>
    public readonly struct FighterRatings
    {
        public const int Max = 5;

        // Del dinosaurio más bajo al más alto. Lo que se salga del rango se queda en 1 o en 5.
        private static readonly Vector2 PowerRange = new(0.93f, 1.1f);
        private static readonly Vector2 SpeedRange = new(4.4f, 6.3f);
        private static readonly Vector2 WeightRange = new(0.92f, 1.13f);
        private static readonly Vector2 GuardRange = new(80f, 140f);

        public readonly int Power;
        public readonly int Speed;
        /// <summary>A partes iguales, resistencia a salir volando y aguante del escudo.</summary>
        public readonly int Defense;

        public FighterRatings(in FighterAttributes attributes)
        {
            Power = ToPips(Share(attributes.power, PowerRange));
            Speed = ToPips(Share(attributes.runSpeed, SpeedRange));
            Defense = ToPips((Share(attributes.weight, WeightRange) + Share(attributes.maxGuard, GuardRange)) * 0.5f);
        }

        private static float Share(float value, Vector2 range) => Mathf.InverseLerp(range.x, range.y, value);
        private static int ToPips(float share) => 1 + Mathf.RoundToInt(share * (Max - 1));
    }
}
