using System.Collections.Generic;
using IronPerimeter.Core;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>
    /// Static terrain of one stage: checkerboard ground, the visible enemy road with direction chevrons, spawn and
    /// base markers, build-slot pads and scattered decoration. Ground, road and chevrons are merged meshes.
    /// </summary>
    public sealed class MapView : MonoBehaviour
    {
        public const float RoadWidth = 0.9f;
        private const float ChevronSpacing = 1.6f;

        private readonly List<Transform> _pads = new List<Transform>();

        public IReadOnlyList<Transform> Pads => _pads;

        public void Build(Battle battle, GridSpace space, PlaceholderArt art)
        {
            var stage = battle.Stage;
            BuildGround(stage, space, art);
            BuildRoads(battle, space, art);
            BuildMarkers(battle, space, art);

            foreach (var slot in battle.Slots)
            {
                _pads.Add(art.BuildSlotPad(transform, space.ToWorld(slot.X, slot.Y)));
            }

            BuildDecor(battle, space, art);

            var frame = art.Materials.Lit(new Color(0.18f, 0.2f, 0.16f));
            art.Part(transform, MeshLibrary.Cube, frame, new Vector3(0f, -0.08f, 0f), new Vector3(stage.Width + 1f, 0.06f, stage.Height + 1f), Vector3.zero);
        }

        private void BuildGround(StageDef stage, GridSpace space, PlaceholderArt art)
        {
            var light = new List<CombineInstance>();
            var dark = new List<CombineInstance>();
            for (var y = 0; y < stage.Height; y++)
            {
                for (var x = 0; x < stage.Width; x++)
                {
                    var center = space.ToWorld(x + 0.5f, y + 0.5f);
                    var instance = new CombineInstance
                    {
                        mesh = MeshLibrary.Cube,
                        transform = Matrix4x4.TRS(center + new Vector3(0f, -0.05f, 0f), Quaternion.identity, new Vector3(0.98f, 0.1f, 0.98f)),
                    };
                    ((x + y) % 2 == 0 ? light : dark).Add(instance);
                }
            }

            AddMerged("Ground A", light, art.Materials.Lit(new Color(0.36f, 0.43f, 0.27f)));
            AddMerged("Ground B", dark, art.Materials.Lit(new Color(0.32f, 0.39f, 0.24f)));
        }

        private void BuildRoads(Battle battle, GridSpace space, PlaceholderArt art)
        {
            var road = new List<CombineInstance>();
            var chevrons = new List<CombineInstance>();
            foreach (var path in battle.Paths)
            {
                for (var i = 0; i < path.PointCount; i++)
                {
                    var p = space.ToWorld(path.Point(i), 0.012f);
                    road.Add(new CombineInstance
                    {
                        mesh = MeshLibrary.Cylinder,
                        transform = Matrix4x4.TRS(p, Quaternion.identity, new Vector3(RoadWidth, 0.012f, RoadWidth)),
                    });
                    if (i == 0)
                    {
                        continue;
                    }

                    var a = space.ToWorld(path.Point(i - 1), 0.012f);
                    var delta = p - a;
                    var length = delta.magnitude;
                    road.Add(new CombineInstance
                    {
                        mesh = MeshLibrary.Cube,
                        transform = Matrix4x4.TRS((a + p) * 0.5f, Quaternion.LookRotation(delta / length), new Vector3(RoadWidth, 0.024f, length)),
                    });
                }

                for (var d = ChevronSpacing * 0.5f; d < path.Length - 0.3f; d += ChevronSpacing)
                {
                    path.Sample(d, out var x, out var y, out var dx, out var dy);
                    var center = space.ToWorld(x, y, 0.03f);
                    var rotation = Quaternion.LookRotation(new Vector3(dx, 0f, dy));
                    chevrons.Add(Chevron(center, rotation, 1f));
                    chevrons.Add(Chevron(center, rotation, -1f));
                }
            }

            AddMerged("Road", road, art.Materials.Lit(new Color(0.62f, 0.52f, 0.34f)));
            AddMerged("Road Arrows", chevrons, art.Materials.Unlit(new Color(0.9f, 0.82f, 0.55f)));
        }

        private static CombineInstance Chevron(Vector3 center, Quaternion heading, float side)
        {
            // Two short bars forming a ">" that points along the road.
            return new CombineInstance
            {
                mesh = MeshLibrary.Cube,
                transform = Matrix4x4.TRS(
                    center + heading * new Vector3(side * 0.1f, 0f, 0f),
                    heading * Quaternion.Euler(0f, -side * 45f, 0f),
                    new Vector3(0.06f, 0.012f, 0.28f)),
            };
        }

        private void BuildMarkers(Battle battle, GridSpace space, PlaceholderArt art)
        {
            foreach (var path in battle.Paths)
            {
                art.BuildSpawn(transform, space.ToWorld(path.Start), HeadingOf(path, 0f));
                art.BuildBase(transform, space.ToWorld(path.End), HeadingOf(path, path.Length));
            }
        }

        private static float HeadingOf(EnemyPath path, float distance)
        {
            path.Sample(distance, out _, out _, out var dx, out var dy);
            return Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;
        }

        private void BuildDecor(Battle battle, GridSpace space, PlaceholderArt art)
        {
            var stage = battle.Stage;
            for (var y = 0; y < stage.Height; y++)
            {
                for (var x = 0; x < stage.Width; x++)
                {
                    var seed = (x + 1) * 73856093 ^ (y + 1) * 19349663 ^ stage.Name.Length * 83492791;
                    if (((seed >> 3) & 0xFF) > 38)
                    {
                        continue;
                    }

                    var jitterX = ((seed >> 11) & 0xFF) / 255f * 0.4f - 0.2f;
                    var jitterY = ((seed >> 19) & 0xFF) / 255f * 0.4f - 0.2f;
                    var point = new Vec2(x + 0.5f + jitterX, y + 0.5f + jitterY);
                    if (!IsClear(battle, point))
                    {
                        continue;
                    }

                    art.BuildRock(transform, seed, space.ToWorld(point), 0.55f + ((seed >> 5) & 0x7) * 0.05f);
                }
            }
        }

        private static bool IsClear(Battle battle, Vec2 point)
        {
            foreach (var path in battle.Paths)
            {
                if (path.DistanceTo(point) < 1.15f)
                {
                    return false;
                }
            }

            foreach (var slot in battle.Slots)
            {
                if (Vec2.Distance(new Vec2(slot.X, slot.Y), point) < 1.0f)
                {
                    return false;
                }
            }

            return true;
        }

        private void AddMerged(string objectName, List<CombineInstance> parts, Material material)
        {
            if (parts.Count == 0)
            {
                return;
            }

            var mesh = new Mesh { name = objectName, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
