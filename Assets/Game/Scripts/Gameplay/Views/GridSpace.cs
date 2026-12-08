using IronPerimeter.Core;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>Maps map units (origin bottom-left, x right, y up the screen) to world space centred on the origin.</summary>
    public readonly struct GridSpace
    {
        public readonly float Width;
        public readonly float Height;

        public GridSpace(float width, float height)
        {
            Width = width;
            Height = height;
        }

        public Vector3 ToWorld(float x, float y, float height = 0f) =>
            new Vector3(x - Width * 0.5f, height, y - Height * 0.5f);

        public Vector3 ToWorld(Vec2 point, float height = 0f) => ToWorld(point.X, point.Y, height);

        public Vec2 ToMap(Vector3 world) => new Vec2(world.x + Width * 0.5f, world.z + Height * 0.5f);
    }
}
