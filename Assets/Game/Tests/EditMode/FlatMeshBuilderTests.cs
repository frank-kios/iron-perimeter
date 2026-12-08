using IronPerimeter.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace IronPerimeter.Tests
{
    public class FlatMeshBuilderTests
    {
        private static void AssertAllFacingUp(FlatMeshBuilder builder)
        {
            var v = builder.Vertices;
            var t = builder.Triangles;
            Assert.Greater(builder.TriangleCount, 0);
            for (var i = 0; i < t.Count; i += 3)
            {
                var normal = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                Assert.Greater(normal.y, 0f, "triangle " + i / 3 + " faces up");
                Assert.AreEqual(0f, normal.x, 1e-4f);
                Assert.AreEqual(0f, normal.z, 1e-4f);
            }
        }

        [TestCase(0f)]
        [TestCase(37f)]
        [TestCase(90f)]
        [TestCase(200f)]
        public void RotatedQuadsFaceUpAndHaveTheRequestedSize(float yaw)
        {
            var builder = new FlatMeshBuilder();
            builder.AddQuad(2f, 3f, 1f, 4f, yaw, 0.05f);

            AssertAllFacingUp(builder);
            Assert.AreEqual(2, builder.TriangleCount);
            Assert.AreEqual(4, builder.Vertices.Count);
            var area = Vector3.Cross(builder.Vertices[1] - builder.Vertices[0], builder.Vertices[3] - builder.Vertices[0]).magnitude;
            Assert.AreEqual(4f, area, 1e-3f);
            foreach (var vertex in builder.Vertices)
            {
                Assert.AreEqual(0.05f, vertex.y, 1e-6f);
            }
        }

        [Test]
        public void DiscsAndEllipsesFaceUpAndCoverTheirArea()
        {
            var builder = new FlatMeshBuilder();
            builder.AddEllipse(0f, 0f, 2f, 1f, 30f, 0f, 48);

            AssertAllFacingUp(builder);
            var area = 0f;
            var v = builder.Vertices;
            var t = builder.Triangles;
            for (var i = 0; i < t.Count; i += 3)
            {
                area += Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).magnitude * 0.5f;
            }

            Assert.AreEqual(Mathf.PI * 2f * 1f, area, 0.1f);
        }

        [Test]
        public void SegmentsAndMeshExportWork()
        {
            var builder = new FlatMeshBuilder();
            builder.AddSegment(0f, 0f, 3f, 4f, 0.5f, 0.02f);
            builder.AddSegment(1f, 1f, 1f, 1f, 0.5f, 0.02f);

            AssertAllFacingUp(builder);
            Assert.AreEqual(2, builder.TriangleCount, "zero-length segment is skipped");
            var mesh = builder.ToMesh("test");
            Assert.AreEqual(4, mesh.vertexCount);
            Assert.AreEqual(6, mesh.triangles.Length);
            Assert.Less(mesh.bounds.size.y, 0.001f);
            Object.DestroyImmediate(mesh);
        }
    }
}
