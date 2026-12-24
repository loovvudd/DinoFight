using System.Collections.Generic;
using DinoFight.Core;
using DinoFight.Data;
using UnityEngine;

namespace DinoFight.Fighters
{
    /// <summary>
    /// Golpe que viaja solo: vuela recto o recorre el suelo. Un desvío a tiempo lo devuelve a su dueño.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class Projectile : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer sprite;
        [SerializeField] private Sprite[] frames;
        [SerializeField, Min(1f)] private float framesPerSecond = 14f;
        [SerializeField] private float speed = 9f;
        [SerializeField, Min(0.1f)] private float radius = 0.4f;
        [SerializeField, Min(0.1f)] private float lifetime = 1.1f;
        [Tooltip("Avanza pegado al suelo y desaparece al llegar a un borde.")]
        [SerializeField] private bool hugsGround;
        [Tooltip("Vuelve a quien lo lanzó y puede golpear otra vez en el regreso.")]
        [SerializeField] private bool returns;

        private readonly List<IDamageable> _targets = new();
        private readonly HashSet<IDamageable> _alreadyHit = new();
        private Fighter _owner;
        private AttackDefinition _attack;
        private int _direction;
        private float _age;
        private bool _returning;

        public void Launch(Fighter owner, AttackDefinition attack, int direction)
        {
            _owner = owner;
            _attack = attack;
            _direction = direction;
            sprite.flipX = direction < 0;
            transform.localScale = Vector3.one * owner.Stats.Scale;
            if (hugsGround && !SnapToGround()) Destroy(gameObject);
        }

        private void FixedUpdate()
        {
            _age += Time.fixedDeltaTime;
            if (returns && !_returning && _age > lifetime * 0.5f) TurnBack();
            Vector3 step = NextStep();
            bool blocked = Physics.Raycast(transform.position, step.normalized, step.magnitude + 0.1f, Layers.Solid, QueryTriggerInteraction.Ignore);
            if (blocked && returns && !_returning)
            {
                TurnBack();
                return;
            }
            transform.position += step;
            if (_age > lifetime || blocked || HasComeBack || (hugsGround && !SnapToGround()) || HitSomeone()) Destroy(gameObject);
        }

        private void Update()
        {
            sprite.sprite = frames[Mathf.FloorToInt(_age * framesPerSecond) % frames.Length];
            sprite.enabled = lifetime - _age > 0.2f || Mathf.Repeat(_age, 0.08f) < 0.04f;
        }

        /// <summary>Devuelve verdadero si el proyectil se ha gastado.</summary>
        private bool HitSomeone()
        {
            AreaQuery.Targets(transform.position, radius * transform.localScale.x, _targets);
            foreach (IDamageable target in _targets)
            {
                if (ReferenceEquals(target, _owner) || !_alreadyHit.Add(target)) continue;
                DamageInfo hit = Strikes.CreateHit(_owner, _attack, _direction, transform.position);
                HitOutcome outcome = Strikes.Apply(_owner, target, _attack, hit, melee: false);
                if (outcome == HitOutcome.Parried && target is Fighter reflector)
                {
                    Reflect(reflector);
                    return false;
                }
                // La onda del suelo y el bumerán siguen su camino y pueden alcanzar a varios.
                if (outcome != HitOutcome.Ignored && !hugsGround && !returns) return true;
            }
            return false;
        }

        private void Reflect(Fighter newOwner)
        {
            _owner = newOwner;
            _direction = -_direction;
            sprite.flipX = _direction < 0;
            _age = 0f;
            _returning = false;
            _alreadyHit.Clear();
        }

        private bool HasComeBack => _returning && Vector3.Distance(transform.position, _owner.Center) < 0.5f;

        /// <summary>Frena antes de girar y, a la vuelta, persigue a su dueño.</summary>
        private Vector3 NextStep()
        {
            if (!returns) return Vector3.right * (_direction * speed * Time.fixedDeltaTime);
            float half = lifetime * 0.5f;
            float pace = speed * Mathf.Clamp(Mathf.Abs(_age - half) / half * 2f, 0.25f, 1f) * Time.fixedDeltaTime;
            if (!_returning) return Vector3.right * (_direction * pace);
            Vector3 home = _owner.Center - transform.position;
            _direction = home.x < 0f ? -1 : 1;
            return Vector3.ClampMagnitude(home, pace);
        }

        private void TurnBack()
        {
            _returning = true;
            _age = Mathf.Max(_age, lifetime * 0.5f);
            _alreadyHit.Clear();
        }

        private bool SnapToGround()
        {
            Vector3 origin = transform.position + Vector3.up * 0.5f;
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 1.4f, Layers.Walkable, QueryTriggerInteraction.Ignore)) return false;
            transform.position = new Vector3(transform.position.x, hit.collider.bounds.max.y + 0.4f, 0f);
            return true;
        }
    }
}
