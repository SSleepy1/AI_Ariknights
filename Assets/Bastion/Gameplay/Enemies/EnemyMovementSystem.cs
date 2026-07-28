using System;
using Bastion.Core.Math;
using Bastion.Gameplay.Pathing;

namespace Bastion.Gameplay.Enemies
{
    public sealed class EnemyMovementSystem
    {
        private const double DistanceComparisonRelativeTolerance = 4e-8;

        public void Advance(EnemyRuntimeState enemy, double tickDuration)
        {
            if (enemy == null)
            {
                throw new ArgumentNullException(nameof(enemy));
            }

            if (tickDuration < 0.0 || double.IsNaN(tickDuration) || double.IsInfinity(tickDuration))
            {
                throw new ArgumentOutOfRangeException(nameof(tickDuration));
            }

            if (tickDuration == 0.0 || enemy.State == EnemyMovementState.Reached)
            {
                return;
            }

            if (enemy.State == EnemyMovementState.Waiting)
            {
                enemy.WaitRemaining = Math.Max(0.0, enemy.WaitRemaining - tickDuration);
                if (enemy.WaitRemaining <= 0.0)
                {
                    enemy.State = EnemyMovementState.Moving;
                }

                return;
            }

            double remainingDistance = enemy.MoveSpeed * tickDuration;
            while (enemy.State == EnemyMovementState.Moving)
            {
                if (enemy.NextNodeIndex >= enemy.Path.NodeCount)
                {
                    enemy.State = EnemyMovementState.Reached;
                    return;
                }

                PathNode node = enemy.Path[enemy.NextNodeIndex];
                if (node.Kind == PathNodeKind.Stop)
                {
                    enemy.NextNodeIndex++;
                    enemy.WaitRemaining = node.Duration;
                    enemy.State = EnemyMovementState.Waiting;
                    return;
                }

                double dx = (double)node.Position.X - enemy.Position.X;
                double dy = (double)node.Position.Y - enemy.Position.Y;
                double distance = Math.Sqrt(dx * dx + dy * dy);
                if (distance == 0.0)
                {
                    enemy.Position = node.Position;
                    enemy.NextNodeIndex++;
                    MarkReachedIfComplete(enemy);
                    continue;
                }

                if (remainingDistance <= 0.0)
                {
                    return;
                }

                double comparisonTolerance = Math.Max(
                    Math.Abs(distance),
                    Math.Abs(remainingDistance)) * DistanceComparisonRelativeTolerance + double.Epsilon;
                if (remainingDistance < distance && distance - remainingDistance > comparisonTolerance)
                {
                    double ratio = remainingDistance / distance;
                    enemy.Position = new Float2(
                        (float)(enemy.Position.X + dx * ratio),
                        (float)(enemy.Position.Y + dy * ratio));
                    return;
                }

                enemy.Position = node.Position;
                remainingDistance -= distance;
                enemy.NextNodeIndex++;
                MarkReachedIfComplete(enemy);
            }
        }

        private static void MarkReachedIfComplete(EnemyRuntimeState enemy)
        {
            if (enemy.NextNodeIndex >= enemy.Path.NodeCount)
            {
                enemy.State = EnemyMovementState.Reached;
            }
        }
    }
}
