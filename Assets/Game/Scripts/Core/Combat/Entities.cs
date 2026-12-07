namespace IronPerimeter.Core
{
    public sealed class Enemy
    {
        public int Id;
        public int WaveIndex;
        public EnemyStats Stats;
        public float Hp;
        public float X;
        public float Y;
        /// <summary>Last cell centre the enemy reached.</summary>
        public GridCoord Cell;
        /// <summary>Cell centre the enemy is walking towards (equals Cell while idle at the base).</summary>
        public GridCoord Target;
        public bool Alive;
    }

    public sealed class Tower
    {
        public int Id;
        public TowerStats Stats;
        public GridCoord Cell;
        public float Cooldown;
        public TargetMode Mode;
        public int Invested;
    }

    public struct Shell
    {
        public int TowerId;
        public float ImpactX;
        public float ImpactY;
        public float TimeLeft;
        public float Damage;
        public DamageType DamageType;
        public float Splash;
    }

    public enum BattleEventType
    {
        TowerBuilt,
        TowerSold,
        WaveStarted,
        WaveCleared,
        EnemySpawned,
        EnemyKilled,
        EnemyLeaked,
        TowerFired,
        ShellLaunched,
        ShellImpact,
        Won,
        Lost,
    }

    /// <summary>Plain-data notification for views/VFX/audio. Field meaning depends on <see cref="Type"/>.</summary>
    public struct BattleEvent
    {
        public BattleEventType Type;
        public int Id;
        public int Other;
        public float X;
        public float Y;
        public float X2;
        public float Y2;
    }
}
