using UnityEngine;

namespace DinoFight.Stage
{
    /// <summary>Agarre de una superficie. El hielo usa valores bajos y hace patinar.</summary>
    public sealed class SurfaceGrip : MonoBehaviour
    {
        [SerializeField, Range(0.02f, 1f)] private float value = 0.15f;
        public float Value => value;
    }
}
