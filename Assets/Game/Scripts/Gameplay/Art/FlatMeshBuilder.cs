using System.Collections.Generic;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>
    /// Collects flat, upward-facing shapes (quads, discs, ellipses) on the ground plane into one mesh, so the 2D board
    /// costs one draw call per colour. Coordinates are world x / z; height is a small y offset that only decides layering.
    /// Triangles are wound clockwise seen from above (the front face in Unity).
    /// </summary>
    public sealed class FlatMeshBuilder
    {
        private readonly List<Vector3> _vertices = new List<Vector3>(256);
        private readonly List<int> _triangles = new List<int>(512);

        public IReadOnlyList<Vector3> Vertices => _vertices;

        public IReadOnlyList<int> Triangles => _triangles;

        public int TriangleCount => _triangles.Count / 3;

        public bool IsEmpty => _triangles.Count == 0;

        /// <summary>Rectangle of <paramref name="width"/> x <paramref name="length"/>; <paramref name="yawDegrees"/> 0 points along +z.</summary>
        public void AddQuad(float x, float z, float width, float length, float yawDegrees, float y)
        {
            var yaw = yawDegrees * Mathf.Deg2Rad;
            var fx = Mathf.Sin(yaw) * length * 0.5f;
            var fz = Mathf.Cos(yaw) * length * 0.5f;
            var rx = Mathf.Cos(yaw) * width * 0.5f;
            var rz = -Mathf.Sin(yaw) * width * 0.5f;
            var start = _vertices.Count;
            _vertices.Add(new Vector3(x - rx - fx, y, z - rz - fz));
            _vertices.Add(new Vector3(x - rx + fx, y, z - rz + fz));
            _vertices.Add(new Vector3(x + rx + fx, y, z + rz + fz));
            _vertices.Add(new Vector3(x + rx - fx, y, z + rz - fz));
            _triangles.Add(start);
            _triangles.Add(start + 1);
            _triangles.Add(start + 2);
            _triangles.Add(start);
            _triangles.Add(start + 2);
            _triangles.Add(start + 3);
        }

        /// <summary>Rectangle covering the line from a to b (map/world x,z) with the given width, round joints not included.</summary>
        public void AddSegment(float ax, float az, float bx, float bz, float width, float y)
        {
            var dx = bx - ax;
            var dz = bz - az;
            var length = Mathf.Sqrt(dx * dx + dz * dz);
            if (length < 1e-5f)
            {
                return;
            }

            AddQuad((ax + bx) * 0.5f, (az + bz) * 0.5f, width, length, Mathf.Atan2(dx, dz) * Mathf.Rad2Deg, y);
        }

        public void AddDisc(float x, float z, float radius, float y, int segments = 20) =>
            AddEllipse(x, z, radius, radius, 0f, y, segments);

        /// <summary>Ellipse with radii along the local x (rx) and z (rz) axes, rotated by yaw.</summary>
        public void AddEllipse(float x, float z, float rx, float rz, float yawDegrees, float y, int segments = 20)
        {
            var yaw = yawDegrees * Mathf.Deg2Rad;
            var cos = Mathf.Cos(yaw);
            var sin = Mathf.Sin(yaw);
            var center = _vertices.Count;
            _vertices.Add(new Vector3(x, y, z));
            for (var i = 0; i < segments; i++)
            {
                var a = i / (float)segments * Mathf.PI * 2f;
                var lx = Mathf.Cos(a) * rx;
                var lz = Mathf.Sin(a) * rz;
                _vertices.Add(new Vector3(x + lx * cos + lz * sin, y, z - lx * sin + lz * cos));
            }

            for (var i = 0; i < segments; i++)
            {
                _triangles.Add(center);
                _triangles.Add(center + 1 + (i + 1) % segments);
                _triangles.Add(center + 1 + i);
            }
        }

        public Mesh ToMesh(string meshName)
        {
            var mesh = new Mesh { name = meshName, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(_vertices);
            mesh.SetTriangles(_triangles, 0);
            var normals = new Vector3[_vertices.Count];
            for (var i = 0; i < normals.Length; i++)
            {
                normals[i] = Vector3.up;
            }

            mesh.normals = normals;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
