using System;
using Bastion.Gameplay.Pathing;

namespace Bastion.Gameplay.Enemies
{
    public sealed class EnemyMovementSystem
    {
        private const double LongExclusiveUpperBound = 9223372036854775808d;

        public void Advance(EnemyRuntimeState enemy, double tickDuration)
        {
            if (enemy == null) throw new ArgumentNullException(nameof(enemy));
            AdvanceCore(enemy, tickDuration, false, 0, enemy.MoveSpeed);
        }

        public void Advance(
            EnemyRuntimeState enemy,
            double tickDuration,
            float moveSpeed)
        {
            if (enemy == null) throw new ArgumentNullException(nameof(enemy));
            AdvanceCore(enemy, tickDuration, false, 0, moveSpeed);
        }

        public bool AdvanceUntilMoveNode(
            EnemyRuntimeState enemy,
            double tickDuration,
            int stopAtMoveNodeIndex)
        {
            if (enemy == null) throw new ArgumentNullException(nameof(enemy));
            return AdvanceCore(
                enemy, tickDuration, true, stopAtMoveNodeIndex, enemy.MoveSpeed);
        }

        public bool AdvanceUntilMoveNode(
            EnemyRuntimeState enemy,
            double tickDuration,
            int stopAtMoveNodeIndex,
            float moveSpeed)
        {
            if (enemy == null) throw new ArgumentNullException(nameof(enemy));
            return AdvanceCore(enemy, tickDuration, true, stopAtMoveNodeIndex, moveSpeed);
        }

        private static bool AdvanceCore(
            EnemyRuntimeState enemy,
            double tickDuration,
            bool hasStopMoveNode,
            int stopAtMoveNodeIndex,
            float moveSpeed)
        {
            if (enemy == null)
            {
                throw new ArgumentNullException(nameof(enemy));
            }

            if (tickDuration < 0.0 || double.IsNaN(tickDuration) || double.IsInfinity(tickDuration))
            {
                throw new ArgumentOutOfRangeException(nameof(tickDuration));
            }

            if (hasStopMoveNode &&
                (stopAtMoveNodeIndex <= 0 ||
                    stopAtMoveNodeIndex >= enemy.Path.NodeCount ||
                    enemy.Path[stopAtMoveNodeIndex].Kind != PathNodeKind.Move))
            {
                throw new ArgumentOutOfRangeException(nameof(stopAtMoveNodeIndex));
            }

            if (moveSpeed <= 0f || float.IsNaN(moveSpeed) || float.IsInfinity(moveSpeed))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(moveSpeed),
                    "Domain movement speed must be finite and positive.");
            }

            if (tickDuration == 0.0 || enemy.State == EnemyMovementState.Reached)
            {
                return false;
            }

