using UnityEngine;

/// <summary>
/// Scene-lifetime registration for SeedBank settings exposed to the settings panel.
/// </summary>
public static class SeedBankSettingsContextRegistry
{
    public static ISeedBankSettingsContext Current { get; private set; }

    public static void Register(ISeedBankSettingsContext context)
    {
        if (context != null)
            Current = context;
    }

    public static void Unregister(ISeedBankSettingsContext context)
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
