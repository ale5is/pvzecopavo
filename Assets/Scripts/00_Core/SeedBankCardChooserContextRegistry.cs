using UnityEngine;

/// <summary>
/// Scene-lifetime registration for SeedBank card chooser operations.
/// </summary>
public static class SeedBankCardChooserContextRegistry
{
    public static ISeedBankCardChooserContext Current { get; private set; }

    public static void Register(ISeedBankCardChooserContext context)
    {
        if (context != null)
            Current = context;
    }

    public static void Unregister(ISeedBankCardChooserContext context)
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
