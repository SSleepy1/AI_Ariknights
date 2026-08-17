using System;
using System.Reflection;
using Bastion.Core.Math;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Pathing;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Gameplay
{
    public sealed class EnemyMovementTests
    {
        [Test]
        public void RuntimeState_StartsAtFirstMoveNode()
        {
            BattlePath path = CreateStraightPath();

            var enemy = new EnemyRuntimeState(path, 3f);

            Assert.That(enemy.Position, Is.EqualTo(new Float2(0f, 0f)));
            Assert.That(enemy.NextNodeIndex, Is.EqualTo(1));
            Assert.That(enemy.MoveSpeed, Is.EqualTo(3f));
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
            Assert.That(enemy.WaitRemaining, Is.Zero);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void RuntimeState_RejectsInvalidMoveSpeed(float speed)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new EnemyRuntimeState(CreateStraightPath(), speed));
        }

        [Test]
        public void RuntimeState_RejectsNullPath()
        {
            Assert.Throws<ArgumentNullException>(() => new EnemyRuntimeState(null, 1f));
        }

        [Test]
        public void RuntimeState_RejectsPathEndingWithStop()
        {
            var path = new BattlePath("stopped", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(1f, 0f)),
                PathNode.Stop(new Float2(1f, 0f), 1f)
            });

            Assert.Throws<ArgumentException>(() => new EnemyRuntimeState(path, 1f));
        }

        [Test]
        public void Advance_MovesAtConfiguredSpeed()
        {
            var enemy = new EnemyRuntimeState(CreateStraightPath(), 3f);
            var system = new EnemyMovementSystem();

            for (int i = 0; i < 10; i++)
            {
                system.Advance(enemy, 1.0 / 30.0);
            }

            Assert.That(enemy.Position.X, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(enemy.Position.Y, Is.Zero.Within(0.0001f));
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
        }

        [Test]
        public void Advance_WithExplicitDomainSpeed_UsesThatSpeedNotConfiguredSpeed()
        {
            var enemy = new EnemyRuntimeState(CreateStraightPath(), 1f);
            var system = new EnemyMovementSystem();

            for (int i = 0; i < 10; i++)
            {
                system.Advance(enemy, 1.0 / 30.0, 3f);
            }

            Assert.That(enemy.Position.X, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(enemy.Position.Y, Is.Zero.Within(0.0001f));
        }

        [Test]
        public void AdvanceUntilMoveNode_WithExplicitDomainSpeed_StopsAtRequestedNode()
        {
            var path = new BattlePath("blocking-node-speed", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(0.25f, 0f)),
                PathNode.Move(new Float2(1f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 1f);
            var system = new EnemyMovementSystem();

            bool stopped = system.AdvanceUntilMoveNode(enemy, 1.0 / 6.0, 1, 3f);

            Assert.That(stopped, Is.True);
            Assert.That(enemy.Position, Is.EqualTo(new Float2(0.25f, 0f)));
            Assert.That(enemy.NextNodeIndex, Is.EqualTo(2));
        }

        [Test]
        public void Advance_CarriesDistanceAcrossShortMoveNodes()
        {
            var path = new BattlePath("short", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(0.0625f, 0f)),
                PathNode.Move(new Float2(0.125f, 0f)),
                PathNode.Move(new Float2(1f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 3.75f);
            var system = new EnemyMovementSystem();

            system.Advance(enemy, 1.0 / 30.0);

            Assert.That(enemy.Position.X, Is.EqualTo(0.125f));
            Assert.That(enemy.NextNodeIndex, Is.EqualTo(3));
        }

        [Test]
        public void AdvanceUntilMoveNode_StopsWhenRequestedMoveNodeCompletes()
        {
            var path = new BattlePath("blocking-node", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(0.25f, 0f)),
                PathNode.Move(new Float2(1f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 3f);
            var system = new EnemyMovementSystem();

            bool stopped = system.AdvanceUntilMoveNode(enemy, 1.0 / 6.0, 1);

            Assert.That(stopped, Is.True);
            Assert.That(enemy.Position, Is.EqualTo(new Float2(0.25f, 0f)));
            Assert.That(enemy.NextNodeIndex, Is.EqualTo(2));
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
        }

        [Test]
        public void AdvanceUntilMoveNode_DoesNotReturnToRequestedNodeAfterPassingIt()
        {
            var path = new BattlePath("passed-blocking-node", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(0.25f, 0f)),
                PathNode.Move(new Float2(1f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 1f);
            var system = new EnemyMovementSystem();
            Assert.That(system.AdvanceUntilMoveNode(enemy, 0.25, 1), Is.True);
            Float2 positionAfterPassingNode = enemy.Position;

            bool stopped = system.AdvanceUntilMoveNode(enemy, 0.25, 1);

            Assert.That(stopped, Is.False);
            Assert.That(enemy.Position.X, Is.GreaterThan(positionAfterPassingNode.X));
            Assert.That(enemy.NextNodeIndex, Is.EqualTo(2));
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
        }

        [Test]
        public void Advance_WaitsAtStopThenContinuesOnFollowingTick()
        {
            var path = new BattlePath("stop", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(0.125f, 0f)),
                PathNode.Stop(new Float2(0.125f, 0f), 0.125f),
                PathNode.Move(new Float2(1f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 3.75f);
            var system = new EnemyMovementSystem();

            system.Advance(enemy, 1.0 / 30.0);
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Waiting));
            Assert.That(enemy.Position.X, Is.EqualTo(0.125f));

            system.Advance(enemy, 0.0625);
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Waiting));
            Assert.That(enemy.Position.X, Is.EqualTo(0.125f));

            system.Advance(enemy, 0.0625);
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
            Assert.That(enemy.Position.X, Is.EqualTo(0.125f));

            system.Advance(enemy, 1.0 / 30.0);
            Assert.That(enemy.Position.X, Is.GreaterThan(0.125f));
        }

        [Test]
        public void Advance_ResumesOneSecondStopAfterThirtyTicksAtThirtyHertz()
        {
            var path = new BattlePath("one-second-stop", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Stop(new Float2(0f, 0f), 1f),
                PathNode.Move(new Float2(1f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 1f);
            var system = new EnemyMovementSystem();
            const double tickDuration = 1.0 / 30.0;

            system.Advance(enemy, tickDuration);
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Waiting));

            for (int i = 0; i < 30; i++)
            {
                system.Advance(enemy, tickDuration);
            }

            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
            Assert.That(enemy.Position, Is.EqualTo(new Float2(0f, 0f)));

            system.Advance(enemy, tickDuration);
            Assert.That(enemy.Position.X, Is.GreaterThan(0f));
        }

        [Test]
        public void Advance_DoesNotResumeWhenWaitExceedsTickByOneMicrosecond()
        {
            const double tickDuration = 1.0 / 30.0;
            var path = new BattlePath("unfinished-stop", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Stop(new Float2(0f, 0f), (float)(tickDuration + 1e-6)),
                PathNode.Move(new Float2(1f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 1f);
            var system = new EnemyMovementSystem();

            system.Advance(enemy, tickDuration);
            system.Advance(enemy, tickDuration);

            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Waiting));
            Assert.That(enemy.WaitRemaining, Is.GreaterThan(0.0));
            Assert.That(enemy.Position, Is.EqualTo(new Float2(0f, 0f)));
        }

        [Test]
        public void Advance_ResumesHundredSecondStopAfterThreeThousandTicksAtThirtyHertz()
        {
            var path = new BattlePath("hundred-second-stop", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Stop(new Float2(0f, 0f), 100f),
                PathNode.Move(new Float2(1f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 1f);
            var system = new EnemyMovementSystem();
            const double tickDuration = 1.0 / 30.0;

            system.Advance(enemy, tickDuration);
            for (int i = 0; i < 3000; i++)
            {
                system.Advance(enemy, tickDuration);
            }

            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
            Assert.That(enemy.Position, Is.EqualTo(new Float2(0f, 0f)));

            system.Advance(enemy, tickDuration);
            Assert.That(enemy.Position.X, Is.GreaterThan(0f));
        }

        [Test]
        public void Advance_DoesNotResumeHundredSecondStopAtNextFloatDuration()
        {
            const float duration = 100.00000762939453125f;
            var path = new BattlePath("next-float-hundred-second-stop", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Stop(new Float2(0f, 0f), duration),
                PathNode.Move(new Float2(1f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 1f);
            var system = new EnemyMovementSystem();
            const double tickDuration = 1.0 / 30.0;

            system.Advance(enemy, tickDuration);
            for (int i = 0; i < 3000; i++)
            {
                system.Advance(enemy, tickDuration);
            }

            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Waiting));
            Assert.That(enemy.WaitRemaining, Is.GreaterThan(0.0));
            Assert.That(enemy.Position, Is.EqualTo(new Float2(0f, 0f)));
        }

        [Test]
        public void Advance_DoesNotCompleteUnitStopAtPreviousDouble()
        {
            AssertWaitsAtPreviousDouble(1f);
        }

        [Test]
        public void Advance_DoesNotCompleteMinimumFloatStopAtPreviousDouble()
        {
            AssertWaitsAtPreviousDouble(float.Epsilon);
        }

        [Test]
        public void Advance_DoesNotCompleteMaximumFloatStopAtPreviousDouble()
        {
            AssertWaitsAtPreviousDouble(float.MaxValue);
        }

        [Test]
        public void Advance_DoesNotUseTickCountWhenRequiredCountIsTwoToTheSixtyThird()
        {
            const double longExclusiveUpperBound = 9223372036854775808d;
            double tickDuration = (double)float.MaxValue / longExclusiveUpperBound;
            var path = new BattlePath("long-count-boundary-stop", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Stop(new Float2(0f, 0f), float.MaxValue),
                PathNode.Move(new Float2(1f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 1f);
            var system = new EnemyMovementSystem();

            system.Advance(enemy, tickDuration);
            system.Advance(enemy, tickDuration);

            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Waiting));
            Assert.That(enemy.WaitRemaining, Is.GreaterThan(0.0));
            Assert.That(enemy.Position, Is.EqualTo(new Float2(0f, 0f)));
        }

        [Test]
        public void Advance_DoesNotUseTickCountWhenIntegerRatioDoesNotReconstructDuration()
        {
            double tickDuration = BitConverter.Int64BitsToDouble(
                BitConverter.DoubleToInt64Bits(0.1) - 1);
            var path = new BattlePath("inexact-product-stop", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Stop(new Float2(0f, 0f), 1f),
                PathNode.Move(new Float2(1f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 1f);
            var system = new EnemyMovementSystem();

            system.Advance(enemy, tickDuration);
            for (int i = 0; i < 10; i++)
            {
                system.Advance(enemy, tickDuration);
            }

            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Waiting));
            Assert.That(enemy.WaitRemaining, Is.GreaterThan(0.0));

            system.Advance(enemy, enemy.WaitRemaining);
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
            Assert.That(enemy.Position, Is.EqualTo(new Float2(0f, 0f)));
        }

        [Test]
        public void Advance_ReachesFinalMoveNode()
        {
            var enemy = new EnemyRuntimeState(CreateStraightPath(), 3f);
            var system = new EnemyMovementSystem();

            system.Advance(enemy, 1.0);

            Assert.That(enemy.Position, Is.EqualTo(new Float2(3f, 0f)));
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Reached));
        }

        [TestCase(-0.01)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void Advance_RejectsInvalidTickDuration(double tickDuration)
        {
            var enemy = new EnemyRuntimeState(CreateStraightPath(), 3f);
            var system = new EnemyMovementSystem();

            Assert.Throws<ArgumentOutOfRangeException>(() => system.Advance(enemy, tickDuration));
        }

        [Test]
        public void Advance_RejectsNullEnemy()
        {
            var system = new EnemyMovementSystem();

            Assert.Throws<ArgumentNullException>(() => system.Advance(null, 1.0 / 30.0));
        }

        [Test]
        public void Advance_RejectsMovementBudgetThatUnderflowsToZero()
        {
            var enemy = new EnemyRuntimeState(CreateUnitPath(), float.Epsilon);
            var system = new EnemyMovementSystem();

            Exception exception = CaptureException(() => system.Advance(enemy, double.Epsilon));

            AssertUnrepresentableBudgetRejectedWithoutStateChange(enemy, exception);
        }

        [Test]
        public void Advance_RejectsMovementBudgetThatOverflowsToInfinity()
        {
            var enemy = new EnemyRuntimeState(CreateUnitPath(), 2f);
            var system = new EnemyMovementSystem();

            Exception exception = CaptureException(() => system.Advance(enemy, double.MaxValue));

            AssertUnrepresentableBudgetRejectedWithoutStateChange(enemy, exception);
        }

        [Test]
        public void Advance_PreservesSubMicroMovementBudget()
        {
            var path = new BattlePath("tiny-budget", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(1f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 1f);
            var system = new EnemyMovementSystem();

            system.Advance(enemy, 1e-6);

            Assert.That(enemy.Position.X, Is.GreaterThan(0f));
            Assert.That(enemy.Position.X, Is.EqualTo(1e-6f).Within(1e-12f));
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
        }

        [Test]
        public void Advance_DoesNotCrossSubMicroNodeWithoutEnoughBudget()
        {
            var path = new BattlePath("tiny-node", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(5e-7f, 0f)),
                PathNode.Move(new Float2(1f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 1f);
            var system = new EnemyMovementSystem();

            system.Advance(enemy, 2.5e-7);

            Assert.That(enemy.Position.X, Is.EqualTo(2.5e-7f).Within(1e-12f));
            Assert.That(enemy.NextNodeIndex, Is.EqualTo(1));
        }

        [Test]
        public void Advance_PreservesSubMicroWaitRemaining()
        {
            var path = new BattlePath("tiny-wait", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(0.125f, 0f)),
                PathNode.Stop(new Float2(0.125f, 0f), 1e-6f),
                PathNode.Move(new Float2(1f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 1f);
            var system = new EnemyMovementSystem();

            system.Advance(enemy, 0.125);
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Waiting));

            system.Advance(enemy, 1e-7);

            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Waiting));
            Assert.That(enemy.WaitRemaining, Is.GreaterThan(0.0));
        }

        [Test]
        public void Advance_DoesNotSnapWhenBudgetIsShortBySubMicroDistance()
        {
            var path = new BattlePath("small-shortfall", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(0.1f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 1f);
            var system = new EnemyMovementSystem();

            system.Advance(enemy, 0.0999995);

            Assert.That(enemy.Position.X, Is.EqualTo(0.0999995f).Within(1e-8f));
            Assert.That(enemy.NextNodeIndex, Is.EqualTo(1));
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
        }

        [Test]
        public void Advance_AccumulatesSubUlpMovementAtLargeCoordinates()
        {
            var path = new BattlePath("large-coordinate", new[]
            {
                PathNode.Move(new Float2(100000000f, 0f)),
                PathNode.Move(new Float2(100000016f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 1f);
            var system = new EnemyMovementSystem();

            for (int i = 0; i < 10; i++)
            {
                system.Advance(enemy, 1.0);
            }

            Assert.That(enemy.Position.X, Is.GreaterThan(100000000f));
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
        }

        [Test]
        public void Advance_PreservesMovementBelowDoubleCoordinateUlpInSegmentProgress()
        {
            var path = new BattlePath("below-double-ulp", new[]
            {
                PathNode.Move(new Float2(1f, 0f)),
                PathNode.Move(new Float2(2f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 1f);
            var system = new EnemyMovementSystem();

            system.Advance(enemy, 1e-20);

            Assert.That(GetInternalDouble(enemy, "SegmentProgress"), Is.GreaterThan(0.0));
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
            Assert.That(enemy.NextNodeIndex, Is.EqualTo(1));
        }

        [Test]
        public void Advance_AccumulatesRepeatedMovementBelowDoubleCoordinateUlp()
        {
            var path = new BattlePath("repeated-below-double-ulp", new[]
            {
                PathNode.Move(new Float2(1f, 0f)),
                PathNode.Move(new Float2(2f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 1f);
            var system = new EnemyMovementSystem();

            system.Advance(enemy, 1e-20);
            double firstProgress = GetInternalDouble(enemy, "SegmentProgress");
            system.Advance(enemy, 1e-20);

            Assert.That(GetInternalDouble(enemy, "SegmentProgress"), Is.GreaterThan(firstProgress));
        }

        [Test]
        public void Advance_TracksBudgetWithoutCrossingLargeCoordinateSegment()
        {
            float start = 9007199254740992f;
            float end = float.PositiveInfinity;
            end = BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(start) + 1);
            var path = new BattlePath("double-ulp-coordinate", new[]
            {
                PathNode.Move(new Float2(start, 0f)),
                PathNode.Move(new Float2(end, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 1f);
            var system = new EnemyMovementSystem();

            system.Advance(enemy, 1.0);

            Assert.That(GetInternalDouble(enemy, "SegmentProgress"), Is.EqualTo(1.0));
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
            Assert.That(enemy.NextNodeIndex, Is.EqualTo(1));
        }

        [Test]
        public void Advance_DoesNotSnapAcrossLargeSegmentShortfall()
        {
            var path = new BattlePath("large-shortfall", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(100f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 1f);
            var system = new EnemyMovementSystem();

            system.Advance(enemy, 99.999999);

            Assert.That(enemy.NextNodeIndex, Is.EqualTo(1));
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
        }

        [Test]
        public void Advance_SkipsZeroLengthMoveAndUsesBudgetOnFollowingSegment()
        {
            var path = new BattlePath("zero-length-move", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(1f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 0.5f);
            var system = new EnemyMovementSystem();

            system.Advance(enemy, 1.0);

            Assert.That(enemy.Position.X, Is.EqualTo(0.5f));
            Assert.That(enemy.NextNodeIndex, Is.EqualTo(2));
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
        }

        [Test]
        public void Advance_ProcessesConsecutiveStopsOnSeparateTicks()
        {
            var path = new BattlePath("consecutive-stops", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(0.125f, 0f)),
                PathNode.Stop(new Float2(0.125f, 0f), 0.25f),
                PathNode.Stop(new Float2(0.125f, 0f), 0.5f),
                PathNode.Move(new Float2(1f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 1f);
            var system = new EnemyMovementSystem();

            system.Advance(enemy, 0.125);
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Waiting));
            Assert.That(enemy.WaitRemaining, Is.EqualTo(0.25));

            system.Advance(enemy, 0.25);
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));

            system.Advance(enemy, 0.1);
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Waiting));
            Assert.That(enemy.WaitRemaining, Is.EqualTo(0.5));
            Assert.That(enemy.NextNodeIndex, Is.EqualTo(4));
        }

        [Test]
        public void Advance_ZeroDurationStopResumesWithoutMovingUntilFollowingTick()
        {
            var path = new BattlePath("zero-duration-stop", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(0.125f, 0f)),
                PathNode.Stop(new Float2(0.125f, 0f), 0f),
                PathNode.Move(new Float2(1f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 1f);
            var system = new EnemyMovementSystem();

            system.Advance(enemy, 0.125);
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Waiting));

            system.Advance(enemy, 0.1);
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
            Assert.That(enemy.Position.X, Is.EqualTo(0.125f));

            system.Advance(enemy, 0.1);
            Assert.That(enemy.Position.X, Is.GreaterThan(0.125f));
        }

        [Test]
    public void Advance_AuthoredOneTickWait_ResumesAfterExactlyOneTick()
    {
        var path = new BattlePath("authored-one", new[]
        {
            PathNode.Move(new Float2(0f, 0f)),
            PathNode.Stop(new Float2(0f, 0f), 1),
            PathNode.Move(new Float2(1f, 0f))
        });
        var enemy = new EnemyRuntimeState(path, 1f);
        var system = new EnemyMovementSystem();
        const double tickDuration = 1.0 / 30.0;

        system.Advance(enemy, tickDuration);
        Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Waiting));

        system.Advance(enemy, tickDuration);
        Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
        Assert.That(enemy.Position, Is.EqualTo(new Float2(0f, 0f)));

        system.Advance(enemy, tickDuration);
        Assert.That(enemy.Position.X, Is.GreaterThan(0f));
    }

    [Test]
    public void Advance_AuthoredThirtyTickWait_MatchesExistingOneSecondStop()
    {
        var path = new BattlePath("authored-thirty", new[]
        {
            PathNode.Move(new Float2(0f, 0f)),
            PathNode.Stop(new Float2(0f, 0f), 30),
            PathNode.Move(new Float2(1f, 0f))
        });
        var enemy = new EnemyRuntimeState(path, 1f);
        var system = new EnemyMovementSystem();
        const double tickDuration = 1.0 / 30.0;

        system.Advance(enemy, tickDuration);
        Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Waiting));

        for (int i = 0; i < 30; i++)
        {
            system.Advance(enemy, tickDuration);
        }

        Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
        Assert.That(enemy.Position, Is.EqualTo(new Float2(0f, 0f)));

        system.Advance(enemy, tickDuration);
        Assert.That(enemy.Position.X, Is.GreaterThan(0f));
    }

    [Test]
    public void Advance_Authored359TickWait_CompletesOnTheExactBoundary()
    {
        var path = new BattlePath("authored-359", new[]
        {
            PathNode.Move(new Float2(0f, 0f)),
            PathNode.Stop(new Float2(0f, 0f), 359),
            PathNode.Move(new Float2(1f, 0f))
        });
        var enemy = new EnemyRuntimeState(path, 1f);
        var system = new EnemyMovementSystem();
        const double tickDuration = 1.0 / 30.0;

        system.Advance(enemy, tickDuration);
        for (int i = 0; i < 358; i++)
        {
            system.Advance(enemy, tickDuration);
        }

        Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Waiting));

        system.Advance(enemy, tickDuration);
        Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
        Assert.That(enemy.Position, Is.EqualTo(new Float2(0f, 0f)));
    }

    [Test]
    public void Advance_AuthoredWait_FallsBackToSecondsAtDifferentTickRate()
    {
        var path = new BattlePath("authored-fallback", new[]
        {
            PathNode.Move(new Float2(0f, 0f)),
            PathNode.Stop(new Float2(0f, 0f), 30),
            PathNode.Move(new Float2(1f, 0f))
        });
        var enemy = new EnemyRuntimeState(path, 1f);
        var system = new EnemyMovementSystem();
        const double tickDuration = 1.0 / 60.0;

        system.Advance(enemy, tickDuration);
        Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Waiting));

        for (int i = 0; i < 30; i++)
        {
            system.Advance(enemy, tickDuration);
        }

        Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Waiting));

        for (int i = 0; i < 30; i++)
        {
            system.Advance(enemy, tickDuration);
        }

        Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
    }

    private static BattlePath CreateStraightPath()
        {
            return new BattlePath("straight", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(3f, 0f))
            });
        }

        private static BattlePath CreateUnitPath()
        {
            return new BattlePath("unit", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(1f, 0f))
            });
        }

        private static void AssertWaitsAtPreviousDouble(float duration)
        {
            var path = new BattlePath("previous-double-stop", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Stop(new Float2(0f, 0f), duration),
                PathNode.Move(new Float2(1f, 0f))
            });
            var enemy = new EnemyRuntimeState(path, 1f);
            var system = new EnemyMovementSystem();
            double preciseDuration = duration;
            double previousDouble = BitConverter.Int64BitsToDouble(
                BitConverter.DoubleToInt64Bits(preciseDuration) - 1);

            system.Advance(enemy, 1.0 / 30.0);
            system.Advance(enemy, previousDouble);

            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Waiting));
            Assert.That(enemy.WaitRemaining, Is.GreaterThan(0.0));

            system.Advance(enemy, enemy.WaitRemaining);
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
            Assert.That(enemy.Position, Is.EqualTo(new Float2(0f, 0f)));
        }

        private static double GetInternalDouble(EnemyRuntimeState enemy, string propertyName)
        {
            PropertyInfo property = typeof(EnemyRuntimeState).GetProperty(
                propertyName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(property, Is.Not.Null, $"Expected internal property {propertyName}.");
            return (double)property.GetValue(enemy);
        }

        private static Exception CaptureException(TestDelegate action)
        {
            try
            {
                action();
                return null;
            }
            catch (Exception exception)
            {
                return exception;
            }
        }

        private static void AssertUnrepresentableBudgetRejectedWithoutStateChange(
            EnemyRuntimeState enemy,
            Exception exception)
        {
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
            Assert.That(enemy.NextNodeIndex, Is.EqualTo(1));
            Assert.That(GetInternalDouble(enemy, "SegmentProgress"), Is.Zero);
            Assert.That(GetInternalDouble(enemy, "MovementCompensation"), Is.Zero);
            Assert.That(exception, Is.TypeOf<ArgumentOutOfRangeException>());
            Assert.That((exception as ArgumentOutOfRangeException)?.ParamName, Is.EqualTo("tickDuration"));
            Assert.That(exception?.Message, Does.Contain("Movement budget must be finite and positive."));
        }
    }
}
