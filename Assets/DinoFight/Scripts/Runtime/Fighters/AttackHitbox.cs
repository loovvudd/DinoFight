using System.Collections.Generic;
using DinoFight.Core;
using DinoFight.Data;
using UnityEngine;

namespace DinoFight.Fighters
{
    /// <summary>
    /// Busca víctimas dentro de la caja del ataque y golpea a cada una una sola vez. Los golpes se
    /// aplican cuando todos los luchadores han actuado: si dos aciertan a la vez, ambos reciben el suyo.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class AttackHitbox : MonoBehaviour
    {
        private readonly struct Strike
        {
            public readonly IDamageable Target;
            public readonly AttackDefinition Attack;
            public readonly DamageInfo Hit;
            public Strike(IDamageable target, AttackDefinition attack, in DamageInfo hit)
            {
                Target = target;
                Attack = attack;
                Hit = hit;
            }
        }

        private const float Depth = 0.6f;

        private readonly Collider[] _overlaps = new Collider[8];
        private readonly HashSet<IDamageable> _alreadyHit = new();
        private readonly List<Strike> _pending = new();
        private Fighter _owner;
        private AttackDefinition _attack;
        private float _nextRound;

        public void Setup(Fighter owner) => _owner = owner;

        public void Begin(AttackDefinition attack)
        {
            _attack = attack;
            _alreadyHit.Clear();
            _nextRound = attack.HitInterval;
        }

        /// <summary>Apunta a quien esté dentro de la caja en este paso.</summary>
        public void Sweep()
        {
            if (!_attack.HasHitbox) return;
            CountRounds();
            float scale = _owner.Stats.Scale;
            Vector3 center = _owner.transform.position + new Vector3(
                _attack.HitboxCenter.x * _owner.Facing, _attack.HitboxCenter.y) * scale;
            Vector3 half = new Vector3(_attack.HitboxSize.x, _attack.HitboxSize.y, Depth) * (0.5f * scale);

            Physics.SyncTransforms();
            int count = Physics.OverlapBoxNonAlloc(center, half, _overlaps, Quaternion.identity,
                Layers.Hurtbox, QueryTriggerInteraction.Collide);

            for (int i = 0; i < count; i++)
            {
                var target = _overlaps[i].GetComponentInParent<IDamageable>();
                if (target == null || ReferenceEquals(target, _owner) || !_alreadyHit.Add(target)) continue;
                _pending.Add(new Strike(target, _attack, Strikes.CreateHit(_owner, _attack, DirectionTo(_overlaps[i]), _overlaps[i].ClosestPoint(center))));
            }
        }

        /// <summary>Los ataques radiales empujan hacia fuera; el resto, hacia donde mira el atacante.</summary>
        private int DirectionTo(Collider target)
        {
            if (!_attack.Radial) return _owner.Facing;
            float offset = target.bounds.center.x - _owner.transform.position.x;
            return Mathf.Abs(offset) < 0.05f ? _owner.Facing : (int)Mathf.Sign(offset);
        }

        /// <summary>Los ataques de varios golpes vuelven a alcanzar a las mismas víctimas en cada ronda.</summary>
        private void CountRounds()
        {
            if (_attack.HitInterval <= 0f) return;
            _nextRound -= Time.fixedDeltaTime;
            if (_nextRound > 0f) return;
            _nextRound = _attack.HitInterval;
            _alreadyHit.Clear();
        }

        private void FixedUpdate()
        {
            foreach (Strike strike in _pending) Strikes.Apply(_owner, strike.Target, strike.Attack, strike.Hit, melee: true);
            _pending.Clear();
        }

        private void OnDrawGizmosSelected()
        {
            if (_owner == null || _attack == null) return;
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(_owner.transform.position + new Vector3(
                _attack.HitboxCenter.x * _owner.Facing, _attack.HitboxCenter.y), _attack.HitboxSize);
        }
    }
}
