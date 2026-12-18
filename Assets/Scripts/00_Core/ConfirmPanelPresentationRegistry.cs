using System;
using UnityEngine;

/// <summary>
/// Scene-lifetime provider for the original confirmation dialog.
/// UIManager owns registration independently of the panel GameObject active state.
/// </summary>
public static class ConfirmPanelPresentationRegistry
{
    private static IConfirmPanelPresentation current;

    public static IConfirmPanelPresentation Current
    {
        get
        {
            if (current is UnityEngine.Object currentObject && currentObject == null)
                current = null;
            return current;
        }
    }

    public static bool Register(IConfirmPanelPresentation provider)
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

    public static void Unregister(IConfirmPanelPresentation provider)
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
