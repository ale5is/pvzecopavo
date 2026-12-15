using UnityEngine;

/// <summary>
/// Scene-lifetime access to the SeedBank operation used to cancel active card placement.
/// </summary>
public static class SeedBankCardPlacementCancellationRegistry
{
    public static ISeedBankCardPlacementCancellationContext Current { get; private set; }

    public static void Register(ISeedBankCardPlacementCancellationContext context)
    {
        if (context != null)
            Current = context;
    }

    public static void Unregister(ISeedBankCardPlacementCancellationContext context)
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
