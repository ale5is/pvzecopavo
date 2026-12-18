using UnityEngine;

/// <summary>
/// Scene-lifetime lookup for the custom map and custom level presentation panels.
/// </summary>
public static class CustomContentPanelRegistry
{
    public static ICustomContentPanels Current { get; private set; }

    public static void Register(ICustomContentPanels panels)
    {
        if (panels != null)
            Current = panels;
    }

    public static void Unregister(ICustomContentPanels panels)
    {
        if (ReferenceEquals(Current, panels))
            Current = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForSubsystemRegistration()
    {
        Current = null;
    }
}
