using System;
using UnityEngine;

/// <summary>
/// Scene-lifetime owner for the Relay join-code presentation capability.
/// </summary>
public static class MultiplayerCodePresentationRegistry
{
    public static IMultiplayerCodePresentation Current { get; private set; }

    public static bool Register(IMultiplayerCodePresentation presentation)
    {
        if (presentation == null)
            return false;
        if (Current is UnityEngine.Object currentObject && currentObject == null)
            Current = null;
        if (Current != null && !ReferenceEquals(Current, presentation))
            return false;
        Current = presentation;
        return true;
    }

    public static void Unregister(IMultiplayerCodePresentation presentation)
    {
        if (ReferenceEquals(Current, presentation))
            Current = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForSubsystemRegistration()
    {
        Current = null;
    }
}
