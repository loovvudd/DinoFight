using DinoFight.Core;
using DinoFight.Data;
using DinoFight.Fighters;
using UnityEngine;
using UnityEngine.UI;

namespace DinoFight.UI
{
    /// <summary>Marcador de un jugador: retrato, porcentaje, guardia, especial, vidas (huevos) y combo que está haciendo.</summary>
    public sealed class FighterHudPanel : MonoBehaviour
    {
        private const int MinComboShown = 2;
        private const float ComboLinger = 1.1f;
        private const float PopScale = 1.2f;

        [SerializeField] private Image portrait;
        [SerializeField] private Graphic roleBack;
        [SerializeField] private PixelText nameLabel;
        [SerializeField] private PixelText roleLabel;
        [SerializeField] private PixelText percentLabel;
        [SerializeField] private PixelText comboLabel;
        [SerializeField] private Image guardFill;
        [SerializeField] private Image specialFill;
        [SerializeField] private Image[] stockIcons;
        [SerializeField] private RectTransform shakeRoot;
        [SerializeField] private CanvasGroup group;
        [Tooltip("Color del porcentaje, de 0 a 150 %.")]
        [SerializeField] private Gradient percentColors;

        private Fighter _fighter;
        private Fighter _comboVictim;
        private Vector2 _origin;
        private float _shake;
        private float _comboTimer;

        public void Bind(Fighter fighter, string role, int stocks)
        {
            _fighter = fighter;
            _origin = shakeRoot.anchoredPosition;
            portrait.sprite = fighter.Definition.Portrait;
            nameLabel.Text = fighter.Definition.DisplayName;
            roleLabel.Text = role;
            roleBack.color = Match.PlayerPalette.ColorOf(fighter.Slot);
            comboLabel.enabled = false;
            fighter.Damage.Changed += ShowPercent;
            fighter.Events.HitReceived += OnHit;
            fighter.Events.AttackLanded += OnAttackLanded;
            ShowPercent(fighter.Damage);
            SetStocks(stocks);
        }

        public void SetStocks(int stocks)
        {
            for (int i = 0; i < stockIcons.Length; i++) stockIcons[i].enabled = i < stocks;
            group.alpha = stocks > 0 ? 1f : 0.35f;
        }

        private void OnDestroy()
        {
            if (_fighter == null) return;
            _fighter.Damage.Changed -= ShowPercent;
            _fighter.Events.HitReceived -= OnHit;
            _fighter.Events.AttackLanded -= OnAttackLanded;
        }

        private void ShowPercent(DamageMeter meter)
        {
            percentLabel.Text = $"{Mathf.FloorToInt(meter.Percent)}%";
            percentLabel.color = percentColors.Evaluate(meter.Percent / 150f);
        }

        private void OnHit(HitReport report)
        {
            if (report.Outcome == HitOutcome.Hit) _shake = 1f;
        }

        private void OnAttackLanded(AttackDefinition attack, HitReport report)
        {
            if (report.Outcome != HitOutcome.Hit || report.Victim == null) return;
            ComboCounter combo = report.Victim.ComboTaken;
            if (combo.Hits < MinComboShown) return;
            _comboVictim = report.Victim;
            comboLabel.Text = $"{combo.Hits} GOLPES  {Mathf.RoundToInt(combo.Damage)}%";
            comboLabel.enabled = true;
            comboLabel.rectTransform.localScale = Vector3.one * PopScale;
            _comboTimer = ComboLinger;
        }

        private void Update()
        {
            if (_fighter == null) return;
            guardFill.fillAmount = _fighter.Guard.Ratio;
            specialFill.fillAmount = _fighter.SpecialCharge;
            // Lleno late en dorado: el especial está listo.
            specialFill.color = !_fighter.IsSpecialReady ? new Color(0.62f, 0.5f, 0.7f)
                : Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.3f ? new Color(1f, 0.82f, 0.36f) : new Color(1f, 0.95f, 0.7f);

            _shake = Mathf.MoveTowards(_shake, 0f, Time.unscaledDeltaTime * 4f);
            shakeRoot.anchoredPosition = _origin + new Vector2(Mathf.Round(Mathf.Sin(Time.unscaledTime * 70f) * 4f * _shake), 0f);
            percentLabel.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, PopScale, _shake * _shake);
            UpdateCombo();
        }

        private void UpdateCombo()
        {
            if (!comboLabel.enabled) return;
            comboLabel.rectTransform.localScale = Vector3.one *
                Mathf.MoveTowards(comboLabel.rectTransform.localScale.x, 1f, Time.unscaledDeltaTime * 4f);
            if (_comboVictim.State.IsHelpless) return;
            _comboTimer -= Time.deltaTime;
            if (_comboTimer <= 0f) comboLabel.enabled = false;
        }
    }
}
