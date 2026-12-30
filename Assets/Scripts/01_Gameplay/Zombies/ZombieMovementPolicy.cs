/// <summary>Pure modifiers for zombie movement speed before animation synchronization.</summary>
public static class ZombieMovementPolicy
{
    public static float CalculateSpeedRate(
        int frozenLevel,
        float addSpeed,
        bool rainCool,
        bool quickZombie,
        bool smallZombie,
        float bodyScale,
        float customSpeed)
    {
        float frozenModifier = (float)(-frozenLevel) * 0.05f;
        float rainModifier = rainCool ? 0.1f : 0f;
        float speedRate = 1f + frozenModifier + addSpeed + rainModifier;
        if (speedRate <= 0f)
            speedRate = 0.1f;
        if (quickZombie)
            speedRate *= 2f;
        if (smallZombie)
        {
            float sizeModifier = -1f * bodyScale + 1f;
            speedRate *= 1f + sizeModifier;
        }
        return speedRate * customSpeed;
    }
}
