using UnityEngine;

public static class WeatherStateRegistry
{
    public static IWeatherStateProvider Current { get; private set; }

    public static void Register(IWeatherStateProvider provider)
    {
        if (provider != null)
            Current = provider;
    }

    public static void Unregister(IWeatherStateProvider provider)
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
