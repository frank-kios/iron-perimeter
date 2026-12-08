namespace IronPerimeter.Core
{
    public sealed class Enemy
    {
        public int Id;
        public int WaveIndex;
        public int PathIndex;
        public EnemyStats Stats;
        public float MaxHp;
        public float Hp;
        /// <summary>Distance travelled along the path.</summary>
        public float Distance;
        public float X;
        public float Y;
        /// <summary>Unit heading along the current path segment.</summary>
        public float DirX;
        public float DirY;
        public bool Alive;
    }

    /// <summary>A fixed build pad. <see cref="Tower"/> is null while the pad is empty.</summary>
    public sealed class BuildSlot
    {
        public int Index;
        public float X;
        public float Y;
        public Tower Tower;

        public bool IsEmpty => Tower == null;
    }

    public sealed class Tower
    {
        public int Id;
        public int SlotIndex;
        public TowerStats Stats;
        public float X;
        public float Y;
        public float Cooldown;
        public TargetMode Mode;
        /// <summary>Total gold spent on this tower (build plus upgrades); the refund basis.</summary>
        public int Invested;

        public TowerKind Kind => Stats.Kind;

        public int Level => Stats.Level;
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
        TowerUpgraded,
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

    /// <summary>
    /// Plain-data notification for views/VFX/audio. Field meaning depends on <see cref="Type"/>:
    /// ShellLaunched: Id = tower id, Other = flight time in ms, (X,Y) = tower position, (X2,Y2) = impact point.
    /// TowerFired: Id = tower id, Other = target enemy id, (X,Y) = tower position, (X2,Y2) = target position.
    /// EnemyKilled: Other = reward. EnemyLeaked: Other = lives lost. WaveStarted: Id = wave index, Other = early-call bonus.
    /// </summary>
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
