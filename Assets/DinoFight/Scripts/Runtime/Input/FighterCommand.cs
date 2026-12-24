using UnityEngine;

namespace DinoFight.Input
{
    /// <summary>Intención de un luchador durante un paso de simulación.</summary>
    public struct FighterCommand
    {
        public Vector2 Move;
        public bool JumpPressed;
        public bool JumpHeld;
        public bool AttackPressed;
        public bool AttackHeld;
        public bool GuardHeld;
        public bool DashPressed;
        public bool DashHeld;
    }

    /// <summary>Origen de las órdenes: una persona, la CPU o nadie.</summary>
    public interface ICommandSource
    {
        /// <summary>Se llama una vez por paso fijo. Las pulsaciones leídas quedan consumidas.</summary>
        FighterCommand Read(float deltaTime);
    }

    public sealed class NullCommandSource : ICommandSource
    {
        public static readonly NullCommandSource Instance = new();
        public FighterCommand Read(float deltaTime) => default;
    }
}
