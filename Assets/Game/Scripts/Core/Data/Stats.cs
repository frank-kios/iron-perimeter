namespace IronPerimeter.Core
{
    /// <summary>Static enemy stats. Distances are in map units, time in seconds.</summary>
    public readonly struct EnemyStats
    {
        public readonly EnemyKind Kind;
        public readonly float MaxHp;
        public readonly float Speed;
        public readonly ArmorClass Armor;
        public readonly int Reward;
        public readonly int LeakDamage;

        public EnemyStats(EnemyKind kind, float maxHp, float speed, ArmorClass armor, int reward, int leakDamage)
        {
            Kind = kind;
            MaxHp = maxHp;
            Speed = speed;
            Armor = armor;
            Reward = reward;
            LeakDamage = leakDamage;
        }
    }

    /// <summary>
    /// Stats of one tower at one level (1-based). <see cref="Cost"/> is what the player pays to reach this level:
    /// the build price at level 1, the upgrade price from the previous level above that.
    /// </summary>
    public readonly struct TowerStats
    {
        public readonly TowerKind Kind;
        public readonly int Level;
        public readonly int Cost;
        public readonly float Range;
        public readonly float MinRange;
        public readonly float FireInterval;
        public readonly float Damage;
        public readonly DamageType DamageType;
        public readonly float SplashRadius;
        public readonly float ProjectileSpeed;

        public TowerStats(
            TowerKind kind,
            int level,
            int cost,
            float range,
            float minRange,
            float fireInterval,
            float damage,
            DamageType damageType,
            float splashRadius,
            float projectileSpeed)
        {
            Kind = kind;
            Level = level;
            Cost = cost;
            Range = range;
            MinRange = minRange;
            FireInterval = fireInterval;
            Damage = damage;
            DamageType = damageType;
            SplashRadius = splashRadius;
            ProjectileSpeed = projectileSpeed;
        }

        public bool CanShoot => Damage > 0f && FireInterval > 0f && Range > 0f;

        public float DamagePerSecond => CanShoot ? Damage / FireInterval : 0f;

        /// <summary>True for projectiles that travel (mortar shells); false for instant hits.</summary>
        public bool IsLobbed => ProjectileSpeed > 0f;
    }
}
