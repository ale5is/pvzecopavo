using UnityEngine;

/// <summary>
/// Scene-lifetime registration for the SeedBank operations consumed by network peers.
/// </summary>
public static class SeedBankNetworkContextRegistry
{
    public static ISeedBankNetworkContext Current { get; private set; }

    public static void Register(ISeedBankNetworkContext context)
    {
        if (context != null)
            Current = context;
    }

    public static void Unregister(ISeedBankNetworkContext context)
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
