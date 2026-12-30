using UnityEngine;

/// <summary>
/// Scene-lifetime registration for SeedBank persistence operations.
/// </summary>
public static class SeedBankPersistenceContextRegistry
{
    public static ISeedBankPersistenceContext Current { get; private set; }

    public static void Register(ISeedBankPersistenceContext context)
    {
        if (context != null)
            Current = context;
    }

    public static void Unregister(ISeedBankPersistenceContext context)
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
