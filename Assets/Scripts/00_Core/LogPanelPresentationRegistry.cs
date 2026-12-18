using System;
using UnityEngine;

/// <summary>
/// Scene-lifetime provider for the original confirmation/log presentation.
/// UIManager owns registration independently of the panel GameObject's active state.
/// </summary>
public static class LogPanelPresentationRegistry
{
    private static ILogPanelPresentation current;

    public static ILogPanelPresentation Current
    {
        get
        {
            if (current is UnityEngine.Object currentObject && currentObject == null)
                current = null;
            return current;
        }
    }

    public static bool Register(ILogPanelPresentation provider)
    {
        if (provider == null)
            return false;
        if (current is UnityEngine.Object currentObject && currentObject == null)
            current = null;
        if (current != null && !ReferenceEquals(current, provider))
            return false;
        current = provider;
        return true;
    }

    public static void Unregister(ILogPanelPresentation provider)
    {
        if (ReferenceEquals(current, provider))
            current = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForSubsystemRegistration()
    {
        current = null;
    }
}
