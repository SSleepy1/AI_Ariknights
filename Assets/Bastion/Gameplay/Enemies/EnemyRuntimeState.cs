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
            CurrentMoveNodeIndex = 0;
            NextNodeIndex = 1;
            State = EnemyMovementState.Moving;
        }

        public BattlePath Path { get; }
        public Float2 Position => new Float2((float)PreciseX, (float)PreciseY);
        public int NextNodeIndex { get; internal set; }
        public float MoveSpeed { get; }
        public EnemyMovementState State { get; internal set; }
        public double WaitRemaining { get; internal set; }
        internal double WaitDuration { get; set; }
        internal double WaitElapsed { get; set; }
        internal double WaitCompensation { get; set; }
        internal double WaitTickDuration { get; set; }
        internal long WaitTickCount { get; set; }
        internal long WaitRequiredTickCount { get; set; }
        internal bool WaitUsesTickCount { get; set; }
        internal int CurrentMoveNodeIndex { get; set; }
        internal double SegmentProgress { get; set; }
        internal double MovementCompensation { get; set; }
        internal double PreciseX => GetPrecisePosition().x;
        internal double PreciseY => GetPrecisePosition().y;

        private (double x, double y) GetPrecisePosition()
        {
            Float2 start = Path[CurrentMoveNodeIndex].Position;
            if (NextNodeIndex >= Path.NodeCount || Path[NextNodeIndex].Kind == PathNodeKind.Stop)
            {
                return (start.X, start.Y);
            }

            Float2 end = Path[NextNodeIndex].Position;
            double dx = (double)end.X - start.X;
            double dy = (double)end.Y - start.Y;
            double segmentLength = Math.Sqrt(dx * dx + dy * dy);
            if (segmentLength == 0.0)
            {
                return (start.X, start.Y);
            }

            double progress = SegmentProgress + MovementCompensation;
            return (
                start.X + dx / segmentLength * progress,
                start.Y + dy / segmentLength * progress);
        }
    }
}
