using DinoFight.Audio;
using DinoFight.Items;
using UnityEngine;
using UnityEngine.UI;

namespace DinoFight.UI
{
    /// <summary>Menú de objetos: activar o desactivar cada uno y elegir con qué frecuencia caen.</summary>
    public sealed class ItemsPanel : MonoBehaviour
    {
        private static readonly string[] FrequencyNames = { "POCOS", "NORMAL", "MUCHOS" };

        [SerializeField] private ItemRules rules;
        [SerializeField] private AudioChannel channel;
        [SerializeField] private ItemToggle[] toggles;
        [SerializeField] private PixelText itemName;
        [SerializeField] private PixelText itemDescription;
        [SerializeField] private Button allButton;
        [SerializeField] private PixelText allLabel;
        [SerializeField] private Button frequencyButton;
        [SerializeField] private PixelText frequencyLabel;

        private void Awake()
        {
            for (int i = 0; i < toggles.Length; i++)
            {
                ItemEffect item = rules.Items[i];
                ItemToggle toggle = toggles[i];
                toggle.Setup(item.Icon);
                toggle.Focused += () => Describe(item);
                toggle.Pressed += () => SetEnabled(item, !rules.IsEnabled(item));
            }
            allButton.onClick.AddListener(() =>
            {
                rules.SetAll(!AnyEnabled);
                Refresh();
            });
            frequencyButton.onClick.AddListener(() =>
            {
                rules.Frequency = (ItemFrequency)(((int)rules.Frequency + 1) % FrequencyNames.Length);
                Refresh();
            });
        }

        private bool AnyEnabled
        {
            get
            {
                foreach (ItemEffect item in rules.Items) if (rules.IsEnabled(item)) return true;
                return false;
            }
        }

        private void OnEnable() => Refresh();

        private void SetEnabled(ItemEffect item, bool value)
        {
            rules.SetEnabled(item, value);
            channel.PlayCue(value ? SoundCue.Pickup : SoundCue.UiBack);
            Refresh();
        }

        private void Describe(ItemEffect item)
        {
            itemName.Text = item.DisplayName;
            itemName.color = item.Glow;
            itemDescription.Text = item.Description;
        }

        private void Refresh()
        {
            for (int i = 0; i < toggles.Length; i++) toggles[i].SetOn(rules.IsEnabled(rules.Items[i]));
            allLabel.Text = AnyEnabled ? "QUITAR TODOS" : "PONER TODOS";
            frequencyLabel.Text = FrequencyNames[(int)rules.Frequency];
        }
    }
}
