using System;
using System.Collections.Generic;
using System.Linq;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Levels;
using Bastion.Gameplay.Pathing;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Levels
{
    public sealed class LevelDefinitionCompilerTests
    {
        [Test]
        public void Canonical8x6_ReproducesCurrentPrototypeGeometryAndPath()
        {
            BattleMapDefinition map = Compile(CreateCanonical8x6Data());

            Assert.That(map.Grid.Width, Is.EqualTo(8));
            Assert.That(map.Grid.Height, Is.EqualTo(6));
            Assert.That(map.Grid.Minimum, Is.EqualTo(new Float2(-6f, -4.5f)));
            Assert.That(map.EntryCell, Is.EqualTo(new GridCoord(0, 2)));
            Assert.That(map.GoalCell, Is.EqualTo(new GridCoord(7, 3)));
            Assert.That(map.RouteCells.Count, Is.EqualTo(7));

            Assert.That(map.Path.NodeCount, Is.EqualTo(11));
            Assert.That(map.Path[0].Kind, Is.EqualTo(PathNodeKind.Move));
            Assert.That(map.Path[0].Position, Is.EqualTo(new Float2(-6f, -0.75f)));
            Assert.That(map.Path[3].Kind, Is.EqualTo(PathNodeKind.Move));
            Assert.That(map.Path[3].Position, Is.EqualTo(new Float2(-1.5f, -0.75f)));
            Assert.That(map.Path[4].Kind, Is.EqualTo(PathNodeKind.Stop));
            Assert.That(map.Path[4].Position, Is.EqualTo(new Float2(-1.5f, -0.75f)));
            Assert.That(map.Path[4].Duration, Is.EqualTo(1f));
            Assert.That(map.Path[4].WaitTicks, Is.EqualTo(30));
            Assert.That(map.Path[10].Position, Is.EqualTo(new Float2(6f, 0.75f)));
        }

        [Test]
        public void BlockingLookup_IsExactBeforeAndAfterMidpointWaitShiftsIndices()
        {
            BattleMapDefinition withoutWait = Compile(CreateCanonical8x6Data(null));
            BattleMapDefinition withWait = Compile(CreateCanonical8x6Data(30));

            Assert.That(withoutWait.TryGetBlockingMoveNodeIndex(new GridCoord(3, 2), out int plain), Is.True);
            Assert.That(plain, Is.EqualTo(3));
            Assert.That(withoutWait.TryGetBlockingMoveNodeIndex(new GridCoord(6, 3), out int plainLast), Is.True);
            Assert.That(plainLast, Is.EqualTo(7));

            Assert.That(withWait.TryGetBlockingMoveNodeIndex(new GridCoord(1, 2), out int w1), Is.True);
            Assert.That(w1, Is.EqualTo(1));
            Assert.That(withWait.TryGetBlockingMoveNodeIndex(new GridCoord(2, 2), out int w2), Is.True);
            Assert.That(w2, Is.EqualTo(2));
            Assert.That(withWait.TryGetBlockingMoveNodeIndex(new GridCoord(3, 2), out int w3), Is.True);
            Assert.That(w3, Is.EqualTo(5));
            Assert.That(withWait.TryGetBlockingMoveNodeIndex(new GridCoord(6, 3), out int w6), Is.True);
            Assert.That(w6, Is.EqualTo(9));

            Assert.That(withWait.TryGetBlockingMoveNodeIndex(new GridCoord(0, 0), out _), Is.False);
            Assert.That(withWait.TryGetBlockingMoveNodeIndex(new GridCoord(2, 1), out _), Is.False);
            Assert.That(withWait.TryGetBlockingMoveNodeIndex(new GridCoord(0, 2), out _), Is.False);
            Assert.That(withWait.TryGetBlockingMoveNodeIndex(new GridCoord(7, 3), out _), Is.False);
            Assert.That(withWait.TryGetBlockingMoveNodeIndex(new GridCoord(8, 3), out _), Is.False);
        }

        [TestCase(1)]
        [TestCase(30)]
        [TestCase(359)]
        public void AuthoredWaitTicks_ArePreservedExactlyWithSecondsDuration(int waitTicks)
        {
            BattleMapDefinition map = Compile(CreateStraight4x4WithWait(waitTicks));

            PathNode stop = Enumerable.Range(0, map.Path.NodeCount)
                .Select(i => map.Path[i])
                .Single(n => n.Kind == PathNodeKind.Stop);

            Assert.That(stop.Position, Is.EqualTo(new Float2(0f, -0.75f)));
            Assert.That(stop.WaitTicks, Is.EqualTo(waitTicks));
            Assert.That(stop.Duration, Is.EqualTo(waitTicks / 30f).Within(0.00001f));
        }

        [Test]
        public void Compile_RejectsAnyValidationError()
        {
            LevelDefinitionData broken = CreateCanonical8x6Data().WithRoute(new[]
            {
                new GridCoord(0, 2), new GridCoord(1, 2), new GridCoord(2, 2), new GridCoord(3, 2),
                new GridCoord(3, 3), new GridCoord(4, 3), new GridCoord(5, 3), new GridCoord(6, 3)
            });

            LevelValidationResult result = LevelDefinitionValidator.Validate(broken, Array.Empty<string>());
            Assert.That(result.HasErrors, Is.True);

            Assert.Throws<InvalidOperationException>(() => LevelDefinitionCompiler.Compile(broken, result));
        }

        [Test]
        public void Compile_AcceptsDraftsWithWarnings()
        {
            LevelDefinitionData data = CreateWarningOnly4x4();

            LevelValidationResult result = LevelDefinitionValidator.Validate(data, Array.Empty<string>());
            Assert.That(result.HasErrors, Is.False);
            Assert.That(result.Warnings.Count, Is.GreaterThan(0));

            Assert.DoesNotThrow(() => LevelDefinitionCompiler.Compile(data, result));
        }

        [Test]
        public void CompiledMap_TerrainAndDeployabilityMatchAuthoredCells()
        {
            BattleMapDefinition map = Compile(CreateCanonical8x6Data());

            Assert.That(map.GetTerrain(new GridCoord(0, 2)), Is.EqualTo(LevelTerrain.Entry));
            Assert.That(map.GetTerrain(new GridCoord(7, 3)), Is.EqualTo(LevelTerrain.Goal));
            Assert.That(map.GetTerrain(new GridCoord(2, 1)), Is.EqualTo(LevelTerrain.HighGround));
            Assert.That(map.GetTerrain(new GridCoord(1, 2)), Is.EqualTo(LevelTerrain.Ground));
            Assert.That(map.GetTerrain(new GridCoord(0, 0)), Is.EqualTo(LevelTerrain.Ground));

            Assert.That(map.IsPathfinderLegal(new GridCoord(1, 2)), Is.True);
            Assert.That(map.IsPathfinderLegal(new GridCoord(0, 0)), Is.True);
            Assert.That(map.IsPathfinderLegal(new GridCoord(0, 2)), Is.False);
            Assert.That(map.IsPathfinderLegal(new GridCoord(7, 3)), Is.False);
            Assert.That(map.IsPathfinderLegal(new GridCoord(2, 1)), Is.False);
            Assert.That(map.IsPathfinderLegal(new GridCoord(8, 0)), Is.False);
        }

        [Test]
        public void SmallAndLargeMaps_CenterTheirOwnGeometry()
        {
            BattleMapDefinition small = Compile(CreateStraight4x4WithWait(30));
            BattleMapDefinition large = Compile(CreateLarge16x12Legal());

            Assert.That(small.Grid.Minimum, Is.EqualTo(new Float2(-3f, -3f)));
            Assert.That(small.Grid.CellCount, Is.EqualTo(16));
            Assert.That(large.Grid.Minimum, Is.EqualTo(new Float2(-12f, -9f)));
            Assert.That(large.Grid.CellCount, Is.EqualTo(192));
        }

        private static BattleMapDefinition Compile(LevelDefinitionData data)
        {
            LevelValidationResult result = LevelDefinitionValidator.Validate(data, Array.Empty<string>());
            Assert.That(result.HasErrors, Is.False, () => "Draft must be valid before compiling: " +
                string.Join("; ", result.Errors.Select(e => e.Code + ": " + e.Message)));
            return LevelDefinitionCompiler.Compile(data, result);
        }

        private static LevelDefinitionData CreateCanonical8x6Data(int? waitTicks = 30)
        {
            var cells = new List<LevelCellData>(48);
            for (int z = 0; z < 6; z++)
            {
                for (int x = 0; x < 8; x++)
                {
                    cells.Add(new LevelCellData(x, z, LevelTerrain.Ground));
                }
            }

            cells[0 + 2 * 8] = new LevelCellData(0, 2, LevelTerrain.Entry);
            cells[7 + 3 * 8] = new LevelCellData(7, 3, LevelTerrain.Goal);
            cells[2 + 1 * 8] = new LevelCellData(2, 1, LevelTerrain.HighGround);
            cells[5 + 1 * 8] = new LevelCellData(5, 1, LevelTerrain.HighGround);
            cells[2 + 4 * 8] = new LevelCellData(2, 4, LevelTerrain.HighGround);
            cells[5 + 4 * 8] = new LevelCellData(5, 4, LevelTerrain.HighGround);

            var route = new[]
            {
                new GridCoord(0, 2), new GridCoord(1, 2), new GridCoord(2, 2), new GridCoord(3, 2),
                new GridCoord(3, 3), new GridCoord(4, 3), new GridCoord(5, 3), new GridCoord(6, 3),
                new GridCoord(7, 3)
            };
            var waits = waitTicks.HasValue
                ? new[] { new LevelWaitData(2, waitTicks.Value) }
                : Array.Empty<LevelWaitData>();

            return new LevelDefinitionData("prototype", "默认原型", 8, 6, cells, route, waits,
                LevelWaveData.CreatePrototypeThreeWaves());
        }

        private static LevelDefinitionData CreateStraight4x4WithWait(int waitTicks)
        {
            var cells = new List<LevelCellData>(16);
            for (int z = 0; z < 4; z++)
            {
                for (int x = 0; x < 4; x++)
                {
                    cells.Add(new LevelCellData(x, z, LevelTerrain.Ground));
                }
            }

            cells[0 + 1 * 4] = new LevelCellData(0, 1, LevelTerrain.Entry);
            cells[3 + 1 * 4] = new LevelCellData(3, 1, LevelTerrain.Goal);

            var route = new[]
            {
                new GridCoord(0, 1), new GridCoord(1, 1), new GridCoord(2, 1), new GridCoord(3, 1)
            };
            var waits = new[] { new LevelWaitData(1, waitTicks) };

            return new LevelDefinitionData("small", "小地图", 4, 4, cells, route, waits,
                new[] { new LevelWaveData(90, 2, 45) });
        }

        private static LevelDefinitionData CreateWarningOnly4x4()
        {
            var cells = new List<LevelCellData>(16);
            for (int z = 0; z < 4; z++)
            {
                for (int x = 0; x < 4; x++)
                {
                    cells.Add(new LevelCellData(x, z, LevelTerrain.Blocked));
                }
            }

            cells[0 + 0 * 4] = new LevelCellData(0, 0, LevelTerrain.Entry);
            cells[3 + 0 * 4] = new LevelCellData(3, 0, LevelTerrain.Goal);
            cells[1 + 0 * 4] = new LevelCellData(1, 0, LevelTerrain.Ground);
            cells[2 + 0 * 4] = new LevelCellData(2, 0, LevelTerrain.Ground);
            cells[0 + 2 * 4] = new LevelCellData(0, 2, LevelTerrain.Ground);

            var route = new[]
            {
                new GridCoord(0, 0), new GridCoord(1, 0), new GridCoord(2, 0), new GridCoord(3, 0)
            };
            return new LevelDefinitionData("few", "少部署格", 4, 4, cells, route,
                Array.Empty<LevelWaitData>(),
                new[] { new LevelWaveData(90, 2, 45) });
        }

        private static LevelDefinitionData CreateLarge16x12Legal()
        {
            var cells = new List<LevelCellData>(192);
            for (int z = 0; z < 12; z++)
            {
                for (int x = 0; x < 16; x++)
                {
                    cells.Add(new LevelCellData(x, z, LevelTerrain.Ground));
                }
            }

            cells[0 + 5 * 16] = new LevelCellData(0, 5, LevelTerrain.Entry);
            cells[15 + 5 * 16] = new LevelCellData(15, 5, LevelTerrain.Goal);

            var route = new List<GridCoord>(16);
            for (int x = 0; x < 16; x++)
            {
                route.Add(new GridCoord(x, 5));
            }

            return new LevelDefinitionData("large", "大地图", 16, 12, cells, route,
                Array.Empty<LevelWaitData>(),
                LevelWaveData.CreatePrototypeThreeWaves());
        }
    }
}
