using System;
using System.Collections.Generic;

namespace IronPerimeter.Core
{
    public readonly struct WaveGroup
    {
        public readonly EnemyKind Kind;
        public readonly int Count;
        public readonly float Interval;
        public readonly float Delay;
        /// <summary>Index into <see cref="StageDef.Paths"/>.</summary>
        public readonly int SpawnIndex;

        public WaveGroup(EnemyKind kind, int count, float interval, float delay, int spawnIndex)
        {
            Kind = kind;
            Count = count;
            Interval = interval;
            Delay = delay;
            SpawnIndex = spawnIndex;
        }
    }

    public sealed class WaveDef
    {
        public readonly WaveGroup[] Groups;
        public readonly int ClearBonus;

        public WaveDef(WaveGroup[] groups, int clearBonus)
        {
            Groups = groups;
            ClearBonus = clearBonus;
        }
    }

    /// <summary>
    /// One campaign stage: a fixed map size, one or more fixed enemy paths (waypoints), fixed tower build slots,
    /// starting resources and the wave list. Enemy hit points are multiplied by <see cref="EnemyHpScale"/> so later
    /// stages are tougher without needing new enemy types.
    /// </summary>
    public sealed class StageDef
    {
        public const float MinSlotDistanceFromPath = 0.9f;
        public const float MinSlotSpacing = 1.1f;

        public readonly string Name;
        public readonly int Width;
        public readonly int Height;
        public readonly Vec2[][] Paths;
        public readonly Vec2[] Slots;
        public readonly int StartGold;
        public readonly int StartLives;
        public readonly float InterWaveDelay;
        public readonly float EnemyHpScale;
        public readonly WaveDef[] Waves;

        public StageDef(
            string name,
            int width,
            int height,
            Vec2[][] paths,
            Vec2[] slots,
            int startGold,
            int startLives,
            float interWaveDelay,
            float enemyHpScale,
            WaveDef[] waves)
        {
            Name = name;
            Width = width;
            Height = height;
            Paths = paths;
            Slots = slots;
            StartGold = startGold;
            StartLives = startLives;
            InterWaveDelay = interWaveDelay;
            EnemyHpScale = enemyHpScale;
            Waves = waves;
        }

        public int WaveCount => Waves.Length;

        /// <summary>Human-readable authoring problems; empty when the stage is playable.</summary>
        public List<string> Validate()
        {
            var problems = new List<string>();
            if (Width <= 0 || Height <= 0)
            {
                problems.Add("map size must be positive");
            }

            if (Paths == null || Paths.Length == 0)
            {
                problems.Add("needs at least one enemy path");
                return problems;
            }

            var built = new EnemyPath[Paths.Length];
            for (var p = 0; p < Paths.Length; p++)
            {
                try
                {
                    built[p] = new EnemyPath(Paths[p]);
                }
                catch (ArgumentException e)
                {
                    problems.Add("path " + p + ": " + e.Message);
                    return problems;
                }

                for (var i = 0; i < Paths[p].Length; i++)
                {
                    if (!InsideMap(Paths[p][i], 0.01f))
                    {
                        problems.Add("path " + p + " waypoint " + i + " " + Paths[p][i] + " is outside the map");
                    }
                }
            }

            if (Slots == null || Slots.Length == 0)
            {
                problems.Add("needs at least one tower slot");
                return problems;
            }

            for (var s = 0; s < Slots.Length; s++)
            {
                if (!InsideMap(Slots[s], 0.01f))
                {
                    problems.Add("slot " + s + " " + Slots[s] + " is outside the map");
                }

                for (var p = 0; p < built.Length; p++)
                {
                    var distance = built[p].DistanceTo(Slots[s]);
                    if (distance < MinSlotDistanceFromPath)
                    {
                        problems.Add("slot " + s + " " + Slots[s] + " sits on path " + p + " (distance " + distance.ToString("0.00") + ")");
                    }
                }

                for (var t = s + 1; t < Slots.Length; t++)
                {
                    if (Vec2.Distance(Slots[s], Slots[t]) < MinSlotSpacing)
                    {
                        problems.Add("slots " + s + " and " + t + " overlap");
                    }
                }
            }

            if (StartLives <= 0)
            {
                problems.Add("start lives must be positive");
            }

            if (Waves == null || Waves.Length == 0)
            {
                problems.Add("needs at least one wave");
                return problems;
            }

            for (var w = 0; w < Waves.Length; w++)
            {
                foreach (var group in Waves[w].Groups)
                {
                    if (group.SpawnIndex < 0 || group.SpawnIndex >= Paths.Length)
                    {
                        problems.Add("wave " + w + " uses missing path " + group.SpawnIndex);
                    }
                }
            }

            return problems;
        }

        private bool InsideMap(Vec2 p, float tolerance) =>
            p.X >= -tolerance && p.Y >= -tolerance && p.X <= Width - 1 + tolerance && p.Y <= Height - 1 + tolerance;
    }
}
