using UnityEngine;

namespace DinoFight.Data
{
    /// <summary>Dificultad de la CPU expresada en datos.</summary>
    [CreateAssetMenu(menuName = "DinoFight/CPU Profile")]
    public sealed class CpuProfile : ScriptableObject
    {
        [SerializeField] private string displayName;
        [Tooltip("Cada cuánto vuelve a decidir qué hacer.")]
        [SerializeField, Range(0.05f, 1.5f)] private float reactionTime = 0.3f;
        [SerializeField, Range(0f, 1f)] private float aggression = 0.5f;
        [SerializeField, Range(0f, 1f)] private float guardChance = 0.4f;
        [SerializeField, Range(0f, 1f)] private float mobility = 0.4f;
        [Tooltip("Probabilidad de encadenar otro golpe cuando acierta.")]
        [SerializeField, Range(0f, 1f)] private float comboSkill = 0.4f;
        [Tooltip("Un rival pasivo solo se queda quieto: sirve para practicar.")]
        [SerializeField] private bool passive;

        public string DisplayName => displayName;
        public float ReactionTime => reactionTime;
        public float Aggression => aggression;
        public float GuardChance => guardChance;
        public float Mobility => mobility;
        public float ComboSkill => comboSkill;
        public bool Passive => passive;
    }
}
