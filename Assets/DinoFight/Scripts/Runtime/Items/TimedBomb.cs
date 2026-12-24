using System.Collections.Generic;
using DinoFight.Audio;
using DinoFight.Core;
using DinoFight.Vfx;
using UnityEngine;

namespace DinoFight.Items
{
    /// <summary>Parpadea cada vez más deprisa y explota golpeando a todos los que estén cerca.</summary>
    public sealed class TimedBomb : MonoBehaviour
    {
        private const float Hitstun = 0.4f;

        [SerializeField] private SpriteRenderer sprite;
        [SerializeField, Min(0.1f)] private float fuse = 1.3f;
        [SerializeField, Min(0.1f)] private float radius = 2f;
        [SerializeField] private float damage = 18f;
        [SerializeField] private Vector2 knockback = new(6.5f, 7f);
        [SerializeField] private float knockbackGrowth = 1.3f;

        private readonly List<IDamageable> _targets = new();
        private VfxLibrary _vfx;
        private AudioChannel _audio;
        private float _left;

        public void Arm(VfxLibrary vfx, AudioChannel audio)
        {
            _vfx = vfx;
            _audio = audio;
            _left = fuse;
        }

        private void FixedUpdate()
        {
            _left -= Time.fixedDeltaTime;
            if (_left <= 0f) Explode();
        }

        private void Update()
        {
            float urgency = 1f - Mathf.Clamp01(_left / fuse);
            bool lit = Mathf.Repeat(_left * Mathf.Lerp(5f, 14f, urgency), 1f) < 0.5f;
            sprite.color = lit ? new Color(1f, 0.45f, 0.35f) : Color.white;
            sprite.transform.localScale = Vector3.one * (1f + urgency * 0.35f + (lit ? 0.08f : 0f));
        }

        private void Explode()
        {
            AreaQuery.Targets(transform.position, radius, _targets);
            foreach (IDamageable target in _targets)
            {
                float side = Mathf.Sign(((Component)target).transform.position.x - transform.position.x);
                target.ReceiveHit(new DamageInfo(damage, damage * 2f, new Vector2(knockback.x * side, knockback.y), knockbackGrowth, Hitstun, transform.position));
            }
            _vfx.Play(VfxId.Explosion, transform.position, 1, 1.5f);
            _audio.PlayCue(SoundCue.Explosion);
            Destroy(gameObject);
        }
    }
}
