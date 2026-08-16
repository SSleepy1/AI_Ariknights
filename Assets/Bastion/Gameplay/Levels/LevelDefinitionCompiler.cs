using System;
using System.Collections.Generic;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Pathing;

namespace Bastion.Gameplay.Levels
{
    public static class LevelDefinitionCompiler
    {
        public const int TickRate = PathNode.AuthoredTickRate;

        public static BattleMapDefinition Compile(
            LevelDefinitionData data,
            LevelValidationResult validation)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (validation == null) throw new ArgumentNullException(nameof(validation));
            if (validation.HasErrors)
            {
                throw new InvalidOperationException("草稿仍存在验证错误，不能编译为战斗地图。");
            }

            var grid = new BattleGridGeometry(data.Width, data.Height);
            var terrain = new LevelTerrain[grid.CellCount];
            foreach (LevelCellData cell in data.Cells)
            {
                terrain[grid.GetCellIndex(cell.Cell)] = cell.Terrain;
            }

            IReadOnlyList<GridCoord> route = data.Route;
            GridCoord entry = route[0];
            GridCoord goal = route[route.Count - 1];

            var waitBySegment = new Dictionary<int, int>();
            foreach (LevelWaitData wait in data.Waits)
            {
                waitBySegment[wait.SegmentIndex] = wait.WaitTicks;
            }

            var nodes = new List<PathNode>(route.Count * 2 + 4);
            var blocking = new int[grid.CellCount];
            for (int i = 0; i < blocking.Length; i++)
            {
                blocking[i] = -1;
            }

            var routeCells = new List<GridCoord>(route.Count - 2);

            Float2 entryCenter = grid.GetWorldCenter(entry);
            Float2 firstStep = DirectionFrom(route[0], route[1]);
            nodes.Add(PathNode.Move(OffsetOpposite(entryCenter, firstStep)));

            for (int k = 0; k < route.Count - 1; k++)
            {
                if (waitBySegment.TryGetValue(k, out int waitTicks))
                {
                    Float2 midpoint = Midpoint(
                        grid.GetWorldCenter(route[k]),
                        grid.GetWorldCenter(route[k + 1]));
                    nodes.Add(PathNode.Move(midpoint));
                    nodes.Add(PathNode.Stop(midpoint, waitTicks));
                }

                if (k + 1 < route.Count - 1)
                {
                    GridCoord cell = route[k + 1];
                    nodes.Add(PathNode.Move(grid.GetWorldCenter(cell)));
                    blocking[grid.GetCellIndex(cell)] = nodes.Count - 1;
                    routeCells.Add(cell);
                }
            }

            Float2 goalCenter = grid.GetWorldCenter(goal);
            Float2 lastStep = DirectionFrom(route[route.Count - 2], route[route.Count - 1]);
            nodes.Add(PathNode.Move(OffsetAlong(goalCenter, lastStep)));

            var path = new BattlePath("level-" + data.Id, nodes);
            return new BattleMapDefinition(data.Id, data.DisplayName, grid, terrain, routeCells,
                entry, goal, data.Waits, path, blocking);
        }

        public static BattleRules CompileRules(
            LevelDefinitionData data,
            LevelValidationResult validation)
        {
            BattleMapDefinition map = Compile(data, validation);
            return BattleRules.CreateFromLevel(map, data.Waves);
        }

        private static Float2 DirectionFrom(GridCoord from, GridCoord to)
        {
            return new Float2(to.X - from.X, to.Z - from.Z);
        }

        private static Float2 OffsetOpposite(Float2 center, Float2 direction)
        {
            const float halfCell = BattleGridGeometry.CellSize / 2f;
            return new Float2(center.X - direction.X * halfCell, center.Y - direction.Y * halfCell);
        }

        private static Float2 OffsetAlong(Float2 center, Float2 direction)
        {
            const float halfCell = BattleGridGeometry.CellSize / 2f;
            return new Float2(center.X + direction.X * halfCell, center.Y + direction.Y * halfCell);
        }

        private static Float2 Midpoint(Float2 a, Float2 b)
        {
            return new Float2(a.X + (b.X - a.X) / 2f, a.Y + (b.Y - a.Y) / 2f);
        }
    }
}
