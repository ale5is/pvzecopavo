using System;
using UnityEngine;

public static class WorldLightingPresentationRegistry
{
    private static IWorldLightingPresentation current;

    public static IWorldLightingPresentation Current => current;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForSubsystemRegistration()
    {
        current = null;
    }

    public static void Register(IWorldLightingPresentation presentation)
    {
        if (presentation != null)
            current = presentation;
    }

    public static void Unregister(IWorldLightingPresentation presentation)
    {
        if (ReferenceEquals(current, presentation))
            current = null;
    }
}
