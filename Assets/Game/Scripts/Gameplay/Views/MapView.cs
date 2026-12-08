using System.Collections.Generic;
using IronPerimeter.Core;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>
    /// Static board of one stage, drawn as a flat top-down 2D map: checkerboard ground, the enemy road (with outline and
    /// direction arrows), spawn and base markers, build-slot pads and flat decoration. Everything is merged into one
    /// unlit, shadow-less mesh per colour; there is no terrain relief. Towers and enemies are the only 3D objects.
    /// </summary>
    public sealed class MapView : MonoBehaviour
    {
        public const float RoadWidth = 0.9f;
        public const float PadRadius = 0.46f;

        private const float ChevronSpacing = 1.6f;

        // Layer heights only decide which flat shape is drawn on top of which.
        private const float YFrame = -0.04f;
        private const float YGround = 0f;
        private const float YRoadOutline = 0.02f;
        private const float YRoad = 0.03f;
        private const float YDecor = 0.035f;
        private const float YChevron = 0.045f;
        private const float YMarker = 0.05f;
        private const float YMarkerTop = 0.06f;
        private const float YPad = 0.05f;
        private const float YPadInner = 0.06f;
        private const float YPadMark = 0.07f;

        private readonly List<KeyValuePair<Color, FlatMeshBuilder>> _layers = new List<KeyValuePair<Color, FlatMeshBuilder>>();
        private PlaceholderArt _art;
        private GridSpace _space;

        public void Build(Battle battle, GridSpace space, PlaceholderArt art)
        {
            _art = art;
            _space = space;
            var stage = battle.Stage;

            BuildGround(stage);
            BuildRoads(battle);
            BuildMarkers(battle);
            BuildPads(battle);
            BuildDecor(battle);
            Flush();
        }

        /// <summary>One builder per colour; the same colour always returns the same builder.</summary>
        private FlatMeshBuilder Layer(Color color)
        {
            foreach (var pair in _layers)
            {
                if (pair.Key == color)
                {
                    return pair.Value;
                }
            }

            var builder = new FlatMeshBuilder();
            _layers.Add(new KeyValuePair<Color, FlatMeshBuilder>(color, builder));
            return builder;
        }

        private void BuildGround(StageDef stage)
        {
            var frame = Layer(new Color(0.12f, 0.15f, 0.11f));
            frame.AddQuad(0f, 0f, stage.Width + 1f, stage.Height + 1f, 0f, YFrame);

            var light = Layer(new Color(0.36f, 0.43f, 0.27f));
            var dark = Layer(new Color(0.33f, 0.4f, 0.25f));
            for (var y = 0; y < stage.Height; y++)
            {
                for (var x = 0; x < stage.Width; x++)
                {
                    var center = _space.ToWorld(x + 0.5f, y + 0.5f);
                    ((x + y) % 2 == 0 ? light : dark).AddQuad(center.x, center.z, 1f, 1f, 0f, YGround);
                }
            }
        }

        private void BuildRoads(Battle battle)
        {
            var outline = Layer(new Color(0.34f, 0.27f, 0.16f));
            var road = Layer(new Color(0.66f, 0.55f, 0.36f));
            var arrows = Layer(new Color(0.9f, 0.82f, 0.55f));
            foreach (var path in battle.Paths)
            {
                for (var i = 0; i < path.PointCount; i++)
                {
                    var p = _space.ToWorld(path.Point(i));
                    outline.AddDisc(p.x, p.z, RoadWidth * 0.5f + 0.08f, YRoadOutline);
                    road.AddDisc(p.x, p.z, RoadWidth * 0.5f, YRoad);
                    if (i == 0)
                    {
                        continue;
                    }

                    var a = _space.ToWorld(path.Point(i - 1));
                    outline.AddSegment(a.x, a.z, p.x, p.z, RoadWidth + 0.16f, YRoadOutline);
                    road.AddSegment(a.x, a.z, p.x, p.z, RoadWidth, YRoad);
                }

                for (var d = ChevronSpacing * 0.5f; d < path.Length - 0.3f; d += ChevronSpacing)
                {
                    path.Sample(d, out var x, out var y, out var dx, out var dy);
                    var c = _space.ToWorld(x, y);
                    var yaw = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;
                    // A ">" made of two short bars angled back from the heading.
                    AddBar(arrows, c, yaw, -1f);
                    AddBar(arrows, c, yaw, 1f);
                }
            }
        }

        private static void AddBar(FlatMeshBuilder arrows, Vector3 center, float yaw, float side)
        {
            var rad = yaw * Mathf.Deg2Rad;
            var ox = Mathf.Cos(rad) * side * 0.1f;
            var oz = -Mathf.Sin(rad) * side * 0.1f;
            arrows.AddQuad(center.x + ox, center.z + oz, 0.07f, 0.3f, yaw - side * 45f, YChevron);
        }

        private void BuildMarkers(Battle battle)
        {
            var spawnDisc = Layer(new Color(0.75f, 0.2f, 0.18f));
            var gate = Layer(new Color(0.22f, 0.22f, 0.22f));
            var baseDisc = Layer(new Color(0.2f, 0.45f, 0.75f));
            var baseBlock = Layer(new Color(0.78f, 0.82f, 0.8f));
            var flag = Layer(new Color(0.95f, 0.95f, 0.95f));
            foreach (var path in battle.Paths)
            {
                var s = _space.ToWorld(path.Start);
                var sYaw = HeadingOf(path, 0f);
                var sRad = sYaw * Mathf.Deg2Rad;
                spawnDisc.AddDisc(s.x, s.z, 0.52f, YMarker);
                gate.AddQuad(s.x - Mathf.Sin(sRad) * 0.46f, s.z - Mathf.Cos(sRad) * 0.46f, 1.05f, 0.14f, sYaw, YMarkerTop);

                var b = _space.ToWorld(path.End);
                baseDisc.AddDisc(b.x, b.z, 0.58f, YMarker);
                baseBlock.AddQuad(b.x, b.z, 0.56f, 0.56f, HeadingOf(path, path.Length), YMarkerTop);
                flag.AddQuad(b.x, b.z, 0.12f, 0.34f, 0f, YMarkerTop + 0.01f);
                flag.AddQuad(b.x, b.z, 0.34f, 0.12f, 0f, YMarkerTop + 0.01f);
            }
        }

        private void BuildPads(Battle battle)
        {
            var rim = Layer(new Color(0.46f, 0.47f, 0.43f));
            var inner = Layer(new Color(0.27f, 0.29f, 0.27f));
            var mark = Layer(new Color(0.95f, 0.85f, 0.3f));
            foreach (var slot in battle.Slots)
            {
                var c = _space.ToWorld(slot.X, slot.Y);
                rim.AddDisc(c.x, c.z, PadRadius, YPad, 24);
                inner.AddDisc(c.x, c.z, PadRadius * 0.8f, YPadInner, 24);
                mark.AddQuad(c.x, c.z, 0.07f, 0.34f, 0f, YPadMark);
                mark.AddQuad(c.x, c.z, 0.34f, 0.07f, 0f, YPadMark);
            }
        }

        private void BuildDecor(Battle battle)
        {
            var stage = battle.Stage;
            var rock = Layer(new Color(0.4f, 0.4f, 0.37f));
            var rockTop = Layer(new Color(0.5f, 0.5f, 0.46f));
            var bush = Layer(new Color(0.24f, 0.33f, 0.19f));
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

                    var c = _space.ToWorld(point);
                    var size = 0.22f + ((seed >> 5) & 0x7) * 0.03f;
                    var yaw = (seed & 0xFF) / 255f * 180f;
                    if (((seed >> 27) & 1) == 0)
                    {
                        rock.AddEllipse(c.x, c.z, size * 1.2f, size, yaw, YDecor, 12);
                        rockTop.AddEllipse(c.x - 0.04f, c.z + 0.04f, size * 0.6f, size * 0.5f, yaw, YDecor + 0.005f, 12);
                    }
                    else
                    {
                        bush.AddDisc(c.x, c.z, size * 1.2f, YDecor, 14);
                    }
                }
            }
        }

        private static float HeadingOf(EnemyPath path, float distance)
        {
            path.Sample(distance, out _, out _, out var dx, out var dy);
            return Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;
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

        private void Flush()
        {
            var index = 0;
            foreach (var pair in _layers)
            {
                if (pair.Value.IsEmpty)
                {
                    continue;
                }

                var go = new GameObject("Board " + index++);
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = pair.Value.ToMesh(go.name);
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _art.Materials.Flat(pair.Key);
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            _layers.Clear();
        }
    }
}
