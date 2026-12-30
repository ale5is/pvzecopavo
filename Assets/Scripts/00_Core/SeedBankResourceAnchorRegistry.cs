using UnityEngine;

/// <summary>
/// Scene-lifetime access to the SeedBank resource collection anchors.
/// </summary>
public static class SeedBankResourceAnchorRegistry
{
    public static ISeedBankResourceAnchorContext Current { get; private set; }

    public static void Register(ISeedBankResourceAnchorContext context)
    {
        if (context != null)
            Current = context;
    }

    public static void Unregister(ISeedBankResourceAnchorContext context)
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
