using System;
using Bastion.Core.Math;
using Bastion.Gameplay.Pathing;

namespace Bastion.Gameplay.Enemies
{
    public sealed class EnemyRuntimeState
    {
        public EnemyRuntimeState(BattlePath path, float moveSpeed)
        {
            Path = path ?? throw new ArgumentNullException(nameof(path));
            if (path[path.NodeCount - 1].Kind != PathNodeKind.Move)
            {
                throw new ArgumentException("Enemy path must end with a move node.", nameof(path));
            }

            if (moveSpeed <= 0f || float.IsNaN(moveSpeed) || float.IsInfinity(moveSpeed))
            {
                throw new ArgumentOutOfRangeException(nameof(moveSpeed));
            }

            MoveSpeed = moveSpeed;
            PreciseX = path[0].Position.X;
            PreciseY = path[0].Position.Y;
            NextNodeIndex = 1;
            State = EnemyMovementState.Moving;
        }

        public BattlePath Path { get; }
        public Float2 Position => new Float2((float)PreciseX, (float)PreciseY);
        public int NextNodeIndex { get; internal set; }
        public float MoveSpeed { get; }
        public EnemyMovementState State { get; internal set; }
        public double WaitRemaining { get; internal set; }
        internal double PreciseX { get; private set; }
        internal double PreciseY { get; private set; }

        internal void SetPrecisePosition(double x, double y)
        {
            PreciseX = x;
            PreciseY = y;
        }
    }
}
