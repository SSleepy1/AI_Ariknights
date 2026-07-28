using System;
using Bastion.Gameplay.Pathing;

namespace Bastion.Gameplay.Enemies
{
    public sealed class EnemyMovementSystem
    {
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

                double targetX = node.Position.X;
                double targetY = node.Position.Y;
                double dx = targetX - enemy.PreciseX;
                double dy = targetY - enemy.PreciseY;
                double distance = Math.Sqrt(dx * dx + dy * dy);
                if (distance == 0.0)
                {
                    enemy.SetPrecisePosition(targetX, targetY);
                    enemy.NextNodeIndex++;
                    MarkReachedIfComplete(enemy);
                    continue;
                }

                if (remainingDistance <= 0.0)
                {
                    return;
                }

                if (remainingDistance < distance)
                {
                    double ratio = remainingDistance / distance;
                    enemy.SetPrecisePosition(
                        enemy.PreciseX + dx * ratio,
                        enemy.PreciseY + dy * ratio);
                    return;
                }

                enemy.SetPrecisePosition(targetX, targetY);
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
