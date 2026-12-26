using UnityEngine;

/// <summary>
/// Scene-lifetime registration for SeedBank operations used by local guest players.
/// </summary>
public static class GuestPlayerSeedBankContextRegistry
{
    public static IGuestPlayerSeedBankContext Current { get; private set; }

    public static void Register(IGuestPlayerSeedBankContext context)
    {
        if (context != null)
            Current = context;
    }

    public static void Unregister(IGuestPlayerSeedBankContext context)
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
