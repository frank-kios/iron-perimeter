using IronPerimeter.Core;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>Maps grid coordinates (cell centres at integers, y up the screen) to world space centred on the origin.</summary>
    public readonly struct GridSpace
    {
        public readonly int Width;
        public readonly int Height;

        public GridSpace(int width, int height)
        {
            Width = width;
            Height = height;
        }

        public Vector3 ToWorld(float x, float y, float height = 0f) =>
            new Vector3(x - (Width - 1) * 0.5f, height, y - (Height - 1) * 0.5f);

        public Vector3 ToWorld(GridCoord cell, float height = 0f) => ToWorld(cell.X, cell.Y, height);

        public bool TryGetCell(Vector3 world, out GridCoord cell)
        {
            var x = Mathf.RoundToInt(world.x + (Width - 1) * 0.5f);
            var y = Mathf.RoundToInt(world.z + (Height - 1) * 0.5f);
            cell = new GridCoord(x, y);
            return x >= 0 && y >= 0 && x < Width && y < Height;
        }
    }
}
