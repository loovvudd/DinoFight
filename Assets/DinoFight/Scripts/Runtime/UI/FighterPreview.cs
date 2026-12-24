using DinoFight.Data;
using UnityEngine;
using UnityEngine.UI;

namespace DinoFight.UI
{
    /// <summary>Ficha de una plaza en la selección: dinosaurio animado, atributos y especial, o una invitación a unirse.</summary>
    public sealed class FighterPreview : MonoBehaviour
    {
        [SerializeField] private GameObject filled;
        [SerializeField] private GameObject empty;
        [SerializeField] private PixelText emptyLabel;
        [SerializeField] private UiClipPlayer dinosaur;
        [SerializeField] private PixelText roleLabel;
        [SerializeField] private PixelText nameLabel;
        [SerializeField] private PixelText specialLabel;
        [SerializeField] private PixelText hintLabel;
        [SerializeField] private PixelText deviceLabel;
        [SerializeField] private Image[] powerPips;
        [SerializeField] private Image[] speedPips;
        [SerializeField] private Image[] defensePips;
        [SerializeField] private GameObject readyBanner;
        [SerializeField] private Sprite mysteryEgg;
        [SerializeField] private Color pipOff = new(0f, 0f, 0f, 0.4f);

        private FighterDefinition _shown;
        private bool _ready;

        public void ShowEmpty(string message)
        {
            filled.SetActive(false);
            empty.SetActive(true);
            emptyLabel.Text = message;
            _shown = null;
        }

        /// <summary>Huevo sorpresa: todavía no se sabe quién saldrá.</summary>
        public void ShowRandom(string role, string device)
        {
            ShowOwner(role, device);
            _shown = null;
            dinosaur.Show(mysteryEgg);
            Describe("AL AZAR", new Color(1f, 0.85f, 0.4f), "HUEVO SORPRESA", "¿QUIÉN SALDRÁ DE AQUÍ?", default);
            readyBanner.SetActive(false);
        }

        /// <param name="fromEgg">Ha salido por sorteo: rompe el cascarón antes de celebrarlo.</param>
        public void Show(FighterDefinition fighter, string role, string device, bool ready, bool fromEgg)
        {
            ShowOwner(role, device);
            if (_shown == fighter && _ready == ready) return;
            _shown = fighter;
            _ready = ready;
            FighterClip clip = ready ? FighterClip.Victory : FighterClip.Walk;
            if (ready && fromEgg) dinosaur.Play(fighter.Clips, FighterClip.Hatch, clip);
            else dinosaur.Play(fighter.Clips, clip);
            Describe(fighter.DisplayName, fighter.ThemeColor, fighter.SpecialName, fighter.SpecialHint, fighter.Ratings);
            readyBanner.SetActive(ready);
        }

        private void ShowOwner(string role, string device)
        {
            filled.SetActive(true);
            empty.SetActive(false);
            roleLabel.Text = role;
            deviceLabel.Text = device;
        }

        private void Describe(string title, Color color, string special, string hint, FighterRatings ratings)
        {
            nameLabel.Text = title;
            nameLabel.color = color;
            specialLabel.Text = special;
            hintLabel.Text = hint;
            Fill(powerPips, ratings.Power, new Color(1f, 0.45f, 0.35f));
            Fill(speedPips, ratings.Speed, new Color(0.45f, 0.85f, 1f));
            Fill(defensePips, ratings.Defense, new Color(0.6f, 0.9f, 0.4f));
        }

        private void Fill(Image[] pips, int value, Color on)
        {
            for (int i = 0; i < pips.Length; i++) pips[i].color = i < value ? on : pipOff;
        }
    }
}
