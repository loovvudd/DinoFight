using System.Collections;
using DinoFight.Data;
using DinoFight.Fighters;
using DinoFight.Match;
using UnityEngine;

namespace DinoFight.UI
{
    /// <summary>Interfaz durante el combate: marcadores, reloj y anuncios.</summary>
    public sealed class BattleHud : MonoBehaviour
    {
        [SerializeField] private MatchController match;
        [Tooltip("Uno por plaza; se muestran y centran solo los que juegan.")]
        [SerializeField] private FighterHudPanel[] panels = new FighterHudPanel[MatchSession.MaxPlayers];
        [SerializeField, Min(0f)] private float panelSpacing = 154f;
        [SerializeField] private PixelText clockLabel;
        [SerializeField] private PixelText announcer;
        [SerializeField] private GameObject trainingHints;

        private Coroutine _announcement;

        private void Awake()
        {
            announcer.enabled = false;
            match.Ready += OnReady;
            match.CountdownTicked += OnCountdown;
            match.FightEnded += OnFightEnded;
        }

        private void OnDestroy()
        {
            match.Ready -= OnReady;
            match.CountdownTicked -= OnCountdown;
            match.FightEnded -= OnFightEnded;
        }

        private void Update()
        {
            clockLabel.Text = match.HasTimeLimit ? Mathf.CeilToInt(match.TimeLeft).ToString() : "--";
            clockLabel.color = match.HasTimeLimit && match.TimeLeft < 10f ? new Color(1f, 0.4f, 0.3f) : Color.white;
        }

        private void OnReady()
        {
            float x = -(match.Fighters.Count - 1) * 0.5f * panelSpacing;
            for (int slot = 0; slot < panels.Length; slot++)
            {
                Fighter fighter = match.GetFighter(slot);
                panels[slot].gameObject.SetActive(fighter != null);
                if (fighter == null) continue;
                var rect = (RectTransform)panels[slot].transform;
                rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
                x += panelSpacing;
                panels[slot].Bind(fighter, RoleOf(slot), match.Score.GetStocks(slot));
            }
            match.Score.StocksChanged += (slot, stocks) => panels[slot].SetStocks(stocks);
            trainingHints.SetActive(match.Session.Mode == MatchMode.Training);
        }

        private string RoleOf(int slot)
        {
            if (match.Session.IsHuman(slot)) return $"J{slot + 1}";
            return "CPU";
        }

        private void OnCountdown(int count)
        {
            if (count > 0) Announce(count.ToString(), 0.6f);
            else Announce("¡A PELEAR!", 0.9f);
        }

        private void OnFightEnded() =>
            Announce(match.HasTimeLimit && match.TimeLeft <= 0f ? "¡TIEMPO!" : "¡K.O.!", 1.4f);

        private void Announce(string message, float seconds)
        {
            if (_announcement != null) StopCoroutine(_announcement);
            _announcement = StartCoroutine(AnnounceRoutine(message, seconds));
        }

        private IEnumerator AnnounceRoutine(string message, float seconds)
        {
            announcer.Text = message;
            announcer.enabled = true;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float pop = Mathf.Lerp(1.8f, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.16f), 3f));
                announcer.rectTransform.localScale = Vector3.one * pop;
                yield return null;
            }
            announcer.enabled = false;
        }
    }
}
