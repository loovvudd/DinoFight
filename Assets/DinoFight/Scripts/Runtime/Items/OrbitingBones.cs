using System.Collections.Generic;
using DinoFight.Audio;
using DinoFight.Core;
using DinoFight.Fighters;
using DinoFight.Vfx;
using UnityEngine;

namespace DinoFight.Items
{
    /// <summary>Huesos en órbita alrededor de un luchador. Desaparecen con el tiempo o si cae.</summary>
    public sealed class OrbitingBones : MonoBehaviour
    {
        private const float BoneRadius = 0.35f;
        private const float Hitstun = 0.3f;

        [SerializeField] private SpriteRenderer[] bones;
        [SerializeField, Min(0.1f)] private float orbit = 1.3f;
        [SerializeField] private float turnsPerSecond = 0.8f;
        [SerializeField] private float damage = 4f;
        [SerializeField] private Vector2 knockback = new(4f, 4f);
        [SerializeField, Min(0.05f)] private float hitInterval = 0.5f;

        private readonly List<IDamageable> _targets = new();
        private readonly Dictionary<IDamageable, float> _nextHit = new();
        private Fighter _owner;
        private VfxLibrary _vfx;
        private AudioChannel _audio;
        private float _left;
        private float _angle;

        public void Attach(Fighter owner, float duration, VfxLibrary vfx, AudioChannel audio)
        {
            _owner = owner;
            _left = duration;
            _vfx = vfx;
            _audio = audio;
            Arrange();
        }

        private void FixedUpdate()
        {
            _left -= Time.fixedDeltaTime;
            if (_left <= 0f || _owner.IsKnockedOut)
            {
                Destroy(gameObject);
                return;
            }
            _angle += turnsPerSecond * 360f * Time.fixedDeltaTime;
            Arrange();
            foreach (SpriteRenderer bone in bones) Strike(bone.transform.position);
        }

        private void Arrange()
        {
            transform.position = _owner.Center;
            for (int i = 0; i < bones.Length; i++)
            {
                float angle = _angle + i * 360f / bones.Length;
                bones[i].transform.localPosition = Quaternion.Euler(0f, 0f, angle) * Vector3.right * orbit + Vector3.back * 0.35f;
                // Giro a saltos de 45°, para que el hueso no pierda sus píxeles.
                bones[i].transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Round(angle * 2f / 45f) * 45f);
                bones[i].enabled = _left > 1.5f || Mathf.Repeat(_left, 0.2f) < 0.12f;
            }
        }

        private void Strike(Vector3 position)
        {
            position.z = 0f;
            AreaQuery.Targets(position, BoneRadius, _targets);
            foreach (IDamageable target in _targets)
            {
                if (ReferenceEquals(target, _owner) || (_nextHit.TryGetValue(target, out float next) && Time.time < next)) continue;
                float side = Mathf.Sign(((Component)target).transform.position.x - _owner.transform.position.x);
                var hit = new DamageInfo(damage, damage * 2f, new Vector2(knockback.x * side, knockback.y), 0.6f, Hitstun, position);
                if (target.ReceiveHit(hit) == HitOutcome.Ignored) continue;
                _nextHit[target] = Time.time + hitInterval;
                _vfx.Play(VfxId.HitLight, position);
                _audio.PlayCue(SoundCue.HitLight);
            }
        }
    }
}
