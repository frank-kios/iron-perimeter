using System;

namespace IronPerimeter.Core
{
    /// <summary>All tunable enemy/tower numbers. <see cref="CreateDefault"/> is the reference used by tests and the headless sim.</summary>
    public sealed class BalanceData
    {
        private readonly EnemyStats[] _enemies;
        private readonly TowerStats[,] _towers;

        /// <param name="towers">Every level of every tower kind; levels of a kind must be 1..n without gaps.</param>
        /// <param name="sellRefundRate">Share of the invested gold returned when selling or swapping a tower.</param>
        public BalanceData(EnemyStats[] enemies, TowerStats[] towers, float sellRefundRate)
        {
            _enemies = new EnemyStats[Enum.GetValues(typeof(EnemyKind)).Length];
            for (var i = 0; i < enemies.Length; i++)
            {
                _enemies[(int)enemies[i].Kind] = enemies[i];
            }

            var kinds = Enum.GetValues(typeof(TowerKind)).Length;
            var maxLevel = 1;
            for (var i = 0; i < towers.Length; i++)
            {
                maxLevel = Math.Max(maxLevel, towers[i].Level);
            }

            MaxLevel = maxLevel;
            _towers = new TowerStats[kinds, maxLevel];
            for (var i = 0; i < towers.Length; i++)
            {
                _towers[(int)towers[i].Kind, towers[i].Level - 1] = towers[i];
            }

            SellRefundRate = sellRefundRate;
        }

        public float SellRefundRate { get; }

        /// <summary>Highest tower level (the same for every kind).</summary>
        public int MaxLevel { get; }

        public EnemyStats Enemy(EnemyKind kind) => _enemies[(int)kind];

        public TowerStats Tower(TowerKind kind, int level = 1) => _towers[(int)kind, level - 1];

        /// <summary>Price of moving a tower from <paramref name="level"/> to the next one, or -1 at the top level.</summary>
        public int UpgradeCost(TowerKind kind, int level) => level >= MaxLevel ? -1 : Tower(kind, level + 1).Cost;

        /// <summary>Gold returned for selling or swapping a tower that has had <paramref name="invested"/> gold spent on it.</summary>
        public int SellValue(int invested) => (int)Math.Floor(invested * SellRefundRate);

        public static BalanceData CreateDefault()
        {
            return new BalanceData(
                new[]
                {
                    new EnemyStats(EnemyKind.Infantry, 120f, 1.1f, ArmorClass.Light, 8, 1),
                    new EnemyStats(EnemyKind.Jeep, 75f, 2.4f, ArmorClass.Medium, 10, 1),
                    new EnemyStats(EnemyKind.Apc, 800f, 0.75f, ArmorClass.Heavy, 35, 2),
                },
                new[]
                {
                    new TowerStats(TowerKind.MachineGun, 1, 60, 2.8f, 0f, 0.18f, 7f, DamageType.Bullet, 0f, 0f),
                    new TowerStats(TowerKind.MachineGun, 2, 50, 3.0f, 0f, 0.17f, 10f, DamageType.Bullet, 0f, 0f),
                    new TowerStats(TowerKind.MachineGun, 3, 90, 3.3f, 0f, 0.15f, 15f, DamageType.Bullet, 0f, 0f),
                    new TowerStats(TowerKind.Sniper, 1, 120, 6.0f, 0f, 1.5f, 85f, DamageType.Piercing, 0f, 0f),
                    new TowerStats(TowerKind.Sniper, 2, 100, 6.6f, 0f, 1.4f, 130f, DamageType.Piercing, 0f, 0f),
                    new TowerStats(TowerKind.Sniper, 3, 180, 7.4f, 0f, 1.25f, 210f, DamageType.Piercing, 0f, 0f),
                    new TowerStats(TowerKind.Mortar, 1, 140, 5.0f, 1.5f, 2.2f, 55f, DamageType.Explosive, 1.1f, 6f),
                    new TowerStats(TowerKind.Mortar, 2, 110, 5.5f, 1.5f, 2.1f, 85f, DamageType.Explosive, 1.25f, 6f),
                    new TowerStats(TowerKind.Mortar, 3, 200, 6.0f, 1.5f, 1.9f, 135f, DamageType.Explosive, 1.45f, 6f),
                },
                0.7f);
        }
    }
}
