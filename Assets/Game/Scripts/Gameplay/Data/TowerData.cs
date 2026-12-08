using System;
using IronPerimeter.Core;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    /// <summary>Numbers of one tower level. <see cref="cost"/> is the price to reach this level (build price at level 1).</summary>
    [Serializable]
    public sealed class TowerLevelData
    {
        public int cost;
        public float range;
        public float minRange;
        public float fireInterval;
        public float damage;
        public DamageType damageType;
        public float splashRadius;
        public float projectileSpeed;
    }

    [CreateAssetMenu(menuName = "Iron Perimeter/Tower Data")]
    public sealed class TowerData : ScriptableObject
    {
        public TowerKind kind;
        public string displayName;
        public Color color = Color.white;

        [Tooltip("Level 1 first. Every tower kind must have the same number of levels.")]
        public TowerLevelData[] levels;

        public int MaxLevel => levels != null ? levels.Length : 0;

        public TowerLevelData Level(int level) => levels[Mathf.Clamp(level, 1, levels.Length) - 1];

        public TowerStats ToStats(int level)
        {
            var l = levels[level - 1];
            return new TowerStats(kind, level, l.cost, l.range, l.minRange, l.fireInterval, l.damage, l.damageType, l.splashRadius, l.projectileSpeed);
        }
    }
}
