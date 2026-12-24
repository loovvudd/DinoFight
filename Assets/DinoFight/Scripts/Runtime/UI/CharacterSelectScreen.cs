using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DinoFight.Audio;
using DinoFight.Data;
using DinoFight.Input;
using DinoFight.Items;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DinoFight.UI
{
    /// <summary>
    /// Selección de dinosaurios (hasta cuatro plazas) y luego de escenario. En multijugador cada persona
    /// se une pulsando aceptar en su control; el resto de plazas las puede ocupar la CPU.
    /// </summary>
    public sealed class CharacterSelectScreen : MonoBehaviour
    {
        private enum Step { Fighters, Stage, Items, Leaving }
        private enum StageRow { Stage, Difficulty, Items }

        [SerializeField] private MatchSession session;
        [SerializeField] private InputActionAsset controls;
        [SerializeField] private AudioChannel channel;
        [SerializeField] private SceneTransition transition;
        [SerializeField] private string menuScene = "MainMenu";
        [Header("Dinosaurios")]
        [SerializeField] private GameObject fighterGroup;
        [SerializeField] private SelectTile[] fighterTiles;
        [SerializeField] private FighterPreview[] previews = new FighterPreview[MatchSession.MaxPlayers];
        [SerializeField] private GameObject cpuRow;
        [SerializeField] private PixelText cpuLabel;
        [Header("Escenario")]
        [SerializeField] private GameObject stageGroup;
        [SerializeField] private SelectTile[] stageTiles;
        [SerializeField] private PixelText stageName;
        [SerializeField] private PixelText stageHint;
        [SerializeField] private SelectRow difficultyRow;
        [Header("Objetos")]
        [SerializeField] private SelectRow itemsRow;
        [SerializeField] private ItemRules itemRules;
        [SerializeField] private UiPanel itemsPanel;
        [SerializeField] private Button itemsBack;
        [Header("Textos")]
        [SerializeField] private PixelText title;

        private readonly List<MenuInput> _inputs = new();
        private SelectRoster _roster;
        private Step _step;
        private StageRow _row;
        private int _resumeFrame;
        private int _stageIndex;
        private int _difficulty = 1;

        private bool AnyoneCanJoin => session.Mode == MatchMode.Multiplayer;
        private int MinimumCpus => AnyoneCanJoin ? 0 : 1;

        private void Awake()
        {
            _roster = new SelectRoster(session);
            AddInputs();
            DropMissingSeats();
            InputSystem.onDeviceChange += OnDeviceChange;

            for (int i = 0; i < fighterTiles.Length; i++)
            {
                int index = i;
                // La casilla de la suerte trae su propio dibujo.
                if (i < _roster.RandomTile) fighterTiles[i].SetPicture(session.Catalog.Fighters[i].Portrait);
                fighterTiles[i].Hovered += () => HoverFighter(index);
                fighterTiles[i].Clicked += () => ClickFighter();
            }
            for (int i = 0; i < stageTiles.Length; i++)
            {
                int index = i;
                stageTiles[i].SetPicture(session.Catalog.Stages[i].Thumbnail);
                stageTiles[i].Hovered += () => SetStage(index);
                stageTiles[i].Clicked += StartMatch;
            }
            difficultyRow.Hovered += () => SelectRow(StageRow.Difficulty);
            difficultyRow.Clicked += () => ChangeDifficulty(1);
            itemsRow.Hovered += () => SelectRow(StageRow.Items);
            itemsRow.Clicked += OpenItems;
            itemsBack.onClick.AddListener(CloseItems);
            itemsPanel.Close();
        }

        private void Start()
        {
            channel.PlayMusic(MusicTrack.Menu);
            cpuRow.SetActive(session.Mode != MatchMode.Training);
            EnterFighters();
        }

        private void OnDestroy()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            foreach (MenuInput input in _inputs) input.Dispose();
        }

        private void Update()
        {
            // La pulsación que cierra los objetos no debe contar también en esta pantalla.
            if (Time.frameCount < _resumeFrame) return;
            for (int i = 0; i < _inputs.Count && _step != Step.Leaving; i++)
            {
                if (_step == Step.Fighters) UpdateFighters(_inputs[i]);
                else if (_roster.SlotOf(_inputs[i].Controls.Seat) == SelectRoster.NoSlot) continue;
                else if (_step == Step.Stage) UpdateStage(_inputs[i]);
                else if (_inputs[i].Cancelled)
                {
                    channel.PlayCue(SoundCue.UiBack);
                    CloseItems();
                }
            }
        }

        // ---- Controles conectados ----

        private void AddInputs()
        {
            if (!AnyoneCanJoin)
            {
                AddInput(InputSeat.Everything);
                return;
            }
            AddInput(InputSeat.KeyboardLeft);
            AddInput(InputSeat.KeyboardRight);
            foreach (Gamepad pad in Gamepad.all) AddInput(InputSeat.ForPad(pad));
        }

        private void AddInput(InputSeat seat)
        {
            if (_inputs.All(input => !input.Controls.Seat.Equals(seat))) _inputs.Add(new MenuInput(new PlayerControls(controls, seat)));
        }

        /// <summary>Al volver de un combate puede faltar algún mando: su plaza queda libre.</summary>
        private void DropMissingSeats()
        {
            for (int slot = 0; slot < MatchSession.MaxPlayers; slot++)
                if (session.IsHuman(slot) && _inputs.All(input => !input.Controls.Seat.Equals(session.GetSeat(slot)))) _roster.Leave(slot);
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (!AnyoneCanJoin || device is not Gamepad pad) return;
            if (change is InputDeviceChange.Added or InputDeviceChange.Reconnected) AddInput(InputSeat.ForPad(pad));
        }

        // ---- Dinosaurios ----

        private void EnterFighters()
        {
            _step = Step.Fighters;
            _roster.ClearReady();
            fighterGroup.SetActive(true);
            stageGroup.SetActive(false);
            RefreshFighters();
        }

        private void UpdateFighters(MenuInput input)
        {
            InputSeat seat = input.Controls.Seat;
            Vector2Int step = input.ReadStep();
            if (_roster.SlotOf(seat) == SelectRoster.NoSlot)
            {
                if (input.Confirmed) Join(seat);
                else if (input.Cancelled && _roster.HumanCount == 0) GoBack();
                return;
            }

            int slot = _roster.ActiveSlot(seat);
            if (step.x != 0 && slot != SelectRoster.NoSlot)
            {
                _roster.MoveCursor(slot, step.x);
                Refresh(SoundCue.UiMove);
            }
            else if (step.y != 0) ChangeCpuCount(step.y);

            if (input.Confirmed) Confirm(slot);
            else if (input.Cancelled) Cancel(seat);
        }

        private void Join(InputSeat seat)
        {
            if (_roster.Join(seat)) Refresh(SoundCue.Join);
        }

        private void ChangeCpuCount(int step)
        {
            if (session.Mode == MatchMode.Training) return;
            if (step > 0 ? _roster.AddCpu() : _roster.RemoveCpu(MinimumCpus)) Refresh(SoundCue.UiMove);
        }

        private void Confirm(int slot)
        {
            if (slot == SelectRoster.NoSlot)
            {
                if (_roster.CanStart) EnterStage();
                return;
            }
            _roster.Confirm(slot);
            Refresh(_roster.IsRandom(slot) ? SoundCue.Hatch : SoundCue.UiReady);
            // En multijugador se espera otra pulsación por si alguien más quiere unirse.
            if (_roster.CanStart && !AnyoneCanJoin) EnterStage();
        }

        private void Cancel(InputSeat seat)
        {
            if (_roster.Undo(seat)) Refresh(SoundCue.UiBack);
            else if (AnyoneCanJoin)
            {
                _roster.Leave(_roster.SlotOf(seat));
                Refresh(SoundCue.UiBack);
            }
            else GoBack();
        }

        private void GoBack()
        {
            channel.PlayCue(SoundCue.UiBack);
            Leave(menuScene);
        }

        // El ratón solo elige cuando juega una persona: con varias no se sabría de quién es.
        private int MouseSlot => AnyoneCanJoin || _step != Step.Fighters ? SelectRoster.NoSlot : _roster.ActiveSlot(InputSeat.Everything);

        private void HoverFighter(int index)
        {
            int slot = MouseSlot;
            if (slot == SelectRoster.NoSlot || _roster.CursorOf(slot) == index) return;
            _roster.PointAt(slot, index);
            Refresh(SoundCue.UiMove);
        }

        private void ClickFighter()
        {
            int slot = MouseSlot;
            if (slot != SelectRoster.NoSlot) Confirm(slot);
        }

        private void Refresh(SoundCue cue)
        {
            channel.PlayCue(cue);
            RefreshFighters();
        }

        private void RefreshFighters()
        {
            bool choosingRivals = _roster.HumansReady && !_roster.CanStart && _roster.CpuCount > 0;
            title.Text = _roster.CanStart ? "¡LISTOS! PULSA ACEPTAR" : choosingRivals ? "ELIGE A TU RIVAL" : "ELIGE TU DINOSAURIO";
            cpuLabel.Text = _roster.CpuCount.ToString();
            for (int slot = 0; slot < previews.Length; slot++)
            {
                bool playing = _roster.IsPlaying(slot);
                FighterDefinition fighter = playing ? _roster.FighterOf(slot) : null;
                if (fighter != null) previews[slot].Show(fighter, RoleOf(slot), DeviceOf(slot), _roster.IsReady(slot), _roster.IsRandom(slot));
                else if (playing) previews[slot].ShowRandom(RoleOf(slot), DeviceOf(slot));
                else previews[slot].ShowEmpty(AnyoneCanJoin ? "PULSA ACEPTAR\nPARA UNIRTE" : session.Mode == MatchMode.Training ? "" : "PULSA ARRIBA\nPARA AÑADIR\nOTRA CPU");
                bool cursorVisible = playing && (session.IsHuman(slot) || _roster.HumansReady);
                for (int i = 0; i < fighterTiles.Length; i++)
                    fighterTiles[i].SetCursor(slot, cursorVisible && _roster.CursorOf(slot) == i);
            }
        }

        private string RoleOf(int slot) => session.IsHuman(slot) ? $"JUGADOR {slot + 1}" : session.Mode == MatchMode.Training ? "MUÑECO" : "CPU";
        private string DeviceOf(int slot) => session.IsHuman(slot) ? session.GetSeat(slot).Label : "";

        // ---- Escenario ----

        private void EnterStage()
        {
            _step = Step.Stage;
            fighterGroup.SetActive(false);
            stageGroup.SetActive(true);
            _row = StageRow.Stage;
            difficultyRow.SetAvailable(session.Mode != MatchMode.Training && _roster.CpuCount > 0);
            title.Text = "ELIGE EL ESCENARIO";
            RefreshStage();
        }

        private void UpdateStage(MenuInput input)
        {
            Vector2Int step = input.ReadStep();
            if (step.y != 0) MoveRow(-step.y);
            else if (step.x != 0 && _row == StageRow.Stage) SetStage(Wrap(_stageIndex + step.x, stageTiles.Length));
            else if (step.x != 0 && _row == StageRow.Difficulty) ChangeDifficulty(step.x);

            if (input.Confirmed && _row == StageRow.Items) OpenItems();
            else if (input.Confirmed) StartMatch();
            else if (input.Cancelled)
            {
                channel.PlayCue(SoundCue.UiBack);
                EnterFighters();
            }
        }

        private void SetStage(int index)
        {
            if (_step != Step.Stage || (index == _stageIndex && _row == StageRow.Stage)) return;
            _stageIndex = index;
            _row = StageRow.Stage;
            channel.PlayCue(SoundCue.UiMove);
            RefreshStage();
        }

        private void MoveRow(int step)
        {
            int count = System.Enum.GetValues(typeof(StageRow)).Length;
            int next = Wrap((int)_row + step, count);
            if ((StageRow)next == StageRow.Difficulty && !difficultyRow.IsAvailable) next = Wrap(next + step, count);
            SelectRow((StageRow)next);
        }

        private void SelectRow(StageRow row)
        {
            if (_step != Step.Stage || row == _row) return;
            _row = row;
            channel.PlayCue(SoundCue.UiMove);
            RefreshStage();
        }

        private void ChangeDifficulty(int step)
        {
            if (_step != Step.Stage) return;
            _difficulty = Wrap(_difficulty + step, session.Catalog.CpuProfiles.Count);
            channel.PlayCue(SoundCue.UiMove);
            RefreshStage();
        }

        private void RefreshStage()
        {
            StageDefinition stage = session.Catalog.Stages[_stageIndex];
            for (int i = 0; i < stageTiles.Length; i++) stageTiles[i].SetCursor(0, i == _stageIndex);
            stageName.Text = stage.DisplayName;
            stageHint.Text = stage.Hint;
            difficultyRow.Value = session.Catalog.CpuProfiles[_difficulty].DisplayName;
            itemsRow.Value = $"{itemRules.Items.Count(itemRules.IsEnabled)} DE {itemRules.Items.Count}";
            difficultyRow.SetSelected(_row == StageRow.Difficulty);
            itemsRow.SetSelected(_row == StageRow.Items);
        }

        // ---- Objetos ----

        private void OpenItems()
        {
            if (_step != Step.Stage) return;
            _step = Step.Items;
            channel.PlayCue(SoundCue.UiConfirm);
            StartCoroutine(ShowItems());
        }

        private IEnumerator ShowItems()
        {
            // Un fotograma después, para que la misma pulsación no active además el primer objeto.
            yield return null;
            stageGroup.SetActive(false);
            title.Text = "";
            itemsPanel.Open();
        }

        private void CloseItems()
        {
            if (_step != Step.Items || !itemsPanel.IsOpen) return;
            itemsPanel.Close();
            _step = Step.Stage;
            _resumeFrame = Time.frameCount + 2;
            stageGroup.SetActive(true);
            title.Text = "ELIGE EL ESCENARIO";
            RefreshStage();
        }

        private void StartMatch()
        {
            if (_step != Step.Stage) return;
            session.Stage = session.Catalog.Stages[_stageIndex];
            session.Cpu = session.Catalog.CpuProfiles[_difficulty];
            channel.PlayCue(SoundCue.UiReady);
            Leave(session.Stage.SceneName);
        }

        private void Leave(string scene)
        {
            _step = Step.Leaving;
            transition.Load(scene);
        }

        private static int Wrap(int value, int count) => (value % count + count) % count;
    }
}
