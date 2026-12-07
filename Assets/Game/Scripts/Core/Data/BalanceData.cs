using System;

namespace IronPerimeter.Core
{
    /// <summary>All tunable enemy/tower numbers. <see cref="CreateDefault"/> is the reference used by tests and the headless sim.</summary>
    public sealed class BalanceData
    {
        private readonly EnemyStats[] _enemies;
        private readonly TowerStats[] _towers;

        public BalanceData(EnemyStats[] enemies, TowerStats[] towers, float sellRefundRate)
        {
            _enemies = new EnemyStats[Enum.GetValues(typeof(EnemyKind)).Length];
            _towers = new TowerStats[Enum.GetValues(typeof(TowerKind)).Length];
            for (var i = 0; i < enemies.Length; i++)
            {
                _enemies[(int)enemies[i].Kind] = enemies[i];
            }

            for (var i = 0; i < towers.Length; i++)
            {
                _towers[(int)towers[i].Kind] = towers[i];
            }

            SellRefundRate = sellRefundRate;
        }

        public float SellRefundRate { get; }

        public EnemyStats Enemy(EnemyKind kind) => _enemies[(int)kind];

        public TowerStats Tower(TowerKind kind) => _towers[(int)kind];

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
                    new TowerStats(TowerKind.MachineGun, 60, 2.8f, 0f, 0.18f, 7f, DamageType.Bullet, 0f, 0f),
                    new TowerStats(TowerKind.Sniper, 120, 6.0f, 0f, 1.5f, 85f, DamageType.Piercing, 0f, 0f),
                    new TowerStats(TowerKind.Mortar, 140, 5.0f, 1.5f, 2.2f, 55f, DamageType.Explosive, 1.1f, 6f),
                    new TowerStats(TowerKind.Wall, 10, 0f, 0f, 0f, 0f, DamageType.Bullet, 0f, 0f),
                },
                0.7f);
        }
    }
}
