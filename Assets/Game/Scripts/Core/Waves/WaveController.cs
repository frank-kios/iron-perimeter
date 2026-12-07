using System.Collections.Generic;

namespace IronPerimeter.Core
{
    public enum WaveState
    {
        Idle = 0,
        Countdown = 1,
        Spawning = 2,
        WaitingClear = 3,
        Completed = 4,
    }

    public readonly struct SpawnRequest
    {
        public readonly EnemyKind Kind;
        public readonly int SpawnIndex;
        public readonly int WaveIndex;

        public SpawnRequest(EnemyKind kind, int spawnIndex, int waveIndex)
        {
            Kind = kind;
            SpawnIndex = spawnIndex;
            WaveIndex = waveIndex;
        }
    }

    /// <summary>
    /// Idle -> Countdown -> Spawning -> (Countdown | WaitingClear) -> Completed.
    /// The player starts wave 1 from Idle; afterwards a countdown runs between waves and can be skipped (early call).
    /// </summary>
    public sealed class WaveController
    {
        private sealed class Run
        {
            public int WaveIndex;
            public WaveDef Def;
            public int Group;
            public int SpawnedInGroup;
            public float Timer;
        }

        private readonly WaveDef[] _waves;
        private readonly float _interWaveDelay;
        private readonly List<Run> _runs = new List<Run>(4);
        private readonly bool[] _spawningDone;
        private int _next;

        public WaveController(WaveDef[] waves, float interWaveDelay)
        {
            _waves = waves;
            _interWaveDelay = interWaveDelay;
            _spawningDone = new bool[waves.Length];
            State = waves.Length == 0 ? WaveState.Completed : WaveState.Idle;
        }

        public WaveState State { get; private set; }

        public int WaveCount => _waves.Length;

        /// <summary>Number of waves started so far (1-based number of the wave currently/last running).</summary>
        public int WavesStarted => _next;

        public float CountdownRemaining { get; private set; }

        public bool CanStartNext => _next < _waves.Length && (State == WaveState.Idle || State == WaveState.Countdown);

        public WaveDef WaveDef(int index) => _waves[index];

        public bool IsSpawningDone(int waveIndex) => _spawningDone[waveIndex];

        /// <summary>Starts the next wave now. Returns false if not allowed in the current state.</summary>
        public bool StartNext()
        {
            if (!CanStartNext)
            {
                return false;
            }

            var def = _waves[_next];
            _runs.Add(new Run
            {
                WaveIndex = _next,
                Def = def,
                Group = 0,
                SpawnedInGroup = 0,
                Timer = def.Groups.Length > 0 ? def.Groups[0].Delay : 0f,
            });
            _next++;
            CountdownRemaining = 0f;
            State = WaveState.Spawning;
            return true;
        }

        /// <param name="aliveEnemies">Enemies on the field before this tick's spawns are applied.</param>
        /// <param name="spawns">Receives this tick's spawn requests (caller clears it before each tick).</param>
        public void Tick(float dt, int aliveEnemies, List<SpawnRequest> spawns)
        {
            for (var r = _runs.Count - 1; r >= 0; r--)
            {
                var run = _runs[r];
                run.Timer -= dt;
                while (run.Group < run.Def.Groups.Length && run.Timer <= 0f)
                {
                    var group = run.Def.Groups[run.Group];
                    if (run.SpawnedInGroup < group.Count)
                    {
                        spawns.Add(new SpawnRequest(group.Kind, group.SpawnIndex, run.WaveIndex));
                        run.SpawnedInGroup++;
                        run.Timer += group.Interval;
                    }

                    if (run.SpawnedInGroup >= group.Count)
                    {
                        run.Group++;
                        run.SpawnedInGroup = 0;
                        if (run.Group < run.Def.Groups.Length)
                        {
                            run.Timer = run.Def.Groups[run.Group].Delay;
                        }
                    }
                }

                if (run.Group >= run.Def.Groups.Length)
                {
                    _spawningDone[run.WaveIndex] = true;
                    _runs.RemoveAt(r);
                }
            }

            if (_runs.Count == 0 && State == WaveState.Spawning)
            {
                if (_next < _waves.Length)
                {
                    State = WaveState.Countdown;
                    CountdownRemaining = _interWaveDelay;
                }
                else
                {
                    State = WaveState.WaitingClear;
                }
            }

            if (State == WaveState.Countdown)
            {
                CountdownRemaining -= dt;
                if (CountdownRemaining <= 0f)
                {
                    StartNext();
                }
            }

            if (State == WaveState.WaitingClear && aliveEnemies + spawns.Count == 0)
            {
                State = WaveState.Completed;
            }
        }
    }
}
