using IronPerimeter.Core;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    [CreateAssetMenu(menuName = "Iron Perimeter/Tower Data")]
    public sealed class TowerData : ScriptableObject
    {
        public TowerKind kind;
        public string displayName;
        public int cost;
        public float range;
        public float minRange;
        public float fireInterval;
        public float damage;
        public DamageType damageType;
        public float splashRadius;
        public float projectileSpeed;
        public Color color = Color.white;

        public TowerStats ToStats() =>
            new TowerStats(kind, cost, range, minRange, fireInterval, damage, damageType, splashRadius, projectileSpeed);
    }
}
