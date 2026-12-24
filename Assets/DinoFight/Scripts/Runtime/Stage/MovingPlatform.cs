using UnityEngine;

namespace DinoFight.Stage
{
    /// <summary>Plataforma que va y viene suavemente entre su origen y un desplazamiento.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class MovingPlatform : MonoBehaviour, IMovingSurface
    {
        [SerializeField] private Vector2 travel = new(5f, 0f);
        [SerializeField, Min(0.5f)] private float period = 8f;

        private Vector3 _origin;
        private float _time;

        public Vector2 LastStep { get; private set; }

        private void Awake() => _origin = transform.position;

        private void FixedUpdate()
        {
            _time += Time.fixedDeltaTime;
            float phase = (1f - Mathf.Cos(_time / period * Mathf.PI * 2f)) * 0.5f;
            Vector3 target = _origin + (Vector3)(travel * phase);
            LastStep = target - transform.position;
            transform.position = target;
            Physics.SyncTransforms();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Vector3 from = Application.isPlaying ? _origin : transform.position;
            Gizmos.DrawLine(from, from + (Vector3)travel);
        }
    }
}
