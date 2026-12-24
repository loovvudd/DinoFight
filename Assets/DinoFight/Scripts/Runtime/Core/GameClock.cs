using UnityEngine;

namespace DinoFight.Core
{
    /// <summary>
    /// Único dueño de <see cref="Time.timeScale"/>: combina la pausa y las congelaciones de impacto
    /// para que nunca se pisen entre sí.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class GameClock : MonoBehaviour
    {
        private const float HitStopScale = 0.02f;

        private double _hitStopUntil;

        public bool IsPaused { get; private set; }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            Apply();
        }

        /// <summary>Congela la acción un instante. Dos golpes solapados conservan el plazo más largo.</summary>
        public void HitStop(float seconds)
        {
            if (seconds <= 0f) return;
            _hitStopUntil = System.Math.Max(_hitStopUntil, Time.realtimeSinceStartupAsDouble + seconds);
            Apply();
        }

        private void Update() => Apply();

        private void OnDestroy() => Time.timeScale = 1f;

        private void Apply()
        {
            if (IsPaused) Time.timeScale = 0f;
            else Time.timeScale = Time.realtimeSinceStartupAsDouble < _hitStopUntil ? HitStopScale : 1f;
        }
    }
}
