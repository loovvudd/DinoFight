using UnityEngine;

namespace DinoFight.Stage
{
    /// <summary>Superficie que arrastra a quien la pisa.</summary>
    public interface IMovingSurface
    {
        /// <summary>Desplazamiento aplicado en el último paso fijo.</summary>
        Vector2 LastStep { get; }
    }
}
