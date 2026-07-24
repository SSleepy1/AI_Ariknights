using System;
using Bastion.Core.Math;

namespace Bastion.Gameplay.Pathing
{
    public readonly struct PathNode
    {
        private PathNode(PathNodeKind kind, Float2 position, float duration)
        {
            Kind = kind;
            Position = position;
            Duration = duration;
        }

        public PathNodeKind Kind { get; }
        public Float2 Position { get; }
        public float Duration { get; }

        public static PathNode Move(Float2 position)
        {
            return new PathNode(PathNodeKind.Move, position, 0f);
        }

        public static PathNode Stop(Float2 position, float duration)
        {
            if (duration < 0f || float.IsNaN(duration) || float.IsInfinity(duration))
            {
                throw new ArgumentOutOfRangeException(nameof(duration));
            }

            return new PathNode(PathNodeKind.Stop, position, duration);
        }
    }
}
