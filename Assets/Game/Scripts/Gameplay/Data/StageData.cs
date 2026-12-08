using System;
using System.Collections.Generic;
using IronPerimeter.Core;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    [Serializable]
    public sealed class WaveGroupData
    {
        public EnemyKind kind;
        public int count;
        public float interval;
        public float delay;
        public int spawnIndex;
    }

    [Serializable]
    public sealed class WaveData
    {
        public int clearBonus;
        public List<WaveGroupData> groups = new List<WaveGroupData>();
    }

    [Serializable]
    public sealed class PathData
    {
        [Tooltip("Waypoints in map units, spawn first, base last. x to the right, y up the screen.")]
        public Vector2[] points;
    }

    /// <summary>One campaign stage: map size, fixed enemy path(s), tower build slots, resources and waves.</summary>
    [CreateAssetMenu(menuName = "Iron Perimeter/Stage Data")]
    public sealed class StageData : ScriptableObject
    {
        public string stageName;
        public int width = 10;
        public int height = 12;
        public PathData[] paths;
        public Vector2[] slots;
        public int startGold;
        public int startLives;
        public float interWaveDelay;
        public float enemyHpScale = 1f;
        public List<WaveData> waves = new List<WaveData>();

        public StageDef ToStageDef()
        {
            var pathDefs = new Vec2[paths.Length][];
            for (var i = 0; i < paths.Length; i++)
            {
                pathDefs[i] = new Vec2[paths[i].points.Length];
                for (var p = 0; p < pathDefs[i].Length; p++)
                {
                    pathDefs[i][p] = new Vec2(paths[i].points[p].x, paths[i].points[p].y);
                }
            }

            var slotDefs = new Vec2[slots.Length];
            for (var i = 0; i < slotDefs.Length; i++)
            {
                slotDefs[i] = new Vec2(slots[i].x, slots[i].y);
            }

            var waveDefs = new WaveDef[waves.Count];
            for (var i = 0; i < waveDefs.Length; i++)
            {
                var groups = new WaveGroup[waves[i].groups.Count];
                for (var g = 0; g < groups.Length; g++)
                {
                    var src = waves[i].groups[g];
                    groups[g] = new WaveGroup(src.kind, src.count, src.interval, src.delay, src.spawnIndex);
                }

                waveDefs[i] = new WaveDef(groups, waves[i].clearBonus);
            }

            return new StageDef(stageName, width, height, pathDefs, slotDefs, startGold, startLives, interWaveDelay, enemyHpScale, waveDefs);
        }

        public static StageData FromStageDef(StageDef def)
        {
            var data = CreateInstance<StageData>();
            data.name = def.Name;
            data.stageName = def.Name;
            data.width = def.Width;
            data.height = def.Height;
            data.startGold = def.StartGold;
            data.startLives = def.StartLives;
            data.interWaveDelay = def.InterWaveDelay;
            data.enemyHpScale = def.EnemyHpScale;
            data.paths = new PathData[def.Paths.Length];
            for (var i = 0; i < def.Paths.Length; i++)
            {
                var points = new Vector2[def.Paths[i].Length];
                for (var p = 0; p < points.Length; p++)
                {
                    points[p] = new Vector2(def.Paths[i][p].X, def.Paths[i][p].Y);
                }

                data.paths[i] = new PathData { points = points };
            }

            data.slots = new Vector2[def.Slots.Length];
            for (var i = 0; i < data.slots.Length; i++)
            {
                data.slots[i] = new Vector2(def.Slots[i].X, def.Slots[i].Y);
            }

            foreach (var wave in def.Waves)
            {
                var entry = new WaveData { clearBonus = wave.ClearBonus };
                foreach (var g in wave.Groups)
                {
                    entry.groups.Add(new WaveGroupData
                    {
                        kind = g.Kind,
                        count = g.Count,
                        interval = g.Interval,
                        delay = g.Delay,
                        spawnIndex = g.SpawnIndex,
                    });
                }

                data.waves.Add(entry);
            }

            return data;
        }
    }
}
