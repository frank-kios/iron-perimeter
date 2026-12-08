using System;
using System.Collections.Generic;
using IronPerimeter.Core;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>Root of all designer-editable game data. Loaded from Resources/GameCatalog.asset.</summary>
    [CreateAssetMenu(menuName = "Iron Perimeter/Game Catalog")]
    public sealed class GameCatalog : ScriptableObject
    {
        public const string ResourceName = "GameCatalog";

        public float sellRefundRate = 0.7f;
        public TowerData[] towers;
        public EnemyData[] enemies;
        public StageData[] stages;

        public static GameCatalog LoadOrDefault()
        {
            var catalog = Resources.Load<GameCatalog>(ResourceName);
            if (catalog != null)
            {
                return catalog;
            }

            Debug.LogWarning("GameCatalog asset not found in Resources; using built-in defaults.");
            return CreateFromDefaults();
        }

        /// <summary>In-memory catalog built from the Core reference numbers (also used to detect asset drift in tests).</summary>
        public static GameCatalog CreateFromDefaults()
        {
            var balance = BalanceData.CreateDefault();
            var catalog = CreateInstance<GameCatalog>();
            catalog.sellRefundRate = balance.SellRefundRate;

            var towers = new List<TowerData>();
            foreach (TowerKind kind in Enum.GetValues(typeof(TowerKind)))
            {
                var data = CreateInstance<TowerData>();
                data.name = kind.ToString();
                data.kind = kind;
                data.displayName = DisplayName(kind);
                data.color = DefaultTowerColor(kind);
                data.levels = new TowerLevelData[balance.MaxLevel];
                for (var level = 1; level <= balance.MaxLevel; level++)
                {
                    var s = balance.Tower(kind, level);
                    data.levels[level - 1] = new TowerLevelData
                    {
                        cost = s.Cost,
                        range = s.Range,
                        minRange = s.MinRange,
                        fireInterval = s.FireInterval,
                        damage = s.Damage,
                        damageType = s.DamageType,
                        splashRadius = s.SplashRadius,
                        projectileSpeed = s.ProjectileSpeed,
                    };
                }

                towers.Add(data);
            }

            var enemies = new List<EnemyData>();
            foreach (EnemyKind kind in Enum.GetValues(typeof(EnemyKind)))
            {
                var s = balance.Enemy(kind);
                var data = CreateInstance<EnemyData>();
                data.name = kind.ToString();
                data.kind = kind;
                data.displayName = kind.ToString();
                data.maxHp = s.MaxHp;
                data.speed = s.Speed;
                data.armor = s.Armor;
                data.reward = s.Reward;
                data.leakDamage = s.LeakDamage;
                data.color = DefaultEnemyColor(kind);
                enemies.Add(data);
            }

            var stages = new List<StageData>();
            foreach (var stage in StageLibrary.CreateDefaults())
            {
                stages.Add(StageData.FromStageDef(stage));
            }

            catalog.towers = towers.ToArray();
            catalog.enemies = enemies.ToArray();
            catalog.stages = stages.ToArray();
            return catalog;
        }

        public BalanceData CreateBalance()
        {
            var enemyStats = new EnemyStats[enemies.Length];
            for (var i = 0; i < enemies.Length; i++)
            {
                enemyStats[i] = enemies[i].ToStats();
            }

            var towerStats = new List<TowerStats>();
            for (var i = 0; i < towers.Length; i++)
            {
                for (var level = 1; level <= towers[i].MaxLevel; level++)
                {
                    towerStats.Add(towers[i].ToStats(level));
                }
            }

            return new BalanceData(enemyStats, towerStats.ToArray(), sellRefundRate);
        }

        public StageDef[] CreateStageDefs()
        {
            var defs = new StageDef[stages.Length];
            for (var i = 0; i < defs.Length; i++)
            {
                defs[i] = stages[i].ToStageDef();
            }

            return defs;
        }

        public static string DisplayName(TowerKind kind)
        {
            switch (kind)
            {
                case TowerKind.MachineGun: return "Machine Gun";
                case TowerKind.Sniper: return "Sniper";
                case TowerKind.Mortar: return "Mortar";
                default: return kind.ToString();
            }
        }

        public TowerData Tower(TowerKind kind)
        {
            for (var i = 0; i < towers.Length; i++)
            {
                if (towers[i].kind == kind)
                {
                    return towers[i];
                }
            }

            return null;
        }

        public EnemyData Enemy(EnemyKind kind)
        {
            for (var i = 0; i < enemies.Length; i++)
            {
                if (enemies[i].kind == kind)
                {
                    return enemies[i];
                }
            }

            return null;
        }

        private static Color DefaultTowerColor(TowerKind kind)
        {
            switch (kind)
            {
                case TowerKind.MachineGun: return new Color(0.35f, 0.5f, 0.35f);
                case TowerKind.Sniper: return new Color(0.3f, 0.4f, 0.55f);
                case TowerKind.Mortar: return new Color(0.55f, 0.45f, 0.3f);
                default: return new Color(0.5f, 0.5f, 0.5f);
            }
        }

        private static Color DefaultEnemyColor(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Infantry: return new Color(0.7f, 0.25f, 0.2f);
                case EnemyKind.Jeep: return new Color(0.8f, 0.55f, 0.15f);
                default: return new Color(0.45f, 0.2f, 0.2f);
            }
        }
    }
}
