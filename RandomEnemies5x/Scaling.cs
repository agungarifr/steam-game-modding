namespace RandomEnemies5x;

internal static class Scaling
{
    // Native enum: 5 = randomEnemyStrength, 6 = randomEnemyNum.
    // Native positive rate is level * 0.2; rightmost slider = level 5.
    internal static bool Applies(int type, int level) => (type == 5 || type == 6) && level == 5;
    // Consumers add one. Returning 5 here would incorrectly mean SIX times.
    internal const float AdditiveRate = 4f;
}
