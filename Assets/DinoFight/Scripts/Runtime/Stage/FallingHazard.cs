using System;
using DinoFight.Core;
using UnityEngine;

namespace DinoFight.Stage
{
    /// <summary>Proyectil que cae (meteorito, estalactita), golpea a quien toca y revienta en el suelo.</summary>
    public sealed class FallingHazard : MonoBehaviour
    {
        [SerializeField] private float speed = 9f;
        [SerializeField] private float drift;
        [SerializeField] private float spin = 140f;
        [SerializeField, Min(0.1f)] private float radius = 0.45f;
        [SerializeField] private float damage = 12f;
        [SerializeField] private Vector2 knockback = new(5f, 7f);
        [SerializeField] private Transform model;

        private readonly Collider[] _overlaps = new Collider[4];
        private float _lowestY;
        private IDamageable _immune;

        public event Action<FallingHazard> Finished;

        /// <param name="immune">A quién no hace daño, si lo ha invocado alguien.</param>
        public void Launch(float lowestY, IDamageable immune = null)
        {
            _lowestY = lowestY;
            _immune = immune;
        }

        private void FixedUpdate()
        {
            transform.position += new Vector3(drift, -speed, 0f) * Time.fixedDeltaTime;
            if (HitFighter() || transform.position.y < _lowestY ||
                Physics.CheckSphere(transform.position, radius * 0.6f, Layers.Walkable, QueryTriggerInteraction.Ignore))
                Finish();
        }

        private void Update() => model.Rotate(0f, 0f, spin * Time.deltaTime, Space.World);

        private bool HitFighter()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, radius, _overlaps, Layers.Hurtbox,
                QueryTriggerInteraction.Collide);
            bool struck = false;
            for (int i = 0; i < count; i++)
            {
                var target = _overlaps[i].GetComponentInParent<IDamageable>();
                if (target == null || ReferenceEquals(target, _immune)) continue;
                float side = Mathf.Sign(_overlaps[i].bounds.center.x - transform.position.x);
                var hit = new DamageInfo(damage, damage * 2f, new Vector2(knockback.x * side, knockback.y), 1.1f, 0.35f,
                    transform.position);
                struck |= target.ReceiveHit(hit) != HitOutcome.Ignored;
            }
            return struck;
        }

        private void Finish()
        {
            Finished?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
