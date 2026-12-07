using System;

namespace IronPerimeter.Core
{
    /// <summary>Integer cell coordinate on the tactical grid. x = column, y = row.</summary>
    public readonly struct GridCoord : IEquatable<GridCoord>
    {
        public readonly int X;
        public readonly int Y;

        public GridCoord(int x, int y)
        {
            X = x;
            Y = y;
        }

        public static GridCoord operator +(GridCoord a, GridCoord b) => new GridCoord(a.X + b.X, a.Y + b.Y);

        public static bool operator ==(GridCoord a, GridCoord b) => a.X == b.X && a.Y == b.Y;

        public static bool operator !=(GridCoord a, GridCoord b) => !(a == b);

        public bool Equals(GridCoord other) => this == other;

        public override bool Equals(object obj) => obj is GridCoord other && this == other;

        public override int GetHashCode() => (X * 397) ^ Y;

        public override string ToString() => "(" + X + "," + Y + ")";
    }
}
