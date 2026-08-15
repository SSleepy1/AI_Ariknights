using System;
using Bastion.Core.Math;
using Bastion.Gameplay.Pathing;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Gameplay
{
    public sealed class BattlePathTests
    {
        [Test]
        public void Constructor_CreatesAuthoredPathAndCalculatesTotalDistance()
        {
            var nodes = new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(3f, 0f)),
                PathNode.Stop(new Float2(3f, 0f), 2f),
                PathNode.Move(new Float2(3f, 4f))
            };

            var path = new BattlePath("main", nodes);

            Assert.That(path.Id, Is.EqualTo("main"));
            Assert.That(path.NodeCount, Is.EqualTo(4));
            Assert.That(path.TotalDistance, Is.EqualTo(7f).Within(0.0001f));
            Assert.That(path[2].Kind, Is.EqualTo(PathNodeKind.Stop));
            Assert.That(path[2].Duration, Is.EqualTo(2f));

            nodes[1] = PathNode.Move(new Float2(99f, 99f));
            Assert.That(path[1].Position, Is.EqualTo(new Float2(3f, 0f)));
        }

        [Test]
        public void GetRemainingDistance_IncludesCurrentSegmentAndFollowingSegments()
        {
            var path = new BattlePath("main", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(3f, 0f)),
                PathNode.Stop(new Float2(3f, 0f), 2f),
                PathNode.Move(new Float2(3f, 4f))
            });

            Assert.That(path.GetRemainingDistance(1, new Float2(1f, 0f)), Is.EqualTo(6f).Within(0.0001f));
        }

        [Test]
        public void Constructor_RejectsWhitespaceId()
        {
            Assert.Throws<ArgumentException>(() => new BattlePath(" ", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(1f, 0f))
            }));
        }

        [Test]
        public void Constructor_RejectsFewerThanTwoMoveNodes()
        {
            Assert.Throws<ArgumentException>(() => new BattlePath("main", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Stop(new Float2(0f, 0f), 1f)
            }));
        }

        [Test]
        public void Stop_RejectsInvalidDuration()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PathNode.Stop(new Float2(0f, 0f), -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => PathNode.Stop(new Float2(0f, 0f), float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => PathNode.Stop(new Float2(0f, 0f), float.PositiveInfinity));
        }

        [Test]
        public void Constructor_RejectsPathStartingWithStop()
        {
            Assert.Throws<ArgumentException>(() => new BattlePath("main", new[]
            {
                PathNode.Stop(new Float2(0f, 0f), 1f),
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(1f, 0f))
            }));
        }

        [Test]
        public void Constructor_RejectsStopAtDifferentPosition()
        {
            Assert.Throws<ArgumentException>(() => new BattlePath("main", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Stop(new Float2(1f, 0f), 1f),
                PathNode.Move(new Float2(2f, 0f))
            }));
        }

        [Test]
        public void Constructor_AllowsConsecutiveStopsAtSamePosition()
        {
            var path = new BattlePath("main", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Stop(new Float2(0f, 0f), 1f),
                PathNode.Stop(new Float2(0f, 0f), 2f),
                PathNode.Move(new Float2(1f, 0f))
            });

            Assert.That(path.TotalDistance, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void PathNode_RejectsNonFinitePosition()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PathNode.Move(new Float2(float.NaN, 0f)));
            Assert.Throws<ArgumentOutOfRangeException>(() => PathNode.Stop(new Float2(0f, float.PositiveInfinity), 1f));
        }

        [Test]
        public void GetRemainingDistance_RejectsNonFiniteCurrentPosition()
        {
            var path = new BattlePath("main", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(1f, 0f))
            });

            Assert.Throws<ArgumentOutOfRangeException>(() => path.GetRemainingDistance(1, new Float2(float.NaN, 0f)));
        }

        [Test]
        public void Constructor_RejectsNonFiniteSegmentDistance()
        {
            Assert.Throws<ArgumentException>(() => new BattlePath("main", new[]
            {
                PathNode.Move(new Float2(-float.MaxValue, 0f)),
                PathNode.Move(new Float2(float.MaxValue, 0f))
            }));
        }

        [Test]
        public void GetRemainingDistance_RejectsOutOfRangeNodeIndex()
        {
            var path = new BattlePath("main", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(1f, 0f))
            });

            Assert.Throws<ArgumentOutOfRangeException>(() => path.GetRemainingDistance(-1, new Float2(0f, 0f)));
            Assert.Throws<ArgumentOutOfRangeException>(() => path.GetRemainingDistance(path.NodeCount, new Float2(0f, 0f)));
        }

        [Test]
        public void Stop_WithAuthoredTicks_DerivesSecondsDurationAndKeepsExactTickCount()
        {
            PathNode stop = PathNode.Stop(new Float2(1f, 2f), 30);

            Assert.That(stop.Kind, Is.EqualTo(PathNodeKind.Stop));
            Assert.That(stop.Duration, Is.EqualTo(1f));
            Assert.That(stop.WaitTicks, Is.EqualTo(30));

            PathNode seconds = PathNode.Stop(new Float2(1f, 2f), 1f);
            Assert.That(seconds.WaitTicks, Is.Zero);
        }

        [Test]
        public void Stop_WithAuthoredTicks_RejectsNonPositiveCounts()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PathNode.Stop(new Float2(0f, 0f), 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => PathNode.Stop(new Float2(0f, 0f), -1));
        }
    }
}
