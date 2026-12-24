using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DinoFight.AI;
using DinoFight.Audio;
using DinoFight.CameraRig;
using DinoFight.Core;
using DinoFight.Data;
using DinoFight.Fighters;
using DinoFight.Input;
using DinoFight.Items;
using DinoFight.Stage;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DinoFight.Match
{
    public enum MatchPhase { Preparing, Countdown, Fighting, Finished }

    /// <summary>Dirige un combate: crea a los luchadores, cuenta atrás, vidas, reapariciones y final.</summary>
    public sealed class MatchController : MonoBehaviour
    {
        [Header("Partida")]
        [SerializeField] private MatchSession session;
        [SerializeField] private Fighter fighterPrefab;
        [SerializeField] private InputActionAsset controls;
        [Header("Escena")]
        [SerializeField] private BattleArena arena;
        [SerializeField] private BattleCamera battleCamera;
        [SerializeField] private CombatFeedback feedback;
        [SerializeField] private GameClock clock;
        [SerializeField] private AudioChannel audioChannel;
        [SerializeField] private ItemSpawner items;
        [Tooltip("Opcional: solo en escenarios con peligros.")]
        [SerializeField] private HazardSpawner hazards;
        [Header("Ritmo")]
        [SerializeField, Min(0f)] private float respawnDelay = 1.3f;
        [SerializeField, Min(0f)] private float introDelay = 1.3f;
        [SerializeField, Min(0f)] private float resultsDelay = 2.4f;

        // Un hueco por plaza; las vacías se quedan en nulo.
        private readonly Fighter[] _slots = new Fighter[MatchSession.MaxPlayers];
        private readonly List<Fighter> _fighters = new();
        private readonly Dictionary<Fighter, ICommandSource> _sources = new();
        private readonly List<IDisposable> _disposables = new();
        private readonly List<PlayerControls> _playerControls = new();
        private float _timeLeft;

        public MatchSession Session => session;
        public MatchScore Score { get; private set; }
        public MatchPhase Phase { get; private set; } = MatchPhase.Preparing;
        public float TimeLeft => _timeLeft;
        public bool HasTimeLimit => session.TimeLimit > 0f && session.Mode != MatchMode.Training;
        public IReadOnlyList<PlayerControls> HumanControls => _playerControls;
        public int Winner { get; private set; } = MatchScore.Draw;

        public event Action Ready;
        /// <summary>3, 2, 1 y por último 0 al empezar la pelea.</summary>
        public event Action<int> CountdownTicked;
        public event Action FightEnded;
        public event Action<int> ResultsReady;

        /// <summary>Luchador de una plaza, o nulo si está vacía.</summary>
        public Fighter GetFighter(int slot) => _slots[slot];
        /// <summary>Todos los participantes, en orden de plaza.</summary>
        public IReadOnlyList<Fighter> Fighters => _fighters;

        private void Start()
        {
            bool training = session.Mode == MatchMode.Training;
            bool[] playing = Enumerable.Range(0, _slots.Length).Select(slot => session.GetKind(slot) != SlotKind.Empty).ToArray();
            Score = new MatchScore(session.Stocks, playing, training);
            _timeLeft = session.TimeLimit;

            for (int slot = 0; slot < playing.Length; slot++) if (playing[slot]) CreateFighter(slot);
            foreach (Fighter fighter in _fighters) _sources[fighter] = CreateSource(fighter);
            items.Setup(_fighters);

            battleCamera.Setup(_fighters.Select(f => f.View.transform), arena.CameraZone);
            audioChannel.PlayMusic(session.Stage.Music);
            Ready?.Invoke();
            StartCoroutine(RunIntro());
        }

        private void OnDestroy()
        {
            foreach (IDisposable disposable in _disposables) disposable.Dispose();
        }

        private void FixedUpdate()
        {
            if (Phase != MatchPhase.Fighting) return;
            CheckRingOuts();
            KeepApart();
            if (!HasTimeLimit) return;
            _timeLeft = Mathf.Max(0f, _timeLeft - Time.fixedDeltaTime);
            if (_timeLeft <= 0f) Finish(Score.ResolveTimeout(_slots.Select(f => f != null ? f.Damage.Percent : 0f).ToArray()));
        }

        private void CreateFighter(int slot)
        {
            Vector3 start = arena.StartPoint(_fighters.Count);
            Fighter fighter = Instantiate(fighterPrefab, start, Quaternion.identity, transform);
            FighterDefinition definition = session.GetFighter(slot);
            fighter.name = $"Fighter {slot + 1} ({definition.DisplayName})";
            fighter.Initialize(definition, slot, start.x < 0f ? 1 : -1);
            fighter.View.Outline = PlayerPalette.ColorOf(slot);
            fighter.Events.KnockedOut += _ => OnKnockedOut(slot);
            feedback.Register(fighter);
            fighter.Respawn(start);
            _slots[slot] = fighter;
            _fighters.Add(fighter);
        }

        /// <summary>Cerebro de CPU para un luchador de esta partida.</summary>
        public ICommandSource CreateCpu(Fighter fighter) =>
            new CpuCommandSource(new CpuContext(fighter, _fighters, arena, session.Cpu, items, hazards));

        private ICommandSource CreateSource(Fighter fighter)
        {
            if (!session.IsHuman(fighter.Slot)) return CreateCpu(fighter);

            var playerControls = new PlayerControls(controls, session.GetSeat(fighter.Slot));
            var source = new HumanCommandSource(playerControls);
            _playerControls.Add(playerControls);
            _disposables.Add(source);
            _disposables.Add(playerControls);
            return source;
        }

        private IEnumerator RunIntro()
        {
            yield return new WaitForSeconds(introDelay);
            Phase = MatchPhase.Countdown;
            for (int count = 3; count > 0; count--)
            {
                CountdownTicked?.Invoke(count);
                audioChannel.PlayCue(SoundCue.Count);
                yield return new WaitForSeconds(0.7f);
            }
            CountdownTicked?.Invoke(0);
            audioChannel.PlayCue(SoundCue.Fight);
            Phase = MatchPhase.Fighting;
            foreach (Fighter fighter in _fighters) fighter.SetCommandSource(_sources[fighter]);
            SetActivitiesRunning(true);
        }

        private void OnKnockedOut(int slot)
        {
            if (Phase != MatchPhase.Fighting) return;
            if (Score.LoseStock(slot)) StartCoroutine(RespawnLater(slot));
            else if (Score.TryGetLastStanding(out int winner)) Finish(winner);
            else battleCamera.Release(_slots[slot].View.transform);
        }

        private IEnumerator RespawnLater(int slot)
        {
            yield return new WaitForSeconds(respawnDelay);
            if (Phase == MatchPhase.Fighting) _slots[slot].Respawn(arena.RespawnPoint(slot));
        }

        private void Finish(int winner)
        {
            Phase = MatchPhase.Finished;
            Winner = winner;
            SetActivitiesRunning(false);
            foreach (Fighter fighter in _fighters) fighter.SetCommandSource(null);
            FightEnded?.Invoke();
            StartCoroutine(Celebrate(winner));
        }

        private IEnumerator Celebrate(int winner)
        {
            yield return new WaitForSeconds(1f);
            if (winner != MatchScore.Draw)
            {
                Fighter champion = _slots[winner];
                if (champion.IsKnockedOut) champion.Respawn(arena.RespawnPoint(winner));
                champion.ChangeState(champion.States.Victory);
                battleCamera.FocusOn(champion.View.transform);
            }
            audioChannel.PlayMusic(MusicTrack.Results);
            yield return new WaitForSeconds(resultsDelay);
            ResultsReady?.Invoke(winner);
        }

        private void CheckRingOuts()
        {
            foreach (Fighter fighter in _fighters)
                if (!fighter.IsKnockedOut && arena.IsOutside(fighter.transform.position)) fighter.KnockOut();
        }

        /// <summary>Evita que dos dinosaurios ocupen el mismo sitio.</summary>
        private void KeepApart()
        {
            for (int i = 0; i < _fighters.Count; i++)
                for (int j = i + 1; j < _fighters.Count; j++) KeepApart(_fighters[i], _fighters[j]);
        }

        private static void KeepApart(Fighter a, Fighter b)
        {
            const float personalSpace = 0.55f;
            if (!a.State.CanBeHit || !b.State.CanBeHit) return;
            Vector3 offset = b.transform.position - a.transform.position;
            if (Mathf.Abs(offset.y) > 0.8f || Mathf.Abs(offset.x) >= personalSpace) return;
            float push = (personalSpace - Mathf.Abs(offset.x)) * 0.25f * (offset.x >= 0f ? 1f : -1f);
            a.Motor.Nudge(-push);
            b.Motor.Nudge(push);
        }

        private void SetActivitiesRunning(bool running)
        {
            if (items != null) items.SetRunning(running);
            if (hazards != null) hazards.SetRunning(running);
        }
    }

    /// <summary>Color que identifica a cada jugador en contornos e interfaz.</summary>
    public static class PlayerPalette
    {
        private static readonly Color[] Colors =
            { new(1f, 0.42f, 0.35f), new(0.35f, 0.72f, 1f), new(1f, 0.82f, 0.3f), new(0.5f, 0.9f, 0.45f) };
        public static Color ColorOf(int slot) => Colors[slot];
    }
}
