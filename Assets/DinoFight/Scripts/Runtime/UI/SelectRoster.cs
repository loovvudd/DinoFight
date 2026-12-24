using System.Linq;
using DinoFight.Data;
using DinoFight.Input;
using Random = UnityEngine.Random;

namespace DinoFight.UI
{
    /// <summary>
    /// Quién ocupa cada plaza en la selección, qué dinosaurio señala y si ya está listo.
    /// Son las reglas de la pantalla, sin nada visual.
    /// </summary>
    public sealed class SelectRoster
    {
        public const int NoSlot = -1;

        private readonly MatchSession _session;
        private readonly int[] _cursor = new int[MatchSession.MaxPlayers];
        private readonly bool[] _ready = new bool[MatchSession.MaxPlayers];

        public SelectRoster(MatchSession session)
        {
            _session = session;
            for (int slot = 0; slot < _cursor.Length; slot++) _cursor[slot] = IndexOf(session.GetFighter(slot));
        }

        private static int[] Slots { get; } = Enumerable.Range(0, MatchSession.MaxPlayers).ToArray();

        public int CpuCount => Slots.Count(slot => _session.GetKind(slot) == SlotKind.Cpu);
        public int HumanCount => Slots.Count(_session.IsHuman);
        public bool HumansReady => HumanCount > 0 && Slots.Where(_session.IsHuman).All(slot => _ready[slot]);
        public bool CanStart => _session.PlayerCount >= 2 && Slots.Where(IsPlaying).All(slot => _ready[slot]);

        public bool IsPlaying(int slot) => _session.GetKind(slot) != SlotKind.Empty;
        public bool IsReady(int slot) => _ready[slot];
        public int CursorOf(int slot) => _cursor[slot];
        /// <summary>La última casilla no es un dinosaurio: lo elige la suerte.</summary>
        public int RandomTile => _session.Catalog.Fighters.Count;
        public bool IsRandom(int slot) => _cursor[slot] == RandomTile;

        /// <summary>Dinosaurio que señala o ya ha elegido. Nulo mientras la suerte no decida.</summary>
        public FighterDefinition FighterOf(int slot)
        {
            if (_ready[slot]) return _session.GetFighter(slot);
            return IsRandom(slot) ? null : _session.Catalog.Fighters[_cursor[slot]];
        }

        public int SlotOf(InputSeat seat)
        {
            foreach (int slot in Slots) if (_session.IsHuman(slot) && _session.GetSeat(slot).Equals(seat)) return slot;
            return NoSlot;
        }

        /// <summary>Plaza que maneja ahora esa persona: la suya y, si es quien manda, después las de la CPU.</summary>
        public int ActiveSlot(InputSeat seat)
        {
            int own = SlotOf(seat);
            if (own == NoSlot || !_ready[own]) return own;
            if (!HumansReady || own != Leader) return NoSlot;
            foreach (int slot in Slots) if (_session.GetKind(slot) == SlotKind.Cpu && !_ready[slot]) return slot;
            return NoSlot;
        }

        /// <summary>Ocupa la primera plaza libre o, si no quedan, la de una CPU.</summary>
        public bool Join(InputSeat seat)
        {
            int free = System.Array.FindIndex(Slots, slot => !IsPlaying(slot));
            if (free < 0) free = System.Array.FindLastIndex(Slots, slot => _session.GetKind(slot) == SlotKind.Cpu);
            if (free < 0) return false;
            _session.SetHuman(free, seat);
            _ready[free] = false;
            return true;
        }

        public void Leave(int slot)
        {
            _session.SetEmpty(slot);
            _ready[slot] = false;
        }

        public bool AddCpu()
        {
            int free = System.Array.FindIndex(Slots, slot => !IsPlaying(slot));
            if (free < 0) return false;
            _session.SetCpu(free);
            _ready[free] = false;
            return true;
        }

        public bool RemoveCpu(int minimum)
        {
            if (CpuCount <= minimum) return false;
            Leave(System.Array.FindLastIndex(Slots, slot => _session.GetKind(slot) == SlotKind.Cpu));
            return true;
        }

        public void MoveCursor(int slot, int step)
        {
            int count = RandomTile + 1;
            _cursor[slot] = ((_cursor[slot] + step) % count + count) % count;
        }

        public void PointAt(int slot, int fighter) => _cursor[slot] = fighter;

        public void Confirm(int slot)
        {
            _session.SetFighter(slot, IsRandom(slot) ? PickRandom() : _session.Catalog.Fighters[_cursor[slot]]);
            _ready[slot] = true;
        }

        /// <summary>Cualquiera que nadie haya elegido todavía, para que los combates sean variados.</summary>
        private FighterDefinition PickRandom()
        {
            FighterDefinition[] taken = Slots.Where(slot => IsPlaying(slot) && _ready[slot]).Select(_session.GetFighter).ToArray();
            FighterDefinition[] free = _session.Catalog.Fighters.Except(taken).ToArray();
            return free.Length > 0 ? free[Random.Range(0, free.Length)] : _session.Catalog.Fighters[Random.Range(0, RandomTile)];
        }

        /// <summary>Deshace la última elección de esa persona. Falso si no había nada que deshacer.</summary>
        public bool Undo(InputSeat seat)
        {
            int own = SlotOf(seat);
            if (own == NoSlot || !_ready[own]) return false;
            int cpu = own == Leader ? System.Array.FindLastIndex(Slots, slot => _session.GetKind(slot) == SlotKind.Cpu && _ready[slot]) : NoSlot;
            _ready[cpu >= 0 ? cpu : own] = false;
            return true;
        }

        public void ClearReady() => System.Array.Clear(_ready, 0, _ready.Length);

        /// <summary>La primera persona que se unió elige también a los rivales de la CPU.</summary>
        private int Leader => System.Array.FindIndex(Slots, _session.IsHuman);

        private int IndexOf(FighterDefinition fighter)
        {
            for (int i = 0; i < _session.Catalog.Fighters.Count; i++) if (_session.Catalog.Fighters[i] == fighter) return i;
            return 0;
        }
    }
}
