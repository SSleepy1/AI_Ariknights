using Bastion.Core.Grid;
using Bastion.Core.Math;

namespace Bastion.Gameplay.Battle
{
    public static class BattleGrid
    {
        public const float CellSize = 1.5f;
        public const int Width = 8;
        public const int Height = 6;
        public static readonly Float2 Minimum = new Float2(-6f, -4.5f);

        public static Float2 GetWorldCenter(GridCoord cell)
        {
            return new Float2(Minimum.X + CellSize / 2f + CellSize * cell.X,
                Minimum.Y + CellSize / 2f + CellSize * cell.Z);
        }

        public static GridCoord GetCell(Float2 worldPosition)
        {
            int x = Clamp((int)System.Math.Floor((worldPosition.X - Minimum.X) / CellSize), 0, 7);
            int z = Clamp((int)System.Math.Floor((worldPosition.Y - Minimum.Y) / CellSize), 0, 5);
            return new GridCoord(x, z);
        }

        public static bool TryGetCell(Float2 worldPosition, out GridCoord cell)
        {
            float maximumX = Minimum.X + Width * CellSize;
            float maximumZ = Minimum.Y + Height * CellSize;
            if (worldPosition.X < Minimum.X || worldPosition.X >= maximumX ||
                worldPosition.Y < Minimum.Y || worldPosition.Y >= maximumZ)
            {
                cell = default;
                return false;
            }

            cell = new GridCoord(
                (int)System.Math.Floor((worldPosition.X - Minimum.X) / CellSize),
                (int)System.Math.Floor((worldPosition.Y - Minimum.Y) / CellSize));
            return true;
        }

        internal static bool IsValidCell(GridCoord cell)
        {
            return cell.X >= 0 && cell.X < Width && cell.Z >= 0 && cell.Z < Height;
        }

        private static int Clamp(int value, int minimum, int maximum)
        {
            return System.Math.Max(minimum, System.Math.Min(maximum, value));
        }
    }
}
