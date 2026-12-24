using System;
using UnityEngine;

namespace DinoFight.Data
{
    [Serializable]
    public struct FighterAttributes
    {
        [Min(0f)] public float runSpeed;
        [Min(1f)] public float sprintMultiplier;
        [Min(0f)] public float jumpSpeed;
        [Min(0)] public int airJumps;
        [Min(0f)] public float dashSpeed;
        [Tooltip("Resistencia a salir despedido: más peso, menos vuelo.")]
        [Min(0.1f)] public float weight;
        [Min(0f)] public float power;
        [Min(1f)] public float maxGuard;

        public static FighterAttributes Default => new()
        {
            runSpeed = 5f, sprintMultiplier = 1.4f, jumpSpeed = 10.5f, airJumps = 1,
            dashSpeed = 13f, weight = 1f, power = 1f, maxGuard = 100f
        };
    }

    [Serializable]
    public sealed class Moveset
    {
        public AttackDefinition neutral;
        public AttackDefinition side;
        public AttackDefinition up;
        public AttackDefinition down;
        public AttackDefinition air;
        public AttackDefinition airSide;
        public AttackDefinition airDown;
        public AttackDefinition dash;
        [Tooltip("Se lanza manteniendo pulsado atacar.")]
        public AttackDefinition special;

        /// <summary>El especial o cualquiera de sus continuaciones.</summary>
        public bool IsSpecial(AttackDefinition attack)
        {
            for (AttackDefinition step = special; step != null; step = step.FollowUp) if (step == attack) return true;
            return false;
        }

        /// <summary>Elige el ataque según la dirección pulsada y si el luchador está en el aire.</summary>
        public AttackDefinition Select(bool grounded, Vector2 direction)
        {
            if (direction.y > 0.5f) return up;
            bool sideways = Mathf.Abs(direction.x) > 0.3f;
            if (direction.y < -0.5f) return grounded ? down : airDown;
            if (sideways) return grounded ? side : airSide;
            return grounded ? neutral : air;
        }
    }

    /// <summary>Ficha de un dinosaurio seleccionable. Añadir uno nuevo no requiere tocar código.</summary>
    [CreateAssetMenu(menuName = "DinoFight/Fighter")]
    public sealed class FighterDefinition : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private string epithet;
        [SerializeField, TextArea] private string description;
        [SerializeField] private Color themeColor = Color.white;
        [SerializeField] private SpriteClipSet clips;
        [SerializeField] private FighterAttributes attributes = FighterAttributes.Default;
        [SerializeField] private Moveset moveset = new();

        [Header("Movimiento especial")]
        [SerializeField] private string specialName;
        [SerializeField, TextArea] private string specialHint;

        public string DisplayName => displayName;
        public string Epithet => epithet;
        public string Description => description;
        public Color ThemeColor => themeColor;
        public SpriteClipSet Clips => clips;
        public FighterAttributes Attributes => attributes;
        public Moveset Moveset => moveset;
        public string SpecialName => specialName;
        public string SpecialHint => specialHint;
        public FighterRatings Ratings => new(attributes);
        public Sprite Portrait => clips.Get(FighterClip.Idle).FrameAt(0f);
    }
}
