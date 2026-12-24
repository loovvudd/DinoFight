using System.Collections.Generic;
using DinoFight.Core;
using UnityEngine;

namespace DinoFight.CameraRig
{
    /// <summary>Encuadra a los luchadores en perspectiva, se acerca o aleja y tiembla con los golpes.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class BattleCamera : MonoBehaviour
    {
        [SerializeField] private Camera lens;
        [SerializeField] private GameSettings settings;
        [Header("Encuadre")]
        [SerializeField] private float minDistance = 11f;
        [SerializeField] private float maxDistance = 23f;
        [SerializeField] private Vector2 margin = new(3.2f, 2.4f);
        [SerializeField] private float heightOffset = 0.9f;
        [SerializeField] private float pitch = 6f;
        [SerializeField, Min(0.01f)] private float smoothTime = 0.28f;
        [Header("Temblor")]
        [SerializeField] private float traumaDecay = 1.8f;
        [SerializeField] private float maxOffset = 0.45f;
        [SerializeField] private float maxRoll = 2.2f;

        private readonly List<Transform> _targets = new();
        private Rect _zone = new(-9f, -1f, 18f, 9f);
        private Transform _focus;
        private Vector3 _position;
        private Vector3 _velocity;
        private float _trauma;

        public void Setup(IEnumerable<Transform> targets, Rect zone)
        {
            _targets.Clear();
            _targets.AddRange(targets);
            _zone = zone;
            _position = Frame();
        }

        /// <summary>Sigue solo a uno (el ganador). Nulo vuelve a encuadrar a todos.</summary>
        public void FocusOn(Transform target) => _focus = target;

        /// <summary>Deja de encuadrar a quien ya no juega.</summary>
        public void Release(Transform target)
        {
            if (_targets.Count > 1) _targets.Remove(target);
        }

        public void AddTrauma(float amount) => _trauma = Mathf.Min(1f, _trauma + amount);

        /// <summary>Punto más cercano que se ve en pantalla, para no perder efectos fuera de cuadro.</summary>
        public Vector3 ClampToView(Vector3 point, float border = 0.06f)
        {
            Vector3 view = lens.WorldToViewportPoint(point);
            view.x = Mathf.Clamp(view.x, border, 1f - border);
            view.y = Mathf.Clamp(view.y, border, 1f - border);
            return lens.ViewportToWorldPoint(view);
        }

        private void LateUpdate()
        {
            if (_targets.Count == 0) return;
            _position = Vector3.SmoothDamp(_position, Frame(), ref _velocity, smoothTime, Mathf.Infinity, Time.unscaledDeltaTime);

            _trauma = Mathf.Max(0f, _trauma - traumaDecay * Time.unscaledDeltaTime);
            float shake = _trauma * _trauma * settings.ShakeStrength;
            float time = Time.unscaledTime * 28f;
            var offset = new Vector3(Noise(time, 0f), Noise(time, 7f)) * (maxOffset * shake);
            transform.SetPositionAndRotation(_position + offset,
                Quaternion.Euler(pitch, 0f, Noise(time, 13f) * maxRoll * shake));
        }

        private Vector3 Frame()
        {
            Bounds bounds = TargetBounds();
            float halfTan = Mathf.Tan(lens.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float forHeight = (bounds.extents.y + margin.y) / halfTan;
            float forWidth = (bounds.extents.x + margin.x) / (halfTan * lens.aspect);
            float distance = Mathf.Clamp(Mathf.Max(forHeight, forWidth), minDistance, maxDistance);

            float halfHeight = distance * halfTan;
            float x = ClampToZone(bounds.center.x, _zone.xMin, _zone.xMax, halfHeight * lens.aspect);
            float y = ClampToZone(bounds.center.y + heightOffset, _zone.yMin, _zone.yMax, halfHeight);
            float lift = Mathf.Tan(pitch * Mathf.Deg2Rad) * distance;
            return new Vector3(x, y + lift, -distance);
        }

        private Bounds TargetBounds()
        {
            if (_focus != null) return new Bounds(_focus.position + Vector3.up * 0.5f, Vector3.zero);
            var bounds = new Bounds(Clamp(_targets[0].position), Vector3.zero);
            for (int i = 1; i < _targets.Count; i++) bounds.Encapsulate(Clamp(_targets[i].position));
            return bounds;
        }

        private Vector3 Clamp(Vector3 point) => new(
            Mathf.Clamp(point.x, _zone.xMin, _zone.xMax), Mathf.Clamp(point.y, _zone.yMin, _zone.yMax), 0f);

        private static float ClampToZone(float value, float min, float max, float half) =>
            max - min <= half * 2f ? (min + max) * 0.5f : Mathf.Clamp(value, min + half, max - half);

        private static float Noise(float time, float seed) => Mathf.PerlinNoise(time, seed) * 2f - 1f;

        private void Reset() => lens = GetComponent<Camera>();
    }
}
