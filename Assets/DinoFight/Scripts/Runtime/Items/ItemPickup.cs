using System;
using DinoFight.Core;
using DinoFight.Fighters;
using UnityEngine;

namespace DinoFight.Items
{
    /// <summary>Objeto en el escenario: cae, espera a que alguien lo toque y caduca.</summary>
    public sealed class ItemPickup : MonoBehaviour
    {
        private const float Radius = 0.45f;
        private const float BlinkTime = 3f;

        [SerializeField] private SpriteRenderer icon;
        [SerializeField, Min(0.5f)] private float fallSpeed = 3.5f;
        [SerializeField, Min(1f)] private float lifetime = 12f;

        private readonly Collider[] _overlaps = new Collider[4];
        private bool _resting;

        public ItemEffect Effect { get; private set; }

        /// <summary>El luchador es nulo si caducó sin que nadie lo recogiera.</summary>
        public event Action<ItemPickup, Fighter> Finished;

        public void Setup(ItemEffect effect)
        {
            Effect = effect;
            icon.sprite = effect.Icon;
        }

        private void FixedUpdate()
        {
            Fall();
            int count = Physics.OverlapSphereNonAlloc(transform.position, Radius, _overlaps, Layers.Hurtbox,
                QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var fighter = _overlaps[i].GetComponentInParent<Fighter>();
                if (fighter == null || !fighter.State.CanBeHit) continue;
                Finish(fighter);
                return;
            }

            lifetime -= Time.fixedDeltaTime;
            if (lifetime <= 0f) Finish(null);
        }

        private void Update()
        {
            icon.transform.localPosition = Vector3.up * (Mathf.Floor(Mathf.Sin(Time.time * 4f) * 2f) / 16f);
            icon.enabled = lifetime > BlinkTime || Mathf.Repeat(Time.time, 0.2f) < 0.12f;
        }

        private void Fall()
        {
            float step = fallSpeed * Time.fixedDeltaTime;
            _resting = Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit, Radius + step,
                Layers.Walkable, QueryTriggerInteraction.Ignore);
            if (_resting) transform.position = new Vector3(hit.point.x, hit.point.y + Radius, 0f);
            else transform.position += Vector3.down * step;
        }

        private void Finish(Fighter collector)
        {
            Finished?.Invoke(this, collector);
            Destroy(gameObject);
        }
    }
}
