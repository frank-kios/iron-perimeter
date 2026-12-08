using System;
using System.Collections.Generic;

namespace IronPerimeter.Core
{
    /// <summary>
    /// Reference campaign. The ScriptableObject assets under Assets/Game/Data/Stages are generated from this
    /// (tools/gen-data), so tests and the headless balance bot exercise exactly the shipped stages.
    /// </summary>
    public static class StageLibrary
    {
        public static StageDef[] CreateDefaults()
        {
            return new[]
            {
                Stage(
                    "Outpost Alpha",
                    9,
                    12,
                    new[]
                    {
                        new[] { V(1f, 11f), V(1f, 9f), V(7f, 9f), V(7f, 6f), V(1f, 6f), V(1f, 3f), V(5f, 3f), V(5f, 0f) },
                    },
                    new[]
                    {
                        V(3.5f, 4.5f),
                        V(4.5f, 7.5f),
                        V(1f, 8f),
                        V(2.5f, 1.5f),
                        V(2.5f, 7.5f),
                        V(2f, 4.5f),
                        V(6f, 7.5f),
                    },
                    180,
                    1f,
                    6),
                Stage(
                    "River Bend",
                    9,
                    13,
                    new[]
                    {
                        new[] { V(4f, 12f), V(4f, 11f), V(7f, 9.5f), V(7f, 8f), V(1f, 6f), V(1f, 4f), V(7f, 2.5f), V(7f, 1f), V(4f, 0f) },
                    },
                    new[]
                    {
                        V(3.5f, 5f),
                        V(4.5f, 9.5f),
                        V(4.5f, 2f),
                        V(2f, 5f),
                        V(5f, 5.5f),
                        V(3.5f, 8.5f),
                        V(3f, 2f),
                    },
                    190,
                    1.2f,
                    7),
                Stage(
                    "Twin Roads",
                    11,
                    13,
                    new[]
                    {
                        new[] { V(1f, 12f), V(1f, 8f), V(5f, 5.5f), V(5f, 4f), V(1.5f, 3f), V(1.5f, 1f), V(5f, 0f) },
                        new[] { V(9f, 12f), V(9f, 8f), V(5f, 5.5f), V(5f, 4f), V(1.5f, 3f), V(1.5f, 1f), V(5f, 0f) },
                    },
                    new[]
                    {
                        V(4f, 2.5f),
                        V(5f, 7f),
                        V(2.5f, 9.5f),
                        V(7.5f, 9.5f),
                        V(2.5f, 2f),
                        V(2.5f, 4.5f),
                        V(5f, 1.5f),
                        V(6f, 4.5f),
                    },
                    210,
                    1.35f,
                    8),
                Stage(
                    "Spiral Siege",
                    11,
                    11,
                    new[]
                    {
                        new[] { V(0f, 10f), V(10f, 10f), V(10f, 0f), V(2f, 0f), V(2f, 8f), V(8f, 8f), V(8f, 2f), V(4f, 2f), V(4f, 6f), V(6f, 6f) },
                    },
                    new[]
                    {
                        V(3f, 2.5f),
                        V(7.5f, 9f),
                        V(9f, 2.5f),
                        V(2f, 9f),
                        V(6.5f, 4.5f),
                        V(4.5f, 1f),
                        V(9f, 7.5f),
                        V(3f, 5.5f),
                    },
                    230,
                    2.3f,
                    8),
                Stage(
                    "Hairpin Pass",
                    9,
                    14,
                    new[]
                    {
                        new[] { V(1f, 13f), V(1f, 12f), V(7f, 12f), V(7f, 10f), V(1f, 10f), V(1f, 8f), V(7f, 8f), V(7f, 6f), V(1f, 6f), V(1f, 4f), V(7f, 4f), V(7f, 2f), V(4f, 2f), V(4f, 0f) },
                    },
                    new[]
                    {
                        V(3.5f, 9f),
                        V(3.5f, 5f),
                        V(4.5f, 11f),
                        V(4.5f, 3f),
                        V(4.5f, 7f),
                        V(3f, 11f),
                        V(2.5f, 7f),
                    },
                    250,
                    1.9f,
                    9),
                Stage(
                    "Last Stand",
                    11,
                    14,
                    new[]
                    {
                        new[] { V(1f, 13f), V(1f, 10f), V(9f, 6f), V(9f, 3f), V(5f, 2f), V(5f, 0f) },
                        new[] { V(9f, 13f), V(9f, 10f), V(1f, 6f), V(1f, 3f), V(5f, 2f), V(5f, 0f) },
                    },
                    new[]
                    {
                        V(2.5f, 8f),
                        V(6.5f, 4f),
                        V(8.5f, 8.5f),
                        V(2.5f, 1.5f),
                        V(2.5f, 10.5f),
                        V(7.5f, 10.5f),
                        V(3.5f, 4f),
                        V(4.5f, 6.5f),
                        V(4.5f, 9.5f),
                    },
                    340,
                    2.1f,
                    10),
            };
        }

        private static Vec2 V(float x, float y) => new Vec2(x, y);

        private static StageDef Stage(
            string name,
            int width,
            int height,
            Vec2[][] paths,
            Vec2[] slots,
            int startGold,
            float hpScale,
            int waveCount)
        {
            return new StageDef(name, width, height, paths, slots, startGold, 20, 16f, hpScale, BuildWaves(waveCount, paths.Length));
        }

        /// <summary>
        /// Wave ramp shared by all stages: infantry every wave, jeeps from wave 3, APCs from wave 5, bigger and faster
        /// towards the end. With several paths each group is split evenly across them, one path after the other.
        /// </summary>
        private static WaveDef[] BuildWaves(int count, int pathCount)
        {
            var waves = new WaveDef[count];
            for (var w = 0; w < count; w++)
            {
                var t = count > 1 ? w / (float)(count - 1) : 1f;
                var groups = new List<WaveGroup>();
                AddGroup(groups, EnemyKind.Infantry, (int)Math.Round(7 + 9 * t), 0.95f - 0.4f * t, 0f, pathCount);
                if (w >= 2)
                {
                    AddGroup(groups, EnemyKind.Jeep, (int)Math.Round(3 + 6 * t), 0.8f - 0.2f * t, 3f, pathCount);
                }

                if (w >= 4 && (w % 2 == 0 || w == count - 1))
                {
                    AddGroup(groups, EnemyKind.Apc, 1 + (int)Math.Round(3 * t), 3.0f - 0.7f * t, 2f, pathCount);
                }

                waves[w] = new WaveDef(groups.ToArray(), w == count - 1 ? 0 : 15 + 5 * w);
            }

            return waves;
        }

        private static void AddGroup(List<WaveGroup> groups, EnemyKind kind, int total, float interval, float delay, int pathCount)
        {
            var remaining = total;
            for (var p = 0; p < pathCount; p++)
            {
                var share = p == pathCount - 1 ? remaining : (total + pathCount - 1) / pathCount;
                share = Math.Min(share, remaining);
                remaining -= share;
                if (share > 0)
                {
                    groups.Add(new WaveGroup(kind, share, interval, p == 0 ? delay : 0.5f, p));
                }
            }
        }
    }
}
