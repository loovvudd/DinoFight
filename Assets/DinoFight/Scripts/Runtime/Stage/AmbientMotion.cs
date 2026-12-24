using UnityEngine;

namespace DinoFight.Stage
{
    /// <summary>Balanceo suave para decorado: nubes, islas flotantes, copas de árboles.</summary>
    public sealed class AmbientMotion : MonoBehaviour
    {
        [SerializeField] private Vector3 amplitude = new(0f, 0.15f, 0f);
        [SerializeField] private Vector3 tilt;
        [SerializeField, Min(0.1f)] private float period = 4f;
        [Tooltip("Ángulo de los pasos: imita la cadencia del pixel art. 0 = continuo.")]
        [SerializeField, Min(0f)] private float stepsPerSecond = 8f;

        private Vector3 _origin;
        private Quaternion _rotation;
        private float _phase;

        private void Awake()
        {
            _origin = transform.localPosition;
            _rotation = transform.localRotation;
            _phase = _origin.x * 0.7f + _origin.z * 0.3f;
        }

        private void Update()
        {
            float time = stepsPerSecond > 0f ? Mathf.Floor(Time.time * stepsPerSecond) / stepsPerSecond : Time.time;
            float wave = Mathf.Sin(time / period * Mathf.PI * 2f + _phase);
            transform.localPosition = _origin + amplitude * wave;
            transform.localRotation = _rotation * Quaternion.Euler(tilt * wave);
        }
    }
}
