using DinoFight.Core;
using DinoFight.Stage;
using UnityEngine;

namespace DinoFight.Fighters
{
    /// <summary>
    /// Movimiento cinemático sobre el plano XY contra colisionadores 3D. Resuelve suelo, paredes,
    /// plataformas atravesables y plataformas móviles. No sabe nada de combate ni de controles.
    /// </summary>
    public sealed class FighterMotor : MonoBehaviour
    {
        private const float Skin = 0.02f;
        private const float GroundProbe = 0.06f;
        private const float DropDuration = 0.22f;

        [SerializeField] private Vector2 bodySize = new(0.6f, 1f);
        [SerializeField] private float gravity = 30f;
        [SerializeField] private float maxFallSpeed = 16f;

        private readonly RaycastHit[] _hits = new RaycastHit[8];
        private float _dropTimer;

        public Vector2 Velocity { get; set; }
        public bool IsGrounded { get; private set; }
        public bool GravityEnabled { get; set; } = true;
        /// <summary>Multiplica la gravedad y la caída máxima (planear).</summary>
        public float GravityScale { get; set; } = 1f;
        public Vector2 BodySize => bodySize;
        public float Gravity => gravity;
        /// <summary>Superficie bajo los pies, o nulo en el aire.</summary>
        public Collider Ground { get; private set; }
        /// <summary>Agarre de la superficie actual: 1 normal, cerca de 0 hielo.</summary>
        public float Grip { get; private set; } = 1f;
        public Vector3 Center => transform.position + Vector3.up * (bodySize.y * 0.5f);

        public void Teleport(Vector3 position)
        {
            transform.position = new Vector3(position.x, position.y, 0f);
            Velocity = Vector2.zero;
            SetGround(null);
            _dropTimer = 0f;
        }

        /// <summary>Atraviesa hacia abajo la plataforma que se pisa. Devuelve falso si el suelo es macizo.</summary>
        public bool TryDropThrough()
        {
            if (Ground == null || !IsOneWay(Ground)) return false;
            _dropTimer = DropDuration;
            SetGround(null);
            return true;
        }

        public void Accelerate(float targetSpeedX, float acceleration, float deltaTime)
        {
            Vector2 velocity = Velocity;
            velocity.x = Mathf.MoveTowards(velocity.x, targetSpeedX, acceleration * deltaTime);
            Velocity = velocity;
        }

        public void Step(float deltaTime)
        {
            _dropTimer = Mathf.Max(0f, _dropTimer - deltaTime);
            CarryWithSurface();

            Vector2 velocity = Velocity;
            if (GravityEnabled) velocity.y = Mathf.Max(velocity.y - gravity * GravityScale * deltaTime, -maxFallSpeed * GravityScale);

            MoveHorizontally(ref velocity, deltaTime);
            MoveVertically(ref velocity, deltaTime);
            Velocity = velocity;
        }

        /// <summary>Desplaza sin acumular velocidad, respetando las paredes.</summary>
        public void Nudge(float deltaX) => TranslateX(deltaX);

        private void CarryWithSurface()
        {
            if (Ground != null && Ground.TryGetComponent(out IMovingSurface surface))
            {
                TranslateX(surface.LastStep.x);
                transform.position += Vector3.up * surface.LastStep.y;
            }
        }

        private void MoveHorizontally(ref Vector2 velocity, float deltaTime)
        {
            if (!TranslateX(velocity.x * deltaTime)) velocity.x = 0f;
        }

        private bool TranslateX(float delta)
        {
            if (Mathf.Approximately(delta, 0f)) return true;
            Vector3 direction = Vector3.right * Mathf.Sign(delta);
            var half = new Vector3(bodySize.x * 0.5f - Skin, bodySize.y * 0.5f - Skin * 2f, 0.2f);
            bool blocked = Physics.BoxCast(Center, half, direction, out RaycastHit hit, Quaternion.identity,
                Mathf.Abs(delta) + Skin, Layers.Solid, QueryTriggerInteraction.Ignore);
            float distance = blocked ? Mathf.Max(0f, hit.distance - Skin) : Mathf.Abs(delta);
            transform.position += direction * distance;
            return !blocked;
        }

        private void MoveVertically(ref Vector2 velocity, float deltaTime)
        {
            float delta = velocity.y * deltaTime;
            if (delta > 0f)
            {
                SetGround(null);
                if (CastSolid(Vector3.up, delta, out float ceiling))
                {
                    delta = ceiling;
                    velocity.y = 0f;
                }
                transform.position += Vector3.up * delta;
                return;
            }

            float probe = -delta + (IsGrounded ? GroundProbe : 0f);
            if (GravityEnabled && FindFloor(probe, out Collider floor))
            {
                Vector3 position = transform.position;
                position.y = floor.bounds.max.y;
                transform.position = position;
                velocity.y = 0f;
                SetGround(floor);
            }
            else
            {
                transform.position += Vector3.up * delta;
                SetGround(null);
            }
        }

        private bool CastSolid(Vector3 direction, float distance, out float allowed)
        {
            var half = new Vector3(bodySize.x * 0.5f - Skin, bodySize.y * 0.5f - Skin, 0.2f);
            bool blocked = Physics.BoxCast(Center, half, direction, out RaycastHit hit, Quaternion.identity,
                distance + Skin, Layers.Solid, QueryTriggerInteraction.Ignore);
            allowed = blocked ? Mathf.Max(0f, hit.distance - Skin) : distance;
            return blocked;
        }

        /// <summary>Busca el suelo más alto que los pies vayan a cruzar en este paso.</summary>
        private bool FindFloor(float distance, out Collider floor)
        {
            floor = null;
            const float lift = 0.3f;
            float feet = transform.position.y;
            var half = new Vector3(bodySize.x * 0.5f - Skin, 0.02f, 0.2f);
            Vector3 origin = transform.position + Vector3.up * lift;
            int count = Physics.BoxCastNonAlloc(origin, half, Vector3.down, _hits, Quaternion.identity,
                lift + distance, Layers.Walkable, QueryTriggerInteraction.Ignore);

            float best = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
            {
                Collider candidate = _hits[i].collider;
                float top = candidate.bounds.max.y;
                bool oneWay = IsOneWay(candidate);
                if (oneWay && _dropTimer > 0f) continue;
                if (top > feet + (oneWay ? 0.05f : lift * 0.5f) || top <= best) continue;
                best = top;
                floor = candidate;
            }
            return floor != null;
        }

        private void SetGround(Collider ground)
        {
            IsGrounded = ground != null;
            if (ground == Ground) return;
            Ground = ground;
            Grip = ground != null && ground.TryGetComponent(out SurfaceGrip grip) ? grip.Value : 1f;
        }

        private static bool IsOneWay(Collider collider) => ((1 << collider.gameObject.layer) & Layers.Platform) != 0;
    }
}
