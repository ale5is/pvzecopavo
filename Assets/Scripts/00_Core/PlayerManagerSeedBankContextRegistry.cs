using UnityEngine;

/// <summary>
/// Scene-lifetime registration for the SeedBank capabilities consumed by PlayerManager.
/// </summary>
public static class PlayerManagerSeedBankContextRegistry
{
    public static IPlayerManagerSeedBankContext Current { get; private set; }

    public static void Register(IPlayerManagerSeedBankContext context)
    {
        if (context != null)
            Current = context;
    }

    public static void Unregister(IPlayerManagerSeedBankContext context)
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
