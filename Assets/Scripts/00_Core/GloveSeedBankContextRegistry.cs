using UnityEngine;

/// <summary>
/// Scene-lifetime access to the richer SeedBank operations required by Glove.
/// </summary>
public static class GloveSeedBankContextRegistry
{
    public static IGloveSeedBankContext Current { get; private set; }

    public static void Register(IGloveSeedBankContext context)
    {
        if (context != null)
            Current = context;
    }

    public static void Unregister(IGloveSeedBankContext context)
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
