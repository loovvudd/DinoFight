using System.Collections.Generic;
using DinoFight.Audio;
using DinoFight.Vfx;
using UnityEngine;

namespace DinoFight.Stage
{
    /// <summary>Avisa con una marca en el cielo y poco después suelta un peligro en esa columna.</summary>
    public sealed class HazardSpawner : MonoBehaviour, IMatchActivity
    {
        [SerializeField] private FallingHazard[] prefabs;
        [SerializeField] private Vector2 rangeX = new(-8f, 8f);
        [SerializeField] private float spawnHeight = 9f;
        [SerializeField] private float lowestY = -8f;
        [SerializeField, Min(0.5f)] private float interval = 4f;
        [SerializeField, Min(0f)] private float warningTime = 0.8f;
        [SerializeField] private SpriteRenderer warningPrefab;
        [SerializeField] private VfxLibrary vfx;
        [SerializeField] private VfxId impactEffect = VfxId.Explosion;
        [SerializeField] private AudioChannel audioChannel;
        [SerializeField] private SoundCue impactCue = SoundCue.Explosion;

        private readonly List<FallingHazard> _active = new();
        private float _timer;
        private float _pendingX;
        private SpriteRenderer _warning;

        public IReadOnlyList<FallingHazard> Active => _active;

        public void SetRunning(bool running)
        {
            enabled = running;
            _timer = interval;
            if (_warning != null) _warning.enabled = false;
        }

        private void Awake()
        {
            _warning = Instantiate(warningPrefab, transform);
            SetRunning(false);
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > warningTime) return;

            if (!_warning.enabled)
            {
                _pendingX = Random.Range(rangeX.x, rangeX.y);
                _warning.transform.position = new Vector3(_pendingX, spawnHeight - 3.2f, 0f);
                _warning.enabled = true;
            }
            _warning.color = new Color(1f, 1f, 1f, Mathf.PingPong(Time.time * 6f, 1f));
            if (_timer <= 0f) Spawn();
        }

        private void Spawn()
        {
            _warning.enabled = false;
            _timer = interval * Random.Range(0.75f, 1.25f);
            FallingHazard hazard = Instantiate(prefabs[Random.Range(0, prefabs.Length)],
                new Vector3(_pendingX, spawnHeight, 0f), Quaternion.identity, transform);
            hazard.Launch(lowestY);
            hazard.Finished += OnFinished;
            _active.Add(hazard);
        }

        private void OnFinished(FallingHazard hazard)
        {
            _active.Remove(hazard);
            vfx.Play(impactEffect, hazard.transform.position);
            audioChannel.PlayCue(impactCue);
        }
    }

    /// <summary>Elemento del escenario que solo funciona mientras se pelea.</summary>
    public interface IMatchActivity
    {
        void SetRunning(bool running);
    }
}
