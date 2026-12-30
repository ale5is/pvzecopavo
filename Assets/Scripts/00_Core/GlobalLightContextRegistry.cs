using UnityEngine;

/// <summary>
/// Scene-lifetime lookup for the global-light presentation capability.
/// </summary>
public static class GlobalLightContextRegistry
{
    public static IGlobalLightContext Current { get; private set; }

    public static void Register(IGlobalLightContext context)
    {
        if (context != null)
            Current = context;
    }

    public static void Unregister(IGlobalLightContext context)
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
