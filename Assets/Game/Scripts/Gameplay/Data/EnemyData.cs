using IronPerimeter.Core;
using UnityEngine;

namespace IronPerimeter.Gameplay
{
    [CreateAssetMenu(menuName = "Iron Perimeter/Enemy Data")]
    public sealed class EnemyData : ScriptableObject
    {
        public EnemyKind kind;
        public string displayName;
        public float maxHp;
        public float speed;
        public ArmorClass armor;
        public int reward;
        public int leakDamage;
        public Color color = Color.white;

        public EnemyStats ToStats() => new EnemyStats(kind, maxHp, speed, armor, reward, leakDamage);
    }
}
