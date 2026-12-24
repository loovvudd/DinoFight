using UnityEngine;

namespace DinoFight.Core
{
    /// <summary>
    /// Suaviza en pantalla un objeto que se simula en FixedUpdate. Se coloca en el hijo visual:
    /// la simulación del padre queda intacta.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class FixedStepInterpolator : MonoBehaviour
    {
        private const float TeleportDistance = 2.5f;

        private Transform _source;
        private Vector3 _offset;
        private Vector3 _previous;
        private Vector3 _current;

        private void Awake()
        {
            _source = transform.parent;
            _offset = transform.localPosition;
        }

        private void OnEnable() => _previous = _current = _source.position;

        private void FixedUpdate()
        {
            _previous = _current;
            _current = _source.position;
            if ((_current - _previous).sqrMagnitude > TeleportDistance * TeleportDistance) _previous = _current;
        }

        private void LateUpdate()
        {
            float t = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
            transform.position = Vector3.Lerp(_previous, _current, t) + _offset;
        }
    }
}
