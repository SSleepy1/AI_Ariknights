using System;

namespace Bastion.Core.Math
{
    public readonly struct Float2 : IEquatable<Float2>
    {
        public Float2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float X { get; }
        public float Y { get; }

        public static float Distance(Float2 a, Float2 b)
        {
            double dx = (double)a.X - b.X;
            double dy = (double)a.Y - b.Y;
            return (float)System.Math.Sqrt(dx * dx + dy * dy);
        }

        public bool Equals(Float2 other) => X.Equals(other.X) && Y.Equals(other.Y);
        public override bool Equals(object obj) => obj is Float2 other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y);
    }
}
