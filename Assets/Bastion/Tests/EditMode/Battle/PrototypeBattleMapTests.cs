using System;
using System.Linq;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Pathing;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Battle
{
    public sealed class PrototypeBattleMapTests
    {
        [Test]
        public void Create_ContainsExactFortyEightCellContract()
        {
            BattlePath path = PrototypeBattleMap.CreatePath();
            PrototypeBattleMap map = PrototypeBattleMap.Create(path);

            Assert.That(map.Cells, Has.Count.EqualTo(48));
            Assert.That(map.Cells.Select(cell => cell.Cell).Distinct().Count(), Is.EqualTo(48));
            Assert.That(map.Cells.Count(cell => cell.IsPathfinderLegal), Is.EqualTo(42));
            Assert.That(map.Cells.Count(cell => cell.Kind == PrototypeCellKind.Route), Is.EqualTo(7));
            Assert.That(map.Cells.Count(cell => cell.Kind == PrototypeCellKind.OrdinaryGround), Is.EqualTo(35));
            Assert.That(map.Cells.Count(cell => cell.Kind == PrototypeCellKind.HighGround), Is.EqualTo(4));
            Assert.That(map.GetCell(new GridCoord(0, 2)).Kind, Is.EqualTo(PrototypeCellKind.Entry));
            Assert.That(map.GetCell(new GridCoord(7, 3)).Kind, Is.EqualTo(PrototypeCellKind.Goal));
        }

        [Test]
        public void Create_MapsEveryRouteCellToItsExactMoveNodeCenter()
        {
            BattlePath path = PrototypeBattleMap.CreatePath();
            PrototypeBattleMap map = PrototypeBattleMap.Create(path);
            GridCoord[] routeCells =
            {
                new GridCoord(1, 2), new GridCoord(2, 2), new GridCoord(3, 2),
                new GridCoord(3, 3), new GridCoord(4, 3), new GridCoord(5, 3),
                new GridCoord(6, 3)
            };

            foreach (GridCoord cell in routeCells)
            {
                Assert.That(map.TryGetBlockingMoveNodeIndex(cell, out int nodeIndex), Is.True);
                Assert.That(path[nodeIndex].Kind, Is.EqualTo(PathNodeKind.Move));
                Assert.That(path[nodeIndex].Position, Is.EqualTo(BattleGrid.GetWorldCenter(cell)));
            }
        }

        [Test]
        public void CreatePath_PreservesDistanceTurnStopAndGoal()
        {
            BattlePath path = PrototypeBattleMap.CreatePath();

            Assert.That(path.TotalDistance, Is.EqualTo(13.5f));
            Assert.That(path[3].Position, Is.EqualTo(new Float2(-1.5f, -0.75f)));
            Assert.That(path[4].Kind, Is.EqualTo(PathNodeKind.Stop));
            Assert.That(path[4].Duration, Is.EqualTo(1f));
            Assert.That(path[path.NodeCount - 1].Position, Is.EqualTo(new Float2(6f, 0.75f)));
        }

        [TestCase(-6f, -4.5f, 0, 0, true)]
        [TestCase(5.999f, 4.499f, 7, 5, true)]
        [TestCase(6f, 0f, 0, 0, false)]
        [TestCase(-6.001f, 0f, 0, 0, false)]
        [TestCase(0f, 4.5f, 0, 0, false)]
        [TestCase(0f, -4.501f, 0, 0, false)]
        public void TryGetCell_RejectsOutsideInsteadOfClamping(
            float x, float z, int expectedX, int expectedZ, bool expected)
        {
            bool actual = BattleGrid.TryGetCell(new Float2(x, z), out GridCoord cell);

            Assert.That(actual, Is.EqualTo(expected));
            if (expected)
                Assert.That(cell, Is.EqualTo(new GridCoord(expectedX, expectedZ)));
        }

        [Test]
        public void Constructor_RejectsDuplicateMissingOutOfBoundsUnknownAndWrongMapping()
        {
            BattlePath path = PrototypeBattleMap.CreatePath();
            PrototypeBattleMap valid = PrototypeBattleMap.Create(path);
            PrototypeCellDefinition[] cells = valid.Cells.ToArray();

            Assert.Throws<ArgumentException>(() =>
                new PrototypeBattleMap(path, cells.Take(47).ToArray()));
            Assert.Throws<ArgumentException>(() =>
                new PrototypeBattleMap(path, cells.Take(47).Concat(new[] { cells[0] }).ToArray()));

            PrototypeCellDefinition[] outside = cells.ToArray();
            outside[0] = new PrototypeCellDefinition(
                new GridCoord(8, 0), PrototypeCellKind.OrdinaryGround,
                PrototypeCellDefinition.NoBlockingMoveNode);
            Assert.Throws<ArgumentOutOfRangeException>(() => new PrototypeBattleMap(path, outside));

            PrototypeCellDefinition[] unknown = cells.ToArray();
            unknown[0] = new PrototypeCellDefinition(
                unknown[0].Cell, (PrototypeCellKind)int.MaxValue,
                PrototypeCellDefinition.NoBlockingMoveNode);
            Assert.Throws<ArgumentException>(() => new PrototypeBattleMap(path, unknown));

            PrototypeCellDefinition[] wrongMapping = cells.ToArray();
            int routeIndex = Array.FindIndex(wrongMapping,
                cell => cell.Cell == new GridCoord(1, 2));
            wrongMapping[routeIndex] = new PrototypeCellDefinition(
                wrongMapping[routeIndex].Cell, PrototypeCellKind.Route, 2);
            Assert.Throws<ArgumentException>(() => new PrototypeBattleMap(path, wrongMapping));

            var misalignedPath = new BattlePath("misaligned-prototype", new[]
            {
                PathNode.Move(new Float2(-6f, -0.75f)),
                PathNode.Move(new Float2(-3.5f, -0.75f)),
                PathNode.Move(BattleGrid.GetWorldCenter(new GridCoord(2, 2))),
                PathNode.Move(new Float2(-1.5f, -0.75f)),
                PathNode.Stop(new Float2(-1.5f, -0.75f), 1f),
                PathNode.Move(BattleGrid.GetWorldCenter(new GridCoord(3, 2))),
                PathNode.Move(BattleGrid.GetWorldCenter(new GridCoord(3, 3))),
                PathNode.Move(BattleGrid.GetWorldCenter(new GridCoord(4, 3))),
                PathNode.Move(BattleGrid.GetWorldCenter(new GridCoord(5, 3))),
                PathNode.Move(BattleGrid.GetWorldCenter(new GridCoord(6, 3))),
                PathNode.Move(new Float2(6f, 0.75f))
            });
            Assert.Throws<ArgumentException>(() => PrototypeBattleMap.Create(misalignedPath));
        }
    }
}
