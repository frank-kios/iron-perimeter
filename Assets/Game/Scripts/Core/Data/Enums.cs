namespace IronPerimeter.Core
{
    public enum EnemyKind
    {
        Infantry = 0,
        Jeep = 1,
        Apc = 2,
    }

    public enum TowerKind
    {
        MachineGun = 0,
        Sniper = 1,
        Mortar = 2,
        Wall = 3,
    }

    public enum DamageType
    {
        Bullet = 0,
        Piercing = 1,
        Explosive = 2,
    }

    public enum ArmorClass
    {
        Light = 0,
        Medium = 1,
        Heavy = 2,
    }

    public enum TargetMode
    {
        First = 0,
        Strongest = 1,
    }
}
