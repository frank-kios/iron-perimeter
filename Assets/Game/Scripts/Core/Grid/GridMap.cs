using System;
using System.Collections.Generic;

namespace IronPerimeter.Core
{
    /// <summary>
    /// Tactical grid. x = column (0..Width-1), y = row (0..Height-1). Ground enemies walk on
    /// <see cref="CellType.Empty"/> cells (spawn and base cells are Empty and never buildable).
    /// </summary>
    public sealed class GridMap
    {
        private readonly CellType[] _cells;
        private readonly List<GridCoord> _spawns = new List<GridCoord>();
        private GridCoord _base;
        private bool _hasBase;

        public GridMap(int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width), "Grid size must be positive.");
            }

            Width = width;
            Height = height;
            _cells = new CellType[width * height];
        }

        public int Width { get; }

        public int Height { get; }

        /// <summary>Incremented whenever walkability changes; used to invalidate cached flow fields.</summary>
        public int Version { get; private set; }

        public IReadOnlyList<GridCoord> Spawns => _spawns;

        public GridCoord Base => _base;

        public bool HasBase => _hasBase;

        public int CellCount => _cells.Length;

        public bool InBounds(GridCoord c) => c.X >= 0 && c.Y >= 0 && c.X < Width && c.Y < Height;

        public int IndexOf(GridCoord c) => c.Y * Width + c.X;

        public GridCoord CoordOf(int index) => new GridCoord(index % Width, index / Width);

        public CellType Get(GridCoord c) => InBounds(c) ? _cells[IndexOf(c)] : CellType.Rock;

        public bool IsSpawn(GridCoord c)
        {
            for (var i = 0; i < _spawns.Count; i++)
            {
                if (_spawns[i] == c)
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsBase(GridCoord c) => _hasBase && _base == c;

        public bool IsWalkable(GridCoord c) => InBounds(c) && _cells[IndexOf(c)] == CellType.Empty;

        public bool IsWalkable(int index) => _cells[index] == CellType.Empty;

        /// <summary>Empty, in bounds, and not a spawn or base cell.</summary>
        public bool IsBuildable(GridCoord c) => IsWalkable(c) && !IsSpawn(c) && !IsBase(c);

        public void AddSpawn(GridCoord c)
        {
            RequireInBounds(c);
            if (!IsSpawn(c))
            {
                _spawns.Add(c);
            }

            Version++;
        }

        public void SetBase(GridCoord c)
        {
            RequireInBounds(c);
            _base = c;
            _hasBase = true;
            Version++;
        }

        /// <summary>Low-level terrain/building write. Gameplay code should go through the validator first.</summary>
        public void Set(GridCoord c, CellType type)
        {
            RequireInBounds(c);
            var index = IndexOf(c);
            if (_cells[index] == type)
            {
                return;
            }

            _cells[index] = type;
            Version++;
        }

        private void RequireInBounds(GridCoord c)
        {
            if (!InBounds(c))
            {
                throw new ArgumentOutOfRangeException(nameof(c), c + " is outside the grid.");
            }
        }
    }
}
