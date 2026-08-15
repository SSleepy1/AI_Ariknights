using Bastion.Core.Grid;
using Bastion.Gameplay.Battle;
using Bastion.Tests.EditMode.Levels;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Battle
{
    public sealed class MultiCellDeploymentTests
    {
        [Test]
        public void TryQueueDeploy_AcceptsAllFortyTwoLegalCellsAndRejectsSixIllegalCells()
        {
            BattleRules rules = BattleRules.CreatePrototype(LevelTestMaps.CanonicalPrototype());
            int legalCount = 0;
            var grid = rules.Map.Grid;
            for (int z = 0; z < grid.Height; z++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    var cell = new GridCoord(x, z);
                    bool legal = rules.Map.IsPathfinderLegal(cell);
                    if (legal) legalCount++;
                    BattleSession session = BattleSession.CreateWithoutAutomaticWavesForTests(rules);
                    bool accepted = session.TryQueueDeploy(cell, GridDirection.North);
                    Assert.That(accepted, Is.EqualTo(legal), cell.ToString());
                    if (accepted)
                    {
                        session.Tick();
                        Assert.That(session.State.Pathfinder.Cell, Is.EqualTo(cell));
                    }
                    else
                    {
                        Assert.That(session.State.CommandPoints, Is.EqualTo(rules.InitialCommandPoints));
                        Assert.That(session.State.Pathfinder.DeploymentCount, Is.Zero);
                    }
                }
            }

            Assert.That(legalCount, Is.EqualTo(42));
        }

        [TestCase(1, 2)]
        [TestCase(3, 3)]
        [TestCase(6, 3)]
        public void Tick_BlocksAtSelectedRouteCellsExactMappedNode(int x, int z)
        {
            BattleSession session = CreateSession();
            var cell = new GridCoord(x, z);
            Assert.That(session.TryQueueDeploy(cell, GridDirection.North), Is.True);
            session.Tick();
            BattleEnemy enemy = session.SpawnEnemyForTests();
            Assert.That(session.Rules.Map.TryGetBlockingMoveNodeIndex(cell, out int nodeIndex), Is.True);
            session.SetProgressForTests(enemy.Sequence, nodeIndex, 0d);

            session.Tick();

            Assert.That(enemy.IsBlocked, Is.True);
            Assert.That(enemy.Position, Is.EqualTo(session.Rules.Map.Grid.GetWorldCenter(cell)));
        }

        [Test]
        public void Tick_DoesNotRecaptureEnemyPastSelectedRouteCell()
        {
            BattleSession session = CreateSession();
            var cell = new GridCoord(3, 3);
            Assert.That(session.TryQueueDeploy(cell, GridDirection.North), Is.True);
            session.Tick();
            BattleEnemy enemy = session.SpawnEnemyForTests();
            Assert.That(session.Rules.Map.TryGetBlockingMoveNodeIndex(cell, out int nodeIndex), Is.True);
            session.SetProgressForTests(enemy.Sequence, nodeIndex, 0.2d);
            var before = enemy.Position;

            session.Tick();

            Assert.That(enemy.IsBlocked, Is.False);
            Assert.That(enemy.Position, Is.Not.EqualTo(before));
        }

        [Test]
        public void Tick_OffRouteDeploymentAttacksCoveredEnemyWithoutBlocking()
        {
            BattleSession session = CreateSession();
            Assert.That(session.TryQueueDeploy(new GridCoord(1, 1), GridDirection.North), Is.True);
            session.Tick();
            BattleEnemy enemy = session.SpawnEnemyForTests();
            session.SetProgressForTests(enemy.Sequence, 1, 0d);

            session.Tick();

            Assert.That(enemy.IsBlocked, Is.False);
            Assert.That(enemy.HP, Is.EqualTo(session.Rules.EnemyHitPoints - session.Rules.AttackDamage));
        }

        [Test]
        public void Tick_OffRouteDeploymentDoesNotAttackOutsideRotatedRange()
        {
            BattleSession session = CreateSession();
            Assert.That(session.TryQueueDeploy(new GridCoord(0, 0), GridDirection.North), Is.True);
            session.Tick();
            BattleEnemy enemy = session.SpawnEnemyForTests();
            session.SetProgressForTests(enemy.Sequence, 1, 0d);

            session.Tick();

            Assert.That(enemy.IsBlocked, Is.False);
            Assert.That(enemy.HP, Is.EqualTo(session.Rules.EnemyHitPoints));
        }

        [Test]
        public void Redeploy_UsesNewSelectedCellAfterCooldownWithEscalatedCostAndFullHp()
        {
            BattleSession session = CreateSession();
            Assert.That(session.TryQueueDeploy(new GridCoord(1, 2), GridDirection.West), Is.True);
            session.Tick();
            Assert.That(session.State.Pathfinder.Cell, Is.EqualTo(new GridCoord(1, 2)));
            Assert.That(session.TryQueueRetreat(), Is.True);
            session.Tick();

            int guard = session.Rules.RedeployCooldownTicks;
            while (session.State.Pathfinder.RemainingRedeployTicks > 0 && guard-- > 0)
                session.Tick();
            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero);

            Assert.That(session.TryQueueDeploy(new GridCoord(6, 3), GridDirection.North), Is.True);
            session.Tick();

            Assert.That(session.State.Pathfinder.Cell, Is.EqualTo(new GridCoord(6, 3)));
            Assert.That(session.State.Pathfinder.HitPoints,
                Is.EqualTo(session.State.Pathfinder.MaxHitPoints));
            Assert.That(session.State.Pathfinder.DeploymentCount, Is.EqualTo(2));
            Assert.That(session.State.Pathfinder.NextDeploymentCost, Is.EqualTo(16));
        }

        [Test]
        public void Tick_BlocksAtLargeMapFarRouteCellExactMappedNode()
        {
            BattleSession session = BattleSession.CreateWithoutAutomaticWavesForTests(
                BattleRules.CreatePrototype(LevelTestMaps.Large16x12()));
            var cell = new GridCoord(8, 5);
            Assert.That(session.TryQueueDeploy(cell, GridDirection.North), Is.True);
            session.Tick();
            BattleEnemy enemy = session.SpawnEnemyForTests();
            Assert.That(session.Rules.Map.TryGetBlockingMoveNodeIndex(cell, out int nodeIndex), Is.True);
            session.SetProgressForTests(enemy.Sequence, nodeIndex, 0d);

            session.Tick();

            Assert.That(enemy.IsBlocked, Is.True);
            Assert.That(enemy.Position, Is.EqualTo(session.Rules.Map.Grid.GetWorldCenter(cell)));
        }

        private static BattleSession CreateSession() =>
            BattleSession.CreateWithoutAutomaticWavesForTests(
                BattleRules.CreatePrototype(LevelTestMaps.CanonicalPrototype()));
    }
}