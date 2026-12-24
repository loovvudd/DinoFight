using UnityEngine;

namespace DinoFight.Core
{
    /// <summary>Capas de física del proyecto, en un único lugar.</summary>
    public static class Layers
    {
        public const string SolidName = "Solid";
        public const string PlatformName = "Platform";
        public const string HurtboxName = "Hurtbox";

        public static int Solid => LayerMask.GetMask(SolidName);
        public static int Platform => LayerMask.GetMask(PlatformName);
        public static int Walkable => LayerMask.GetMask(SolidName, PlatformName);
        public static int Hurtbox => LayerMask.GetMask(HurtboxName);
    }
}
