using System.Collections.Generic;
using DinoFight.Audio;
using DinoFight.Fighters;
using DinoFight.Stage;
using DinoFight.Vfx;
using UnityEngine;

namespace DinoFight.Items
{
    /// <summary>Deja caer objetos al azar siguiendo las reglas elegidas en el menú.</summary>
    public sealed class ItemSpawner : MonoBehaviour, IMatchActivity
    {
        [SerializeField] private ItemRules rules;
        [SerializeField] private ItemPickup pickupPrefab;
        [SerializeField] private Vector2 rangeX = new(-6f, 6f);
        [SerializeField] private float spawnHeight = 7f;
        [SerializeField] private VfxLibrary vfx;
        [SerializeField] private AudioChannel audioChannel;

        private readonly List<ItemPickup> _active = new();
        private IReadOnlyList<Fighter> _fighters;
        private float _timer;

        public ItemRules Rules => rules;
        public IReadOnlyList<ItemPickup> Active => _active;

        public void Setup(IReadOnlyList<Fighter> fighters) => _fighters = fighters;

        public void SetRunning(bool running)
        {
            enabled = running;
            _timer = rules.Interval * 0.6f;
        }

        /// <summary>Suelta un objeto concreto.</summary>
        public ItemPickup Spawn(ItemEffect effect, Vector3 position)
        {
            ItemPickup pickup = Instantiate(pickupPrefab, position, Quaternion.identity, transform);
            pickup.Setup(effect);
            pickup.Finished += OnFinished;
            _active.Add(pickup);
            return pickup;
        }

        private void Awake() => SetRunning(false);

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = rules.Interval * Random.Range(0.8f, 1.3f);
            // Uno por luchador como mucho, para que siempre haya algo que disputar sin llenar el suelo.
            if (_active.Count >= _fighters.Count) return;
            ItemEffect effect = rules.Pick();
            if (effect != null) Spawn(effect, new Vector3(Random.Range(rangeX.x, rangeX.y), spawnHeight, 0f));
        }

        private void OnFinished(ItemPickup pickup, Fighter collector)
        {
            _active.Remove(pickup);
            if (collector == null) return;
            pickup.Effect.Apply(new ItemUse(collector, _fighters, pickup.transform.position, transform, vfx, audioChannel));
            collector.View.Flash(pickup.Effect.Glow, 0.5f);
            vfx.Play(pickup.Effect.Harmful ? VfxId.Poison : VfxId.Sparkle, collector.Center);
            audioChannel.PlayCue(pickup.Effect.Cue);
        }
    }
}
