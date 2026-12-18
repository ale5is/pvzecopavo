using System;
using UnityEngine;

public static class WeatherPresentationRegistry
{
    public static IWeatherPresentation Current { get; private set; }

    public static bool Register(IWeatherPresentation presentation)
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

    public static void Unregister(IWeatherPresentation presentation)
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