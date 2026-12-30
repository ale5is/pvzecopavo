using UnityEngine;

/// <summary>
/// Scene-lifetime registration for vase card lookup and drop spawning.
/// </summary>
public static class SeedBankVaseContextRegistry
{
    public static ISeedBankVaseContext Current { get; private set; }

    public static void Register(ISeedBankVaseContext context)
    {
        if (context != null)
            Current = context;
    }

    public static void Unregister(ISeedBankVaseContext context)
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
