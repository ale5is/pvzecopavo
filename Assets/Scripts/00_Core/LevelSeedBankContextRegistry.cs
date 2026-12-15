using UnityEngine;

/// <summary>
/// Scene-lifetime registration for SeedBank operations used by level orchestration.
/// </summary>
public static class LevelSeedBankContextRegistry
{
    public static ILevelSeedBankContext Current { get; private set; }

    public static void Register(ILevelSeedBankContext context)
    {
        if (context != null)
            Current = context;
    }

    public static void Unregister(ILevelSeedBankContext context)
    {
        if (ReferenceEquals(Current, context))
            Current = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForSubsystemRegistration()
    {
        Current = null;
    }
}
