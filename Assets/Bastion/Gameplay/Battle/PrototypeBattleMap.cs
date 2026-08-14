using System;
using System.Collections.Generic;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Pathing;

namespace Bastion.Gameplay.Battle
{
    public enum PrototypeCellKind
    {
        OrdinaryGround,
        Route,
        HighGround,
        Entry,
        Goal
    }

    public readonly struct PrototypeCellDefinition
    {
        public const int NoBlockingMoveNode = -1;

        public PrototypeCellDefinition(
            GridCoord cell, PrototypeCellKind kind, int blockingMoveNodeIndex)
        {
            Cell = cell;
            Kind = kind;
            BlockingMoveNodeIndex = blockingMoveNodeIndex;
        }

        public GridCoord Cell { get; }
        public PrototypeCellKind Kind { get; }
        public int BlockingMoveNodeIndex { get; }
        public bool IsPathfinderLegal =>
            Kind == PrototypeCellKind.OrdinaryGround || Kind == PrototypeCellKind.Route;
    }

    public sealed class PrototypeBattleMap
    {
        private readonly PrototypeCellDefinition[] _cells;
        private readonly PrototypeCellDefinition[,] _lookup =
            new PrototypeCellDefinition[BattleGrid.Width, BattleGrid.Height];
        private readonly IReadOnlyList<PrototypeCellDefinition> _readOnlyCells;

        internal PrototypeBattleMap(
            BattlePath path, IReadOnlyList<PrototypeCellDefinition> cells)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            if (cells == null) throw new ArgumentNullException(nameof(cells));
            if (cells.Count != BattleGrid.Width * BattleGrid.Height)
                throw new ArgumentException("Prototype map requires exactly 48 cells.", nameof(cells));
            ValidatePathContract(path);

            _cells = new PrototypeCellDefinition[cells.Count];
            var seen = new bool[BattleGrid.Width, BattleGrid.Height];
            for (int index = 0; index < cells.Count; index++)
            {
                PrototypeCellDefinition definition = cells[index];
                if (!BattleGrid.IsValidCell(definition.Cell))
                    throw new ArgumentOutOfRangeException(nameof(cells), definition.Cell,
                        "Prototype map cell is outside the 8 by 6 grid.");
                if (!Enum.IsDefined(typeof(PrototypeCellKind), definition.Kind))
                    throw new ArgumentException("Prototype map contains an unknown cell kind.", nameof(cells));
                if (seen[definition.Cell.X, definition.Cell.Z])
                    throw new ArgumentException("Prototype map contains a duplicate cell.", nameof(cells));

                PrototypeCellKind expectedKind = GetExpectedKind(definition.Cell);
                int expectedNode = GetExpectedBlockingMoveNodeIndex(definition.Cell);
                if (definition.Kind != expectedKind ||
                    definition.BlockingMoveNodeIndex != expectedNode)
                    throw new ArgumentException("Prototype map cell does not match the approved contract.", nameof(cells));
                if (expectedNode >= 0 &&
                    (expectedNode >= path.NodeCount ||
                     path[expectedNode].Kind != PathNodeKind.Move ||
                     !path[expectedNode].Position.Equals(BattleGrid.GetWorldCenter(definition.Cell))))
                    throw new ArgumentException("Route cell does not match its authored Move node.", nameof(path));

                seen[definition.Cell.X, definition.Cell.Z] = true;
                _cells[index] = definition;
                _lookup[definition.Cell.X, definition.Cell.Z] = definition;
            }

            for (int z = 0; z < BattleGrid.Height; z++)
                for (int x = 0; x < BattleGrid.Width; x++)
                    if (!seen[x, z])
                        throw new ArgumentException("Prototype map is missing an in-bounds cell.", nameof(cells));

            _readOnlyCells = Array.AsReadOnly(_cells);
        }

        public IReadOnlyList<PrototypeCellDefinition> Cells => _readOnlyCells;

        public static BattlePath CreatePath() => new BattlePath("battle-prototype", new[]
        {
            PathNode.Move(new Float2(-6f, -0.75f)),
            PathNode.Move(BattleGrid.GetWorldCenter(new GridCoord(1, 2))),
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

        public static PrototypeBattleMap Create(BattlePath path)
        {
            var cells = new List<PrototypeCellDefinition>(
                BattleGrid.Width * BattleGrid.Height);
            for (int z = 0; z < BattleGrid.Height; z++)
                for (int x = 0; x < BattleGrid.Width; x++)
                {
                    var cell = new GridCoord(x, z);
                    cells.Add(new PrototypeCellDefinition(
                        cell, GetExpectedKind(cell), GetExpectedBlockingMoveNodeIndex(cell)));
                }
            return new PrototypeBattleMap(path, cells);
        }

        public PrototypeCellDefinition GetCell(GridCoord cell)
        {
            if (!BattleGrid.IsValidCell(cell))
                throw new ArgumentOutOfRangeException(nameof(cell));
            return _lookup[cell.X, cell.Z];
        }

        public bool IsPathfinderLegal(GridCoord cell) =>
            BattleGrid.IsValidCell(cell) && _lookup[cell.X, cell.Z].IsPathfinderLegal;

        public bool TryGetBlockingMoveNodeIndex(GridCoord cell, out int nodeIndex)
        {
            if (!BattleGrid.IsValidCell(cell))
            {
                nodeIndex = PrototypeCellDefinition.NoBlockingMoveNode;
                return false;
            }
            nodeIndex = _lookup[cell.X, cell.Z].BlockingMoveNodeIndex;
            return nodeIndex >= 0;
        }

        private static void ValidatePathContract(BattlePath path)
        {
            BattlePath expected = CreatePath();
            if (path.NodeCount != expected.NodeCount)
                throw new ArgumentException("Prototype path requires exactly 11 nodes.", nameof(path));

            for (int index = 0; index < expected.NodeCount; index++)
            {
                if (path[index].Kind != expected[index].Kind ||
                    !path[index].Position.Equals(expected[index].Position) ||
                    !path[index].Duration.Equals(expected[index].Duration))
                {
                    throw new ArgumentException(
                        $"Prototype path node {index} does not match the approved contract.",
                        nameof(path));
                }
            }
        }

        private static PrototypeCellKind GetExpectedKind(GridCoord cell)
        {
            if (cell == new GridCoord(0, 2)) return PrototypeCellKind.Entry;
            if (cell == new GridCoord(7, 3)) return PrototypeCellKind.Goal;
            if (cell == new GridCoord(2, 1) || cell == new GridCoord(5, 1) ||
                cell == new GridCoord(2, 4) || cell == new GridCoord(5, 4))
                return PrototypeCellKind.HighGround;
            return GetExpectedBlockingMoveNodeIndex(cell) >= 0
                ? PrototypeCellKind.Route
                : PrototypeCellKind.OrdinaryGround;
        }

        private static int GetExpectedBlockingMoveNodeIndex(GridCoord cell)
        {
            if (cell == new GridCoord(1, 2)) return 1;
            if (cell == new GridCoord(2, 2)) return 2;
            if (cell == new GridCoord(3, 2)) return 5;
            if (cell == new GridCoord(3, 3)) return 6;
            if (cell == new GridCoord(4, 3)) return 7;
            if (cell == new GridCoord(5, 3)) return 8;
            if (cell == new GridCoord(6, 3)) return 9;
            return PrototypeCellDefinition.NoBlockingMoveNode;
        }
    }
}
