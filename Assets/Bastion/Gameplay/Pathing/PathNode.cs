using System;
using Bastion.Core.Math;

namespace Bastion.Gameplay.Pathing
{
    public readonly struct PathNode
    {
        public const int AuthoredTickRate = 30;

        private PathNode(PathNodeKind kind, Float2 position, float duration, int waitTicks)
        {
            Kind = kind;
            Position = position;
            Duration = duration;
            WaitTicks = waitTicks;
        }

        public PathNodeKind Kind { get; }
        public Float2 Position { get; }
        public float Duration { get; }
        public int WaitTicks { get; }

        public static PathNode Move(Float2 position)
        {
            ValidatePosition(position);
            return new PathNode(PathNodeKind.Move, position, 0f, 0);
        }

        public static PathNode Stop(Float2 position, float duration)
        {
            ValidatePosition(position);

            if (duration < 0f || float.IsNaN(duration) || float.IsInfinity(duration))
            {
                throw new ArgumentOutOfRangeException(nameof(duration));
            }

            return new PathNode(PathNodeKind.Stop, position, duration, 0);
        }

        public static PathNode Stop(Float2 position, int waitTicks)
        {
            ValidatePosition(position);

            if (waitTicks <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(waitTicks));
            }

            return new PathNode(PathNodeKind.Stop, position,
                waitTicks / (float)AuthoredTickRate, waitTicks);
        }

        private static void ValidatePosition(Float2 position)
        {
            if (float.IsNaN(position.X) || float.IsInfinity(position.X) ||
                float.IsNaN(position.Y) || float.IsInfinity(position.Y))
            {
                throw new ArgumentOutOfRangeException(nameof(position));
            }
        }
    }
}
