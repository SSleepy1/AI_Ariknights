using System;
using Bastion.Gameplay.Pathing;

namespace Bastion.Gameplay.Enemies
{
    public sealed class EnemyMovementSystem
    {
        private const double WaitRelativeRoundingBound = 8.8817841970012523e-16;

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

            double movementBudget = enemy.MoveSpeed * tickDuration;
            if (movementBudget <= 0.0 || double.IsNaN(movementBudget) || double.IsInfinity(movementBudget))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(tickDuration),
                    "Movement budget must be finite and positive.");
            }

            if (enemy.State == EnemyMovementState.Waiting)
            {
                AddWaitElapsed(enemy, tickDuration);
                double elapsed = enemy.WaitElapsed + enemy.WaitCompensation;
                double scale = Math.Max(enemy.WaitDuration, Math.Abs(elapsed));
                double roundingBound = Math.Max(
                    double.Epsilon,
                    scale * WaitRelativeRoundingBound);
                if (enemy.WaitDuration - elapsed <= roundingBound)
                {
                    enemy.WaitRemaining = 0.0;
                    enemy.State = EnemyMovementState.Moving;
                }
                else
                {
                    enemy.WaitRemaining = Math.Max(0.0, enemy.WaitDuration - elapsed);
                }

                return;
            }

            double remainingDistance = movementBudget;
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
                    enemy.WaitDuration = node.Duration;
                    enemy.WaitElapsed = 0.0;
                    enemy.WaitCompensation = 0.0;
                    enemy.WaitRemaining = enemy.WaitDuration;
                    enemy.State = EnemyMovementState.Waiting;
                    return;
                }

                PathNode startNode = enemy.Path[enemy.CurrentMoveNodeIndex];
                double dx = (double)node.Position.X - startNode.Position.X;
                double dy = (double)node.Position.Y - startNode.Position.Y;
                double segmentLength = Math.Sqrt(dx * dx + dy * dy);
                if (segmentLength == 0.0)
                {
                    CompleteMoveNode(enemy);
                    continue;
                }

                if (remainingDistance <= 0.0)
                {
                    return;
                }

                AddSegmentProgress(enemy, remainingDistance);
                remainingDistance = 0.0;
                if (!HasReachedSegmentEnd(enemy, segmentLength))
                {
                    return;
                }

                remainingDistance =
                    (enemy.SegmentProgress - segmentLength) + enemy.MovementCompensation;
                CompleteMoveNode(enemy);
            }
        }

        private static void AddWaitElapsed(EnemyRuntimeState enemy, double duration)
        {
            double sum = enemy.WaitElapsed;
            double updated = sum + duration;
            if (double.IsInfinity(updated))
            {
                enemy.WaitElapsed = updated;
                enemy.WaitCompensation = 0.0;
                return;
            }

            if (Math.Abs(sum) >= Math.Abs(duration))
            {
                enemy.WaitCompensation += (sum - updated) + duration;
            }
            else
            {
                enemy.WaitCompensation += (duration - updated) + sum;
            }

            enemy.WaitElapsed = updated;
        }

        private static void AddSegmentProgress(EnemyRuntimeState enemy, double distance)
        {
            double sum = enemy.SegmentProgress;
            double updated = sum + distance;
            if (Math.Abs(sum) >= Math.Abs(distance))
            {
                enemy.MovementCompensation += (sum - updated) + distance;
            }
            else
            {
                enemy.MovementCompensation += (distance - updated) + sum;
            }

            enemy.SegmentProgress = updated;
        }

        private static bool HasReachedSegmentEnd(EnemyRuntimeState enemy, double segmentLength)
        {
            if (enemy.SegmentProgress > segmentLength)
            {
                return enemy.MovementCompensation >= 0.0 ||
                    enemy.SegmentProgress - segmentLength >= -enemy.MovementCompensation;
            }

            if (enemy.SegmentProgress < segmentLength)
            {
                return enemy.MovementCompensation >= segmentLength - enemy.SegmentProgress;
            }

            return enemy.MovementCompensation >= 0.0;
        }

        private static void CompleteMoveNode(EnemyRuntimeState enemy)
        {
            enemy.CurrentMoveNodeIndex = enemy.NextNodeIndex;
            enemy.NextNodeIndex++;
            enemy.SegmentProgress = 0.0;
            enemy.MovementCompensation = 0.0;
            MarkReachedIfComplete(enemy);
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
