using System;

namespace IronPerimeter.Core
{
    /// <summary>
    /// Fixed polyline an enemy follows from spawn to base. Enemies only store the distance travelled along it;
    /// positions and heading are sampled from here, so there is no pathfinding at runtime.
    /// </summary>
    public sealed class EnemyPath
    {
        private readonly Vec2[] _points;
        private readonly float[] _cumulative;

        public EnemyPath(Vec2[] points)
        {
            if (points == null || points.Length < 2)
            {
                throw new ArgumentException("A path needs at least two waypoints.", nameof(points));
            }

            _points = (Vec2[])points.Clone();
            _cumulative = new float[points.Length];
            for (var i = 1; i < points.Length; i++)
            {
                var length = Vec2.Distance(points[i - 1], points[i]);
                if (length < 1e-4f)
                {
                    throw new ArgumentException("Waypoints " + (i - 1) + " and " + i + " are identical.", nameof(points));
                }

                _cumulative[i] = _cumulative[i - 1] + length;
            }
        }

        public int PointCount => _points.Length;

        public float Length => _cumulative[_cumulative.Length - 1];

        public Vec2 Start => _points[0];

        public Vec2 End => _points[_points.Length - 1];

        public Vec2 Point(int index) => _points[index];

        /// <summary>Position and unit heading after travelling <paramref name="distance"/> (clamped to the path).</summary>
        public void Sample(float distance, out float x, out float y, out float dirX, out float dirY)
        {
            if (distance <= 0f)
            {
                distance = 0f;
            }
            else if (distance > Length)
            {
                distance = Length;
            }

            var segment = 1;
            while (segment < _points.Length - 1 && _cumulative[segment] < distance)
            {
                segment++;
            }

            var a = _points[segment - 1];
            var b = _points[segment];
            var span = _cumulative[segment] - _cumulative[segment - 1];
            var t = (distance - _cumulative[segment - 1]) / span;
            x = a.X + (b.X - a.X) * t;
            y = a.Y + (b.Y - a.Y) * t;
            dirX = (b.X - a.X) / span;
            dirY = (b.Y - a.Y) / span;
        }

        public Vec2 PositionAt(float distance)
        {
            Sample(distance, out var x, out var y, out _, out _);
            return new Vec2(x, y);
        }

        /// <summary>Shortest distance from a point to the polyline.</summary>
        public float DistanceTo(Vec2 p)
        {
            var best = float.MaxValue;
            for (var i = 1; i < _points.Length; i++)
            {
                var a = _points[i - 1];
                var b = _points[i];
                var abx = b.X - a.X;
                var aby = b.Y - a.Y;
                var t = ((p.X - a.X) * abx + (p.Y - a.Y) * aby) / (abx * abx + aby * aby);
                t = t < 0f ? 0f : t > 1f ? 1f : t;
                var dx = p.X - (a.X + abx * t);
                var dy = p.Y - (a.Y + aby * t);
                var d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d < best)
                {
                    best = d;
                }
            }

            return best;
        }
    }
}
