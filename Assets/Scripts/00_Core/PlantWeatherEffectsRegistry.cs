using System;
using UnityEngine;

/// <summary>
/// Scene-lifetime provider for weather effects applied to active plants.
/// </summary>
public static class PlantWeatherEffectsRegistry
{
    public static IPlantWeatherEffects Current { get; private set; }

    public static bool Register(IPlantWeatherEffects provider)
    {
        if (provider == null)
            return false;
        if (Current is UnityEngine.Object currentObject && currentObject == null)
            Current = null;
        if (Current != null && !ReferenceEquals(Current, provider))
            return false;
        Current = provider;
        return true;
    }

    public static void Unregister(IPlantWeatherEffects provider)
    {
        if (ReferenceEquals(Current, provider))
            Current = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForSubsystemRegistration()
    {
        Current = null;
    }
}
