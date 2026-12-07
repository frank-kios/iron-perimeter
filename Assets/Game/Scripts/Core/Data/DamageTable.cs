namespace IronPerimeter.Core
{
    public static class DamageTable
    {
        // Rows: Bullet, Piercing, Explosive. Columns: Light, Medium, Heavy.
        private static readonly float[,] Multipliers =
        {
            { 1.00f, 0.75f, 0.40f },
            { 0.80f, 1.00f, 1.50f },
            { 1.00f, 1.00f, 0.85f },
        };

        public static float Multiplier(DamageType damage, ArmorClass armor) => Multipliers[(int)damage, (int)armor];
    }
}
