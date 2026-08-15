using System;
using Bastion.Core.Grid;
using Bastion.Core.Math;

namespace Bastion.Gameplay.Levels
{
    public sealed class BattleGridGeometry
    {
        public const float CellSize = 1.5f;
        public const int MinimumWidth = 4;
        public const int MaximumWidth = 16;
        public const int MinimumHeight = 4;
        public const int MaximumHeight = 12;

        private readonly Float2 _minimum;
        private readonly Float2 _maximum;

        public BattleGridGeometry(int width, int height)
        {
            if (width < MinimumWidth || width > MaximumWidth)
            {
                throw new ArgumentOutOfRangeException(nameof(width), width,
                    $"地图宽度必须在 {MinimumWidth}-{MaximumWidth} 之间。");
            }

            if (height < MinimumHeight || height > MaximumHeight)
            {
                throw new ArgumentOutOfRangeException(nameof(height), height,
                    $"地图高度必须在 {MinimumHeight}-{MaximumHeight} 之间。");
            }

            Width = width;
            Height = height;
            _minimum = new Float2(-(width * CellSize) / 2f, -(height * CellSize) / 2f);
            _maximum = new Float2(_minimum.X + width * CellSize, _minimum.Y + height * CellSize);
        }

        public int Width { get; }
        public int Height { get; }
        public int CellCount => Width * Height;
        public Float2 Minimum => _minimum;
        public Float2 Maximum => _maximum;

        public bool IsValidCell(GridCoord cell) => IsValidCell(cell.X, cell.Z);

        public bool IsValidCell(int x, int z) => x >= 0 && x < Width && z >= 0 && z < Height;

        public Float2 GetWorldCenter(GridCoord cell)
        {
            if (!IsValidCell(cell))
            {
                throw new ArgumentOutOfRangeException(nameof(cell), cell, "格子位于地图之外。");
            }

            return GetWorldCenter(cell.X, cell.Z);
        }

        public Float2 GetWorldCenter(int x, int z) =>
            new Float2(_minimum.X + CellSize / 2f + CellSize * x,
                _minimum.Y + CellSize / 2f + CellSize * z);

        public Float2 GetWorldCenter(int cellIndex)
        {
            GridCoord cell = GetCellCoord(cellIndex);
            return GetWorldCenter(cell.X, cell.Z);
        }

        public bool TryGetCell(Float2 worldPosition, out GridCoord cell)
        {
            if (worldPosition.X < _minimum.X || worldPosition.X >= _maximum.X ||
                worldPosition.Y < _minimum.Y || worldPosition.Y >= _maximum.Y)
            {
                cell = default;
                return false;
            }

            cell = new GridCoord(
                (int)Math.Floor((worldPosition.X - _minimum.X) / CellSize),
                (int)Math.Floor((worldPosition.Y - _minimum.Y) / CellSize));
            return true;
        }

        public GridCoord GetCell(Float2 worldPosition) =>
            new GridCoord(
                (int)Math.Floor((worldPosition.X - _minimum.X) / CellSize),
                (int)Math.Floor((worldPosition.Y - _minimum.Y) / CellSize));

        public int GetCellIndex(GridCoord cell)
        {
            if (!IsValidCell(cell))
            {
                throw new ArgumentOutOfRangeException(nameof(cell), cell, "格子位于地图之外。");
            }

            return cell.X + cell.Z * Width;
        }

        public GridCoord GetCellCoord(int cellIndex)
        {
            if (cellIndex < 0 || cellIndex >= CellCount)
            {
                throw new ArgumentOutOfRangeException(nameof(cellIndex));
            }

            return new GridCoord(cellIndex % Width, cellIndex / Width);
        }
    }
}
