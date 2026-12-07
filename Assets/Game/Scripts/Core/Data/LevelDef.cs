namespace IronPerimeter.Core
{
    public readonly struct WaveGroup
    {
        public readonly EnemyKind Kind;
        public readonly int Count;
        public readonly float Interval;
        public readonly float Delay;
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

    public sealed class LevelDef
    {
        public readonly string Name;
        public readonly string[] Rows;
        public readonly int StartGold;
        public readonly int StartLives;
        public readonly float InterWaveDelay;
        public readonly WaveDef[] Waves;

        public LevelDef(string name, string[] rows, int startGold, int startLives, float interWaveDelay, WaveDef[] waves)
        {
            Name = name;
            Rows = rows;
            StartGold = startGold;
            StartLives = startLives;
            InterWaveDelay = interWaveDelay;
            Waves = waves;
        }

        /// <summary>M1 prototype map: 10 columns x 12 rows (portrait), spawn at the top, base at the bottom.</summary>
        public static LevelDef CreateOutpostAlpha()
        {
            return new LevelDef(
                "Outpost Alpha",
                new[]
                {
                    "....S.....",
                    ".##....##.",
                    ".##.##.##.",
                    "....##....",
                    "..#....#..",
                    "..........",
                    "..........",
                    "..#....#..",
                    "....##....",
                    ".##.##.##.",
                    ".##....##.",
                    "....B.....",
                },
                200,
                20,
                18f,
                new[]
                {
                    Wave(15, G(EnemyKind.Infantry, 8, 1.0f)),
                    Wave(20, G(EnemyKind.Infantry, 12, 0.8f)),
                    Wave(25, G(EnemyKind.Infantry, 8, 0.9f), G(EnemyKind.Jeep, 4, 0.7f, 4f)),
                    Wave(30, G(EnemyKind.Jeep, 10, 0.6f)),
                    Wave(40, G(EnemyKind.Apc, 2, 3.0f), G(EnemyKind.Infantry, 10, 0.7f, 2f)),
                    Wave(45, G(EnemyKind.Infantry, 16, 0.55f), G(EnemyKind.Jeep, 6, 0.6f, 5f)),
                    Wave(60, G(EnemyKind.Apc, 4, 2.5f), G(EnemyKind.Jeep, 8, 0.6f, 3f)),
                    Wave(0, G(EnemyKind.Apc, 6, 2.2f), G(EnemyKind.Infantry, 20, 0.5f, 3f)),
                });
        }

        private static WaveGroup G(EnemyKind kind, int count, float interval, float delay = 0f) =>
            new WaveGroup(kind, count, interval, delay, 0);

        private static WaveDef Wave(int clearBonus, params WaveGroup[] groups) => new WaveDef(groups, clearBonus);
    }
}