            double movementBudget = (double)moveSpeed * tickDuration;
            if (movementBudget <= 0.0 || double.IsNaN(movementBudget) || double.IsInfinity(movementBudget))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(tickDuration),
                    "Movement budget must be finite and positive.");
            }

            if (enemy.State == EnemyMovementState.Waiting)
            {
                AddWaitElapsed(enemy, tickDuration);
                if (enemy.WaitUsesTickCount && tickDuration == enemy.WaitTickDuration)
                {
                    enemy.WaitTickCount++;
                }
                else
                {
                    enemy.WaitUsesTickCount = false;
                }

                bool completed = enemy.WaitUsesTickCount
                    ? enemy.WaitTickCount >= enemy.WaitRequiredTickCount
                    : HasCompletedWait(enemy);
                if (completed)
                {
                    enemy.WaitRemaining = 0.0;
                    enemy.State = EnemyMovementState.Moving;
                }
                else
                {
                    enemy.WaitRemaining = Math.Max(
                        0.0,
                        (enemy.WaitDuration - enemy.WaitElapsed) - enemy.WaitCompensation);
                }

                return false;
            }

            double remainingDistance = movementBudget;
            while (enemy.State == EnemyMovementState.Moving)
            {
                if (enemy.NextNodeIndex >= enemy.Path.NodeCount)
                {
                    enemy.State = EnemyMovementState.Reached;
                    return false;
                }

                PathNode node = enemy.Path[enemy.NextNodeIndex];
                if (node.Kind == PathNodeKind.Stop)
                {
                    enemy.NextNodeIndex++;
                    enemy.WaitDuration = node.Duration;
                    enemy.WaitElapsed = 0.0;
                    enemy.WaitCompensation = 0.0;
                    enemy.WaitRemaining = enemy.WaitDuration;
                    ConfigureWaitTickCount(enemy, tickDuration, node.WaitTicks);
                    enemy.State = EnemyMovementState.Waiting;
                    return false;
                }

                PathNode startNode = enemy.Path[enemy.CurrentMoveNodeIndex];
                double dx = (double)node.Position.X - startNode.Position.X;
                double dy = (double)node.Position.Y - startNode.Position.Y;
                double segmentLength = Math.Sqrt(dx * dx + dy * dy);
                if (segmentLength == 0.0)
                {
                    bool stopped = hasStopMoveNode &&
                        enemy.NextNodeIndex == stopAtMoveNodeIndex;
                    CompleteMoveNode(enemy);
                    if (stopped)
                    {
                        enemy.State = EnemyMovementState.Moving;
                        return true;
                    }

                    continue;
                }

                if (remainingDistance <= 0.0)
                {
                    return false;
                }

                AddSegmentProgress(enemy, remainingDistance);
                remainingDistance = 0.0;
                if (!HasReachedSegmentEnd(enemy, segmentLength))
                {
                    return false;
                }

                remainingDistance =
                    (enemy.SegmentProgress - segmentLength) + enemy.MovementCompensation;
                bool completedStopNode = hasStopMoveNode &&
                    enemy.NextNodeIndex == stopAtMoveNodeIndex;
                CompleteMoveNode(enemy);
                if (completedStopNode)
                {
                    enemy.State = EnemyMovementState.Moving;
                    return true;
                }
            }

            return false;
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

        private static void ConfigureWaitTickCount(
            EnemyRuntimeState enemy, double tickDuration, int authoredWaitTicks)
        {
            enemy.WaitTickDuration = tickDuration;
            enemy.WaitTickCount = 0;
            enemy.WaitRequiredTickCount = 0;
            enemy.WaitUsesTickCount = false;

            if (authoredWaitTicks > 0 && tickDuration == 1.0 / PathNode.AuthoredTickRate)
            {
                enemy.WaitRequiredTickCount = authoredWaitTicks;
                enemy.WaitUsesTickCount = true;
                return;
            }

            double ratio = enemy.WaitDuration / tickDuration;
            double rounded = Math.Round(ratio);
            enemy.WaitTickDuration = tickDuration;
            enemy.WaitTickCount = 0;
            enemy.WaitRequiredTickCount = 0;
            enemy.WaitUsesTickCount = !double.IsNaN(ratio) &&
                !double.IsInfinity(ratio) &&
                rounded >= 2.0 &&
                rounded < LongExclusiveUpperBound &&
                ratio == rounded &&
                rounded * tickDuration == enemy.WaitDuration;
            if (enemy.WaitUsesTickCount)
            {
                enemy.WaitRequiredTickCount = (long)rounded;
            }
        }

        private static bool HasCompletedWait(EnemyRuntimeState enemy)
        {
            if (enemy.WaitElapsed > enemy.WaitDuration)
            {
                return enemy.WaitCompensation >= 0.0 ||
                    enemy.WaitElapsed - enemy.WaitDuration >= -enemy.WaitCompensation;
            }

            if (enemy.WaitElapsed < enemy.WaitDuration)
            {
                return enemy.WaitCompensation >= enemy.WaitDuration - enemy.WaitElapsed;
            }

            return enemy.WaitCompensation >= 0.0;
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
