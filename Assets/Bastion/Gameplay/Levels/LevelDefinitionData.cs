using System;
using System.Collections.Generic;
using Bastion.Core.Grid;

namespace Bastion.Gameplay.Levels
{
    public enum LevelTerrain
    {
        Ground = 0,
        HighGround = 1,
        Blocked = 2,
        Entry = 3,
        Goal = 4
    }

    public readonly struct LevelCellData : IEquatable<LevelCellData>
    {
        public LevelCellData(int x, int z, LevelTerrain terrain)
        {
            X = x;
            Z = z;
            Terrain = terrain;
        }

        public int X { get; }
        public int Z { get; }
        public LevelTerrain Terrain { get; }

        public GridCoord Cell => new GridCoord(X, Z);

        public bool Equals(LevelCellData other) => X == other.X && Z == other.Z && Terrain == other.Terrain;
        public override bool Equals(object obj) => obj is LevelCellData other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Z, (int)Terrain);
        public override string ToString() => $"({X}, {Z}) {Terrain}";
    }

    public readonly struct LevelWaitData : IEquatable<LevelWaitData>
    {
        public LevelWaitData(int segmentIndex, int waitTicks)
        {
            SegmentIndex = segmentIndex;
            WaitTicks = waitTicks;
        }

        public int SegmentIndex { get; }
        public int WaitTicks { get; }

        public bool Equals(LevelWaitData other) =>
            SegmentIndex == other.SegmentIndex && WaitTicks == other.WaitTicks;
        public override bool Equals(object obj) => obj is LevelWaitData other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(SegmentIndex, WaitTicks);
        public override string ToString() => $"segment {SegmentIndex}: {WaitTicks} ticks";
    }

    public sealed class LevelDefinitionData
    {
        private readonly IReadOnlyList<LevelCellData> _cells;
        private readonly IReadOnlyList<GridCoord> _route;
        private readonly IReadOnlyList<LevelWaitData> _waits;
        private readonly IReadOnlyList<LevelWaveData> _waves;

        public LevelDefinitionData(
            string id,
            string displayName,
            int width,
            int height,
            IReadOnlyList<LevelCellData> cells,
            IReadOnlyList<GridCoord> route,
            IReadOnlyList<LevelWaitData> waits,
            IReadOnlyList<LevelWaveData> waves = null)
        {
            if (cells == null) throw new ArgumentNullException(nameof(cells));
            if (route == null) throw new ArgumentNullException(nameof(route));
            if (waits == null) throw new ArgumentNullException(nameof(waits));

            Id = id ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Width = width;
            Height = height;

            _cells = new List<LevelCellData>(cells);
            _route = new List<GridCoord>(route);
            _waits = new List<LevelWaitData>(waits);
            _waves = waves == null
                ? Array.Empty<LevelWaveData>()
                : new List<LevelWaveData>(waves);
        }

        public string Id { get; }
        public string DisplayName { get; }
        public int Width { get; }
        public int Height { get; }
        public IReadOnlyList<LevelCellData> Cells => _cells;
        public IReadOnlyList<GridCoord> Route => _route;
        public IReadOnlyList<LevelWaitData> Waits => _waits;
        public IReadOnlyList<LevelWaveData> Waves => _waves;

        public static LevelDefinitionData CreateBlankDraft(
            string id, string displayName, int width, int height)
        {
            int cellCount = width > 0 && height > 0 ? width * height : 0;
            var cells = new LevelCellData[cellCount];
            int index = 0;
            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    cells[index++] = new LevelCellData(x, z, LevelTerrain.Ground);
                }
            }

            return new LevelDefinitionData(id, displayName, width, height,
                cells, Array.Empty<GridCoord>(), Array.Empty<LevelWaitData>(),
                new[] { LevelWaveData.CreateDefaultFirstWave() });
        }
    }
}
