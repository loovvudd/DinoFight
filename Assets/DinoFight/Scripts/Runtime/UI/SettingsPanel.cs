using DinoFight.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DinoFight.UI
{
    /// <summary>Opciones: volúmenes, temblor de cámara y pantalla completa.</summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private GameSettings settings;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider effectsSlider;
        [SerializeField] private Slider shakeSlider;
        [SerializeField] private Button fullscreenButton;
        [SerializeField] private PixelText fullscreenLabel;

        private void Awake()
        {
            Bind(musicSlider, settings.MusicVolume, value => settings.MusicVolume = value);
            Bind(effectsSlider, settings.EffectsVolume, value => settings.EffectsVolume = value);
            Bind(shakeSlider, settings.ShakeStrength, value => settings.ShakeStrength = value);
            fullscreenButton.onClick.AddListener(() => settings.Fullscreen = !settings.Fullscreen);
        }

        private void Update() => fullscreenLabel.Text = settings.Fullscreen ? "SÍ" : "NO";

        private static void Bind(Slider slider, float value, System.Action<float> apply)
        {
            slider.wholeNumbers = true;
            slider.minValue = 0f;
            slider.maxValue = 10f;
            slider.SetValueWithoutNotify(Mathf.Round(value * 10f));
            slider.onValueChanged.AddListener(step => apply(step / 10f));
        }
    }
}
