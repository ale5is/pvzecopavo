using UnityEngine;

/// <summary>
/// Scene-lifetime registration for command and editor operations provided by SeedBank.
/// </summary>
public static class SeedBankCommandContextRegistry
{
    public static ISeedBankCommandContext Current { get; private set; }

    public static void Register(ISeedBankCommandContext context)
    {
        if (context != null)
            Current = context;
    }

    public static void Unregister(ISeedBankCommandContext context)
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
