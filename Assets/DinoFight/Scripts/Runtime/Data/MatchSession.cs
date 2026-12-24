using System;
using System.Linq;
using DinoFight.Input;
using UnityEngine;

namespace DinoFight.Data
{
    public enum MatchMode { Solo, Multiplayer, Training }
    public enum SlotKind { Empty, Human, Cpu }

    /// <summary>
    /// Elecciones de los jugadores, compartidas entre escenas mediante referencia en el inspector.
    /// Los valores no se guardan en disco: cada sesión empieza con los de la ficha.
    /// </summary>
    [CreateAssetMenu(menuName = "DinoFight/Match Session")]
    public sealed class MatchSession : ScriptableObject
    {
        public const int MaxPlayers = 4;

        private sealed class Slot
        {
            public SlotKind Kind;
            public InputSeat Seat;
            public FighterDefinition Fighter;
        }

        [SerializeField] private GameCatalog catalog;
        [SerializeField, Range(1, 9)] private int stocks = 3;
        [SerializeField, Min(0f)] private float timeLimit = 180f;

        [NonSerialized] private Slot[] _slots;
        [NonSerialized] private StageDefinition _stage;
        [NonSerialized] private CpuProfile _cpu;

        public GameCatalog Catalog => catalog;
        public int Stocks => stocks;
        public float TimeLimit => timeLimit;
        public MatchMode Mode { get; private set; } = MatchMode.Solo;
        public int PlayerCount => Slots.Count(slot => slot.Kind != SlotKind.Empty);

        public CpuProfile Cpu
        {
            get
            {
                if (Mode == MatchMode.Training) return catalog.TrainingProfile;
                return _cpu != null ? _cpu : catalog.CpuProfiles[Mathf.Min(1, catalog.CpuProfiles.Count - 1)];
            }
            set => _cpu = value;
        }

        public StageDefinition Stage
        {
            get => _stage != null ? _stage : catalog.Stages[0];
            set => _stage = value;
        }

        private Slot[] Slots
        {
            get
            {
                if (_slots == null) Prepare(Mode);
                return _slots;
            }
        }

        /// <summary>Reparte las plazas de partida: en multijugador cada persona se une después con su control.</summary>
        public void Prepare(MatchMode mode)
        {
            Mode = mode;
            _slots ??= Enumerable.Range(0, MaxPlayers)
                .Select(i => new Slot { Fighter = catalog.Fighters[i % catalog.Fighters.Count] }).ToArray();
            for (int i = 0; i < MaxPlayers; i++) SetEmpty(i);
            if (mode == MatchMode.Multiplayer) return;
            SetHuman(0, InputSeat.Everything);
            SetCpu(1);
        }

        public SlotKind GetKind(int slot) => Slots[slot].Kind;
        public bool IsHuman(int slot) => GetKind(slot) == SlotKind.Human;
        public InputSeat GetSeat(int slot) => Slots[slot].Seat;
        public FighterDefinition GetFighter(int slot) => Slots[slot].Fighter;
        public void SetFighter(int slot, FighterDefinition fighter) => Slots[slot].Fighter = fighter;

        public void SetEmpty(int slot) => Slots[slot].Kind = SlotKind.Empty;
        public void SetCpu(int slot) => Slots[slot].Kind = SlotKind.Cpu;

        public void SetHuman(int slot, InputSeat seat)
        {
            Slots[slot].Kind = SlotKind.Human;
            Slots[slot].Seat = seat;
        }
    }
}
