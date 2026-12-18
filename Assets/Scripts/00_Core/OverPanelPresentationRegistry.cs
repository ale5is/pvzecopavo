using System;
using UnityEngine;

/// <summary>
/// Scene-lifetime provider for the existing game-over presentation.
/// UIManager owns registration even while the panel GameObject is inactive.
/// </summary>
public static class OverPanelPresentationRegistry
{
    private static IOverPanelPresentation current;

    public static IOverPanelPresentation Current
    {
        get
        {
            if (current is UnityEngine.Object currentObject && currentObject == null)
                current = null;
            return current;
        }
    }

    public static bool Register(IOverPanelPresentation provider)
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

    public static void Unregister(IOverPanelPresentation provider)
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
