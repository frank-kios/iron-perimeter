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

    [CreateAssetMenu(menuName = "Iron Perimeter/Level Data")]
    public sealed class LevelData : ScriptableObject
    {
        public string levelName;

        [Tooltip("ASCII rows, first row = top of the screen. . empty, # rock, S spawn, B base.")]
        public string[] rows;

        public int startGold;
        public int startLives;
        public float interWaveDelay;
        public List<WaveData> waves = new List<WaveData>();

        public LevelDef ToLevelDef()
        {
            var defs = new WaveDef[waves.Count];
            for (var i = 0; i < defs.Length; i++)
            {
                var groups = new WaveGroup[waves[i].groups.Count];
                for (var g = 0; g < groups.Length; g++)
                {
                    var src = waves[i].groups[g];
                    groups[g] = new WaveGroup(src.kind, src.count, src.interval, src.delay, src.spawnIndex);
                }

                defs[i] = new WaveDef(groups, waves[i].clearBonus);
            }

            return new LevelDef(levelName, rows, startGold, startLives, interWaveDelay, defs);
        }

        public static LevelData FromLevelDef(LevelDef def)
        {
            var data = CreateInstance<LevelData>();
            data.name = def.Name;
            data.levelName = def.Name;
            data.rows = def.Rows;
            data.startGold = def.StartGold;
            data.startLives = def.StartLives;
            data.interWaveDelay = def.InterWaveDelay;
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
