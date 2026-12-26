using System;
using UnityEngine;

public static class SkyManagerGameplayPortsRegistry
{
    public static IPvpTeamResolver Current { get; private set; }

    public static bool Register(IPvpTeamResolver resolver)
    {
        if (resolver == null)
            return false;
        if (Current is UnityEngine.Object currentObject && currentObject == null)
            Current = null;
        if (Current != null && !ReferenceEquals(Current, resolver))
            return false;
        Current = resolver;
        return true;
    }

    public static void Unregister(IPvpTeamResolver resolver)
    {
        if (ReferenceEquals(Current, resolver))
            Current = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForSubsystemRegistration()
    {
        Current = null;
    }
}