using DinoFight.Audio;
using DinoFight.Fighters;
using DinoFight.Vfx;
using UnityEngine;

namespace DinoFight.Data
{
    /// <summary>Un ataque descrito solo con datos: tiempos, caja de golpe, empuje y sensaciones.</summary>
    [CreateAssetMenu(menuName = "DinoFight/Attack")]
    public sealed class AttackDefinition : ScriptableObject
    {
        [Header("Animación")]
        [SerializeField] private FighterClip clip = FighterClip.Bite;
        [Tooltip("Repite la animación en bucle en vez de ajustarla a la duración del ataque.")]
        [SerializeField] private bool loopClip;

        [Header("Tiempos (segundos)")]
        [SerializeField, Min(0f)] private float startup = 0.08f;
        [SerializeField, Min(0.01f)] private float active = 0.08f;
        [SerializeField, Min(0f)] private float recovery = 0.15f;

        [Header("Caja de golpe (relativa a los pies, mirando a la derecha)")]
        [SerializeField] private Vector2 hitboxCenter = new(0.55f, 0.5f);
        [SerializeField] private Vector2 hitboxSize = new(0.8f, 0.7f);

        [Header("Efecto")]
        [SerializeField, Min(0f)] private float damage = 8f;
        [SerializeField, Min(0f)] private float guardDamage = 14f;
        [SerializeField] private Vector2 knockback = new(6f, 4f);
        [Tooltip("Aumento del empuje por cada 100 % de daño de la víctima.")]
        [SerializeField, Min(0f)] private float knockbackGrowth = 1f;
        [SerializeField, Min(0f)] private float hitstun = 0.28f;
        [Tooltip("Lanza hacia abajo a quien esté en el aire.")]
        [SerializeField] private bool spike;

        [Header("Combo")]
        [Tooltip("Siguiente golpe de la cadena al volver a pulsar atacar. Opcional.")]
        [SerializeField] private AttackDefinition followUp;

        [Header("Movimiento propio")]
        [SerializeField] private Vector2 selfVelocity;
        [SerializeField] private bool overrideVertical;
        [Tooltip("Velocidad constante mientras el golpe está activo. Cero = no arrastra.")]
        [SerializeField] private Vector2 activeVelocity;
        [Tooltip("Mantiene la caja activa hasta tocar el suelo.")]
        [SerializeField] private bool activeUntilLanding;

        [Header("Especial")]
        [Tooltip("Segundos entre golpes a la misma víctima. Cero = un solo golpe.")]
        [SerializeField, Min(0f)] private float hitInterval;
        [Tooltip("Recibe daño sin interrumpir el ataque.")]
        [SerializeField] private bool armored;
        [Tooltip("Empuja hacia fuera a quien esté a cualquier lado.")]
        [SerializeField] private bool radial;
        [Tooltip("Segundos que congela a la víctima en vez de lanzarla.")]
        [SerializeField, Min(0f)] private float freeze;
        [Tooltip("Aparece detrás del rival más cercano a esta distancia. Cero = no se teletransporta.")]
        [SerializeField, Min(0f)] private float ambushRange;
        [SerializeField] private bool invulnerable;
        [SerializeField] private Projectile projectile;
        [SerializeField] private Vector2 projectileOffset = new(0.6f, 0.5f);
        [Tooltip("Lanza otro proyectil hacia atrás.")]
        [SerializeField] private bool bothSides;
        [SerializeField, Min(0f)] private float cooldown;
        [Tooltip("Destello propio al lanzarlo. Solo se usa en los especiales.")]
        [SerializeField] private VfxId castEffect;
        [Tooltip("Distancia al rival a la que la CPU lo considera útil.")]
        [SerializeField] private Vector2 usefulRange = new(0f, 1.5f);

        [Header("Sensación")]
        [SerializeField, Min(0f)] private float hitStop = 0.05f;
        [SerializeField, Range(0f, 1f)] private float shake = 0.3f;
        [SerializeField] private SoundCue swingCue = SoundCue.Swing;
        [SerializeField] private SoundCue hitCue = SoundCue.HitLight;

        public FighterClip Clip => clip;
        public bool LoopClip => loopClip;
        public float Startup => startup;
        public float Active => active;
        public float Recovery => recovery;
        public float Duration => startup + active + recovery;
        public Vector2 HitboxCenter => hitboxCenter;
        public Vector2 HitboxSize => hitboxSize;
        public float Damage => damage;
        public float GuardDamage => guardDamage;
        public Vector2 Knockback => knockback;
        public float KnockbackGrowth => knockbackGrowth;
        public float Hitstun => hitstun;
        public bool Spike => spike;
        public AttackDefinition FollowUp => followUp;
        public Vector2 SelfVelocity => selfVelocity;
        public bool OverrideVertical => overrideVertical;
        public VfxId CastEffect => castEffect;
        public Vector2 ActiveVelocity => activeVelocity;
        public float HitInterval => hitInterval;
        public bool Radial => radial;
        public float Freeze => freeze;
        public float AmbushRange => ambushRange;
        public bool Armored => armored;
        public bool Invulnerable => invulnerable;
        public Projectile Projectile => projectile;
        public Vector2 ProjectileOffset => projectileOffset;
        public bool BothSides => bothSides;
        public float Cooldown => cooldown;
        public Vector2 UsefulRange => usefulRange;
        public bool HasHitbox => hitboxSize.x > 0f;
        public bool ActiveUntilLanding => activeUntilLanding;
        public float HitStop => hitStop;
        public float Shake => shake;
        public SoundCue SwingCue => swingCue;
        public SoundCue HitCue => hitCue;

        /// <summary>Alcance horizontal desde el centro del cuerpo.</summary>
        public float Reach => hitboxCenter.x + hitboxSize.x * 0.5f;
    }
}
