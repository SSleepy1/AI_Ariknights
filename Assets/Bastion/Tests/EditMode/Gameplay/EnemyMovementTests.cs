using System;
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

        private static BattlePath CreateStraightPath()
        {
            return new BattlePath("straight", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(3f, 0f))
            });
        }
    }
}
