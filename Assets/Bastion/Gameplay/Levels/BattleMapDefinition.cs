using System;
using System.Collections.Generic;
using Bastion.Core.Grid;
using Bastion.Gameplay.Pathing;

namespace Bastion.Gameplay.Levels
{
    public sealed class BattleMapDefinition
    {
        private readonly LevelTerrain[] _terrain;
        private readonly int[] _blockingMoveNodeByCellIndex;

        internal BattleMapDefinition(
            string id,
            string displayName,
            BattleGridGeometry grid,
            LevelTerrain[] terrain,
            IReadOnlyList<GridCoord> routeCells,
            GridCoord entryCell,
            GridCoord goalCell,
            IReadOnlyList<LevelWaitData> waits,
            BattlePath path,
            int[] blockingMoveNodeByCellIndex)
        {
            if (id == null) throw new ArgumentNullException(nameof(id));
            if (displayName == null) throw new ArgumentNullException(nameof(displayName));
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (terrain == null) throw new ArgumentNullException(nameof(terrain));
            if (routeCells == null) throw new ArgumentNullException(nameof(routeCells));
            if (waits == null) throw new ArgumentNullException(nameof(waits));
            if (path == null) throw new ArgumentNullException(nameof(path));
            if (blockingMoveNodeByCellIndex == null)
                throw new ArgumentNullException(nameof(blockingMoveNodeByCellIndex));
            if (terrain.Length != grid.CellCount)
                throw new ArgumentException("Terrain array must cover every map cell.", nameof(terrain));
            if (blockingMoveNodeByCellIndex.Length != grid.CellCount)
                throw new ArgumentException("Blocking lookup must cover every map cell.",
                    nameof(blockingMoveNodeByCellIndex));

            Id = id;
            DisplayName = displayName;
            Grid = grid;
            EntryCell = entryCell;
            GoalCell = goalCell;
            RouteCells = new List<GridCoord>(routeCells);
            Waits = new List<LevelWaitData>(waits);
            Path = path;
            _terrain = (LevelTerrain[])terrain.Clone();
            _blockingMoveNodeByCellIndex = (int[])blockingMoveNodeByCellIndex.Clone();
        }

        public string Id { get; }
        public string DisplayName { get; }
        public BattleGridGeometry Grid { get; }
        public int Width => Grid.Width;
        public int Height => Grid.Height;
        public GridCoord EntryCell { get; }
        public GridCoord GoalCell { get; }
        public IReadOnlyList<GridCoord> RouteCells { get; }
        public IReadOnlyList<LevelWaitData> Waits { get; }
        public BattlePath Path { get; }

        public LevelTerrain GetTerrain(GridCoord cell) => _terrain[Grid.GetCellIndex(cell)];

        public bool TryGetTerrain(GridCoord cell, out LevelTerrain terrain)
        {
            if (!Grid.IsValidCell(cell))
            {
                terrain = default;
                return false;
            }

            terrain = _terrain[Grid.GetCellIndex(cell)];
            return true;
        }

        public bool IsPathfinderLegal(GridCoord cell) =>
            TryGetTerrain(cell, out LevelTerrain terrain) && terrain == LevelTerrain.Ground;

        public bool TryGetBlockingMoveNodeIndex(GridCoord cell, out int nodeIndex)
        {
            if (!Grid.IsValidCell(cell))
            {
                nodeIndex = -1;
                return false;
            }

            nodeIndex = _blockingMoveNodeByCellIndex[Grid.GetCellIndex(cell)];
            return nodeIndex >= 0;
        }
    }
}
