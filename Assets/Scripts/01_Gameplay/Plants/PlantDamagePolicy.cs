/// <summary>Pure environmental and dizzy-state damage arithmetic for plants.</summary>
public static class PlantDamagePolicy
{
    public static float ApplyEnvironmentalModifiers(
        float incomingDamage,
        bool isSleeping,
        bool isIceTrap,
        bool hasUncoveredGrid,
        int hailScale)
    {
        float multiplier = 1f;
        if (isSleeping)
            multiplier++;
        if (isIceTrap)
            multiplier++;
        if (hasUncoveredGrid)
            multiplier += 0.2f * (float)hailScale;

        return incomingDamage * multiplier;
    }

    public static float ScaleDizzyDamage(float incomingDamage)
    {
        return (int)(1.5f * incomingDamage);
    }
}
