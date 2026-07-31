using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Pathing;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Battle
{
    public sealed class BattleSessionTests
    {
        [Test]
        public void BattleGrid_ConvertsBetweenCellsAndWorldPositions()
        {
            var deploymentCell = new GridCoord(3, 2);

            Assert.That(BattleGrid.GetWorldCenter(deploymentCell), Is.EqualTo(new Float2(-0.75f, -0.75f)));
            Assert.That(BattleGrid.GetCell(new Float2(-0.75f, -0.75f)), Is.EqualTo(deploymentCell));
            Assert.That(BattleGrid.GetCell(new Float2(0f, 0f)), Is.EqualTo(new GridCoord(4, 3)));
        }

        [Test]
        public void TryQueueDeploy_AppliesOneValidPendingDeploymentOnNextTick()
        {
            BattleSession session = CreateSession();

            Assert.That(session.TryQueueDeploy(new GridCoord(8, 2), GridDirection.West), Is.False);
            Assert.That(session.TryQueueDeploy(new GridCoord(2, 2), GridDirection.West), Is.False);
            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.West), Is.True);
            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.North), Is.False);

            session.Tick();

            Assert.That(session.State.Pathfinder.IsDeployed, Is.True);
            Assert.That(session.State.Pathfinder.Cell, Is.EqualTo(new GridCoord(3, 2)));
            Assert.That(session.State.Pathfinder.Facing, Is.EqualTo(GridDirection.West));
            Assert.That(session.State.CurrentTick, Is.EqualTo(1));
        }

        private static BattleSession CreateSession()
        {
            var path = new BattlePath("main", new[]
            {
                PathNode.Move(new Float2(-5.25f, 2.25f)),
                PathNode.Move(new Float2(-3.75f, 2.25f)),
                PathNode.Move(new Float2(-2.25f, 0.75f)),
                PathNode.Move(new Float2(-0.75f, -0.75f)),
                PathNode.Move(new Float2(0.75f, -2.25f))
            });

            return new BattleSession(BattleRules.CreatePrototype(path));
        }
    }
}
