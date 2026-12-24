using System.Linq;
using DinoFight.Audio;
using DinoFight.Core;
using DinoFight.Data;
using DinoFight.Match;
using UnityEngine;
using UnityEngine.UI;

namespace DinoFight.UI
{
    /// <summary>Pausa y pantalla de resultados.</summary>
    public sealed class BattleMenus : MonoBehaviour
    {
        [SerializeField] private MatchController match;
        [SerializeField] private GameClock clock;
        [SerializeField] private SceneTransition transition;
        [SerializeField] private AudioChannel channel;
        [SerializeField] private string selectScene = "CharacterSelect";
        [SerializeField] private string menuScene = "MainMenu";

        [Header("Pausa")]
        [SerializeField] private UiPanel pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseSelectButton;
        [SerializeField] private Button pauseMenuButton;

        [Header("Resultados")]
        [SerializeField] private UiPanel resultsPanel;
        [SerializeField] private PixelText winnerLabel;
        [SerializeField] private PixelText winnerCaption;
        [SerializeField] private UiClipPlayer winnerPortrait;
        [SerializeField] private Button rematchButton;
        [SerializeField] private Button resultsSelectButton;
        [SerializeField] private Button resultsMenuButton;

        private void Awake()
        {
            pausePanel.Close();
            resultsPanel.Close();
            resumeButton.onClick.AddListener(() => SetPaused(false));
            pauseRestartButton.onClick.AddListener(Restart);
            rematchButton.onClick.AddListener(Restart);
            pauseSelectButton.onClick.AddListener(() => transition.Load(selectScene));
            resultsSelectButton.onClick.AddListener(() => transition.Load(selectScene));
            pauseMenuButton.onClick.AddListener(() => transition.Load(menuScene));
            resultsMenuButton.onClick.AddListener(() => transition.Load(menuScene));
            match.ResultsReady += ShowResults;
        }

        private void OnDestroy() => match.ResultsReady -= ShowResults;

        private void Update()
        {
            if (match.Phase == MatchPhase.Finished) return;
            if (match.HumanControls.Any(controls => controls.Pause.WasPressedThisFrame())) SetPaused(!clock.IsPaused);
        }

        private void SetPaused(bool paused)
        {
            clock.SetPaused(paused);
            channel.PlayCue(paused ? SoundCue.UiConfirm : SoundCue.UiBack);
            if (paused) pausePanel.Open();
            else pausePanel.Close();
        }

        private void Restart() => transition.Load(match.Session.Stage.SceneName);

        private void ShowResults(int winner)
        {
            resultsPanel.Open();
            channel.PlayCue(SoundCue.Victory);
            if (winner == MatchScore.Draw)
            {
                winnerLabel.Text = "¡EMPATE!";
                winnerCaption.Text = "NADIE CEDE UN DIENTE";
                winnerPortrait.gameObject.SetActive(false);
                return;
            }
            FighterDefinition champion = match.GetFighter(winner).Definition;
            winnerLabel.Text = $"¡GANA {champion.DisplayName}!";
            winnerLabel.color = champion.ThemeColor;
            winnerCaption.Text = match.Session.IsHuman(winner) ? $"JUGADOR {winner + 1}" : "LA CPU";
            winnerPortrait.Play(champion.Clips, FighterClip.Victory);
        }
    }
}
