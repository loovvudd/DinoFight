using System.Collections.Generic;
using DinoFight.Data;
using DinoFight.Fighters;
using DinoFight.Fighters.States;
using DinoFight.Items;
using DinoFight.Stage;
using UnityEngine;

namespace DinoFight.AI
{
    /// <summary>Lo que la CPU percibe del combate.</summary>
    public sealed class CpuContext
    {
        private readonly ItemSpawner _items;
        private readonly HazardSpawner _hazards;
        private readonly IReadOnlyList<Fighter> _fighters;

        public Fighter Self { get; }
        /// <summary>Contrincante en el que se fija ahora mismo.</summary>
        public Fighter Rival { get; private set; }
        public BattleArena Arena { get; }
        public CpuProfile Profile { get; }

        public CpuContext(Fighter self, IReadOnlyList<Fighter> fighters, BattleArena arena, CpuProfile profile, ItemSpawner items, HazardSpawner hazards)
        {
            Self = self;
            _fighters = fighters;
            Arena = arena;
            Profile = profile;
            _items = items;
            _hazards = hazards;
            ChooseRival();
        }

        /// <summary>Se fija en el más cercano, con cierta inercia para no cambiar de objetivo a cada paso.</summary>
        public void ChooseRival()
        {
            const float loyalty = 1.5f;
            Fighter best = null;
            float bestDistance = float.MaxValue;
            foreach (Fighter fighter in _fighters)
            {
                if (fighter == Self) continue;
                float distance = Vector3.Distance(fighter.Center, Self.Center) - (fighter == Rival ? loyalty : 0f);
                if (fighter.IsKnockedOut) distance += 1000f;
                if (distance >= bestDistance) continue;
                best = fighter;
                bestDistance = distance;
            }
            Rival = best;
        }

        public Vector2 ToRival => Rival.Center - Self.Center;
        public bool RivalIsTargetable => Rival.State.CanBeHit && !Rival.IsInvulnerable;
        public bool RivalIsAttacking => Rival.State is AttackState or DashState;
        /// <summary>El propio ataque acaba de acertar y se puede encadenar.</summary>
        public bool CanContinueCombo => Self.State is AttackState { CanCancel: true } attack && RivalIsTargetable
            && !(attack.HasSpecialFollowUp && WouldLeaveStage(Self.Definition.Moveset.special));
        /// <summary>El rival ya vuela lo bastante lejos como para buscar el golpe definitivo.</summary>
        public bool RivalIsRipe => Rival.Damage.Percent > 85f;
        public bool IsOffStage
        {
            get
            {
                Vector3 position = Self.transform.position;
                return position.x < Arena.FloorLeft - 0.1f || position.x > Arena.FloorRight + 0.1f || position.y < Arena.FloorTop - 0.4f;
            }
        }

        /// <summary>Un ataque que arrastra hacia el rival no debe acabar en el vacío.</summary>
        public bool WouldLeaveStage(AttackDefinition attack)
        {
            const float margin = 0.8f;
            float travel = attack.ActiveVelocity.x * attack.Active;
            if (travel <= 0f) return false;
            float end = Self.transform.position.x + Mathf.Sign(ToRival.x) * (travel + margin);
            return end < Arena.FloorLeft || end > Arena.FloorRight;
        }

        /// <summary>Objeto beneficioso más cercano, o nulo.</summary>
        public ItemPickup FindUsefulItem()
        {
            if (_items == null) return null;
            ItemPickup best = null;
            float bestDistance = float.MaxValue;
            foreach (ItemPickup item in _items.Active)
            {
                if (item == null || item.Effect.Harmful) continue;
                float distance = Mathf.Abs(item.transform.position.x - Self.transform.position.x);
                if (distance >= bestDistance) continue;
                best = item;
                bestDistance = distance;
            }
            return best;
        }

        /// <summary>Peligro que cae sobre la cabeza, si lo hay.</summary>
        public bool TryGetIncomingHazard(out float hazardX)
        {
            hazardX = 0f;
            if (_hazards == null) return false;
            foreach (FallingHazard hazard in _hazards.Active)
            {
                if (hazard == null || Mathf.Abs(hazard.transform.position.x - Self.transform.position.x) > 1.1f) continue;
                if (hazard.transform.position.y < Self.transform.position.y) continue;
                hazardX = hazard.transform.position.x;
                return true;
            }
            return false;
        }
    }
}
