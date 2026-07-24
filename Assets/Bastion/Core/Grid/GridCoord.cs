using System;

namespace Bastion.Core.Grid
{
    public readonly struct GridCoord : IEquatable<GridCoord>
    {
        public GridCoord(int x, int z)
        {
            X = x;
            Z = z;
        }

        public int X { get; }
        public int Z { get; }

        public GridCoord Rotate(GridDirection direction)
        {
            return direction switch
            {
                GridDirection.North => this,
                GridDirection.East => new GridCoord(Z, -X),
                GridDirection.South => new GridCoord(-X, -Z),
                GridDirection.West => new GridCoord(-Z, X),
                _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, null)
            };
        }

        public bool Equals(GridCoord other) => X == other.X && Z == other.Z;
        public override bool Equals(object obj) => obj is GridCoord other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Z);
        public override string ToString() => $"({X}, {Z})";

        public static GridCoord operator +(GridCoord left, GridCoord right) =>
            new GridCoord(left.X + right.X, left.Z + right.Z);

        public static bool operator ==(GridCoord left, GridCoord right) => left.Equals(right);
        public static bool operator !=(GridCoord left, GridCoord right) => !left.Equals(right);
    }
}
