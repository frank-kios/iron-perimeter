using System;

namespace IronPerimeter.Core
{
    /// <summary>
    /// BFS distance field from the base over walkable cells (4-directional, so enemies never squeeze
    /// diagonally between two blocks). Buffers are reused: <see cref="Compute(GridMap)"/> does not allocate.
    /// </summary>
    public sealed class FlowField
    {
        public const int Unreachable = -1;

        // Deterministic neighbour order (also the tie-break order when following the field).
        private static readonly int[] StepX = { 0, 1, 0, -1 };
        private static readonly int[] StepY = { 1, 0, -1, 0 };

        private readonly int _width;
        private readonly int _height;
        private readonly int[] _distance;
        private readonly int[] _queue;

        public FlowField(int width, int height)
        {
            _width = width;
            _height = height;
            _distance = new int[width * height];
            _queue = new int[width * height];
        }

        public FlowField(GridMap map) : this(map.Width, map.Height)
        {
        }

        /// <summary>Map <see cref="GridMap.Version"/> this field was last computed for (-1 = never).</summary>
        public int ComputedVersion { get; private set; } = -1;

        public void Compute(GridMap map)
        {
            Compute(map, -1);
            ComputedVersion = map.Version;
        }

        /// <summary>
        /// Computes the field as if the cell at <paramref name="extraBlockedIndex"/> were blocked, without
        /// touching the map. Pass -1 for no extra block. Used for placement validation and previews.
        /// </summary>
        public void Compute(GridMap map, int extraBlockedIndex)
        {
            if (map.Width != _width || map.Height != _height)
            {
                throw new ArgumentException("FlowField size does not match the map.");
            }

            Array.Fill(_distance, Unreachable);
            ComputedVersion = -1;
            if (!map.HasBase)
            {
                return;
            }

            var baseIndex = map.IndexOf(map.Base);
            if (baseIndex == extraBlockedIndex || !map.IsWalkable(baseIndex))
            {
                return;
            }

            var head = 0;
            var tail = 0;
            _distance[baseIndex] = 0;
            _queue[tail++] = baseIndex;
            while (head < tail)
            {
                var index = _queue[head++];
                var x = index % _width;
                var y = index / _width;
                var next = _distance[index] + 1;
                for (var d = 0; d < 4; d++)
                {
                    var nx = x + StepX[d];
                    var ny = y + StepY[d];
                    if (nx < 0 || ny < 0 || nx >= _width || ny >= _height)
                    {
                        continue;
                    }

                    var neighbour = ny * _width + nx;
                    if (neighbour == extraBlockedIndex || _distance[neighbour] != Unreachable || !map.IsWalkable(neighbour))
                    {
                        continue;
                    }

                    _distance[neighbour] = next;
                    _queue[tail++] = neighbour;
                }
            }
        }

        public int Distance(GridCoord c)
        {
            if (c.X < 0 || c.Y < 0 || c.X >= _width || c.Y >= _height)
            {
                return Unreachable;
            }

            return _distance[c.Y * _width + c.X];
        }

        public bool IsReachable(GridCoord c) => Distance(c) != Unreachable;

        /// <summary>Next cell on the shortest route to the base. False at the base or when unreachable.</summary>
        public bool TryGetNext(GridCoord from, out GridCoord next)
        {
            next = from;
            var current = Distance(from);
            if (current <= 0)
            {
                return false;
            }

            for (var d = 0; d < 4; d++)
            {
                var candidate = new GridCoord(from.X + StepX[d], from.Y + StepY[d]);
                if (Distance(candidate) == current - 1)
                {
                    next = candidate;
                    return true;
                }
            }

            return false;
        }
    }
}
