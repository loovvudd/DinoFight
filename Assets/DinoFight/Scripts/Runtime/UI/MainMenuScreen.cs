using System;
using DinoFight.Audio;
using DinoFight.Data;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DinoFight.UI
{
    /// <summary>Menú principal: elige el modo y abre los paneles secundarios.</summary>
    public sealed class MainMenuScreen : MonoBehaviour
    {
        [Serializable]
        private struct SubPanel
        {
            public Button opener;
            public UiPanel panel;
            public Button back;
        }

        [SerializeField] private MatchSession session;
        [SerializeField] private AudioChannel channel;
        [SerializeField] private SceneTransition transition;
        [SerializeField] private string selectScene = "CharacterSelect";
        [SerializeField] private InputActionReference cancelAction;
        [SerializeField] private UiPanel mainPanel;
        [SerializeField] private Button soloButton;
        [SerializeField] private Button multiplayerButton;
        [SerializeField] private Button trainingButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private SubPanel[] subPanels;

        private void Awake()
        {
            soloButton.onClick.AddListener(() => StartMode(MatchMode.Solo));
            multiplayerButton.onClick.AddListener(() => StartMode(MatchMode.Multiplayer));
            trainingButton.onClick.AddListener(() => StartMode(MatchMode.Training));
            quitButton.onClick.AddListener(Quit);
            foreach (SubPanel sub in subPanels)
            {
                SubPanel target = sub;
                target.panel.Close();
                target.opener.onClick.AddListener(() => Show(target.panel));
                target.back.onClick.AddListener(ShowMain);
            }
        }

        private void Start()
        {
            channel.PlayMusic(MusicTrack.Title);
            mainPanel.Open();
        }

        private void Update()
        {
            if (mainPanel.IsOpen || !cancelAction.action.WasPressedThisFrame()) return;
            channel.PlayCue(SoundCue.UiBack);
            ShowMain();
        }

        private void StartMode(MatchMode mode)
        {
            session.Prepare(mode);
            transition.Load(selectScene);
        }

        private void Show(UiPanel panel)
        {
            mainPanel.Close();
            panel.Open();
        }

        private void ShowMain()
        {
            foreach (SubPanel sub in subPanels) sub.panel.Close();
            mainPanel.Open();
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
