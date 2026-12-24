using UnityEngine;

namespace DinoFight.Core
{
    /// <summary>Preferencias del jugador, guardadas entre sesiones.</summary>
    [CreateAssetMenu(menuName = "DinoFight/Settings")]
    public sealed class GameSettings : ScriptableObject
    {
        private const string Prefix = "DinoFight.";

        [SerializeField, Range(0f, 1f)] private float defaultMusic = 0.7f;
        [SerializeField, Range(0f, 1f)] private float defaultEffects = 0.9f;
        [SerializeField, Range(0f, 1f)] private float defaultShake = 0.7f;

        public float MusicVolume { get => Get("Music", defaultMusic); set => Set("Music", value); }
        public float EffectsVolume { get => Get("Effects", defaultEffects); set => Set("Effects", value); }
        public float ShakeStrength { get => Get("Shake", defaultShake); set => Set("Shake", value); }

        public bool Fullscreen
        {
            get => Screen.fullScreen;
            set
            {
                if (value)
                {
                    Resolution native = Screen.currentResolution;
                    Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow);
                }
                else Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            }
        }

        private static float Get(string key, float fallback) => PlayerPrefs.GetFloat(Prefix + key, fallback);
        private static void Set(string key, float value) => PlayerPrefs.SetFloat(Prefix + key, Mathf.Clamp01(value));
    }
}
